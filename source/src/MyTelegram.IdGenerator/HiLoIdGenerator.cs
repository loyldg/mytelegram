namespace MyTelegram.IdGenerator;

/// <summary>
/// Hands out ids from segments reserved in <see cref="IIdRangeStore"/>.
/// Ids are never handed out twice: every segment is reserved atomically above the durable counter, and an unused tail
/// is only given back when nobody reserved a segment after it. A crash loses the unused part of the segments in memory
/// (a gap, never a duplicate); a planned stop gives it back (<see cref="ReleaseAllSegmentsAsync"/>).
/// </summary>
public sealed class HiLoIdGenerator(
    IIdRangeStore rangeStore,
    IIdFloorProvider floorProvider,
    IOptions<IdGeneratorOptions> options,
    ILogger<HiLoIdGenerator> logger,
    TimeProvider? timeProvider = null,
    IEnumerable<IIdCounterCreationListener>? counterCreationListeners = null) : IIdGenerator
{
    private readonly ConcurrentDictionary<SegmentKey, Segment> _segments = new();
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private readonly IIdCounterCreationListener[] _counterCreationListeners = counterCreationListeners?.ToArray() ?? [];

    public async Task<int> NextIdAsync(IdType idType,
        long id,
        int step = 1,
        CancellationToken cancellationToken = default)
    {
        return (int)await NextLongIdAsync(idType, id, step, cancellationToken);
    }

    /// <summary>
    /// Reserves <paramref name="step"/> values directly from <see cref="IIdRangeStore"/> without retaining
    /// an in-memory segment, preventing cross-process PTS/QTS/Seq gaps during reallocation on QueryServer.
    /// </summary>
    public async Task<int> AllocateDirectAsync(IdType idType,
        long id,
        int step = 1,
        CancellationToken cancellationToken = default)
    {
        var count = Math.Max(step, 1);
        var range = await rangeStore.TryReserveAsync(idType, id, count, cancellationToken);
        if (range == null)
        {
            var floor = await floorProvider.GetFloorAsync(idType, id, cancellationToken);
            foreach (var listener in _counterCreationListeners)
            {
                await listener.OnCounterCreatingAsync(idType, id, floor + GetInitialId(idType), cancellationToken);
            }

            range = await rangeStore.ReserveAsync(idType, id, count, floor, cancellationToken);
        }

        return (int)(range.Value.End + GetInitialId(idType));
    }

    /// <summary>
    /// Reserves <paramref name="step"/> contiguous values and returns the last one
    /// (e.g. the pts after an update whose pts_count is <paramref name="step"/>).
    /// </summary>
    public async Task<long> NextLongIdAsync(IdType idType,
        long id = 0,
        int step = 1,
        CancellationToken cancellationToken = default)
    {
        var count = Math.Max(step, 1);
        var key = new SegmentKey(idType, id);
        // A retried update gets the values of its earlier attempt, so the discarded attempt leaves no hole
        var allocationScope = idType is IdType.Pts or IdType.Qts ? IdAllocationScope.Current : null;
        if (allocationScope?.TryReplay(idType, id, count) is { } replayedValue)
        {
            return replayedValue;
        }

        while (true)
        {
            var segment = _segments.GetOrAdd(key, _ => new Segment(_timeProvider.GetTimestamp()));
            await segment.Lock.WaitAsync(cancellationToken);
            try
            {
                if (segment.IsRetired)
                {
                    // Removed by ReleaseIdleSegmentsAsync/ReleaseAllSegmentsAsync, use a new one
                    continue;
                }

                if (segment.Next + count - 1 > segment.End)
                {
                    await ReserveSegmentAsync(key, segment, count, cancellationToken);
                }

                var value = segment.Next + count - 1;
                segment.Next += count;
                segment.LastUsedAt = _timeProvider.GetTimestamp();
                var allocatedValue = value + GetInitialId(idType);
                allocationScope?.Record(idType, id, count, allocatedValue);

                return allocatedValue;
            }
            finally
            {
                segment.Lock.Release();
            }
        }
    }

    public long GetInitialId(IdType idType)
    {
        return idType switch
        {
            IdType.ChannelId => MyTelegramConsts.ChannelIdBase + 100_000,
            IdType.UserId => MyTelegramConsts.UserIdBase + 100_000,
            IdType.BotUserId => MyTelegramConsts.BotUserIdBase + 100_000,
            IdType.ChatId => MyTelegramConsts.ChatIdBase + 100_000,
            IdType.Pts => MyTelegramConsts.PtsIdBase,
            // The seq was always reported as 1 before the updates sequence existed, the first seq continues after it
            IdType.Seq => MyTelegramConsts.InitialSeq,
            IdType.FolderId => MyTelegramConsts.FolderIdBase,
            _ => 0
        };
    }

    public long GetSequence(IdType idType, long id)
    {
        return id - GetInitialId(idType);
    }

    /// <summary>
    /// Gives back the unused part of the segments not used for <paramref name="idleLifetime"/> and removes them from memory.
    /// </summary>
    public async Task ReleaseIdleSegmentsAsync(TimeSpan idleLifetime, CancellationToken cancellationToken = default)
    {
        foreach (var (key, segment) in _segments)
        {
            if (_timeProvider.GetElapsedTime(segment.LastUsedAt) >= idleLifetime)
            {
                await RetireSegmentAsync(key, segment, idleLifetime, cancellationToken);
            }
        }
    }

    /// <summary>
    /// Gives back the unused part of all segments, called when the server stops.
    /// </summary>
    public async Task ReleaseAllSegmentsAsync(CancellationToken cancellationToken = default)
    {
        // Concurrent releases (one conditional update per segment): released one by one, thousands of segments
        // (one per channel pts) did not finish within the shutdown timeout and their ranges were lost.
        await Parallel.ForEachAsync(_segments.ToArray(),
            new ParallelOptions { MaxDegreeOfParallelism = 32, CancellationToken = cancellationToken },
            async (kv, ct) => await RetireSegmentAsync(kv.Key, kv.Value, null, ct));
    }

    private async Task ReserveSegmentAsync(SegmentKey key, Segment segment, int count, CancellationToken cancellationToken)
    {
        // Give back the unused tail first, so the new range continues right after the last value handed out
        if (segment.Next <= segment.End)
        {
            var tailStart = segment.Next;
            var tailEnd = segment.End;
            // The tail is no longer ours once the release is sent, even if the reservation below fails
            segment.End = segment.Next - 1;
            var released = await rangeStore.TryReleaseAsync(key.IdType, key.Id, tailEnd, segment.Next - 1, cancellationToken);
            if (!released)
            {
                await NotifySegmentTailAbandonedAsync(key, tailStart, tailEnd, cancellationToken);
            }
        }

        var isFirstSegmentInProcess = segment.Size == 0;
        var segmentSize = GetSegmentSize(key.IdType, segment);
        var reserveCount = Math.Max(segmentSize, count);
        var sw = Stopwatch.StartNew();
        var range = await rangeStore.TryReserveAsync(key.IdType, key.Id, reserveCount, cancellationToken);
        var counterExisted = range != null;
        if (range == null)
        {
            var floor = await floorProvider.GetFloorAsync(key.IdType, key.Id, cancellationToken);
            // Before the counter exists, so the listeners have run before any id of the key is handed out
            foreach (var listener in _counterCreationListeners)
            {
                await listener.OnCounterCreatingAsync(key.IdType, key.Id, floor + GetInitialId(key.IdType),
                    cancellationToken);
            }

            range = await rangeStore.ReserveAsync(key.IdType, key.Id, reserveCount, floor, cancellationToken);
            logger.IdCounterCreated(key.IdType, key.Id, floor, range.Value.Start, range.Value.End);
        }
        else if (isFirstSegmentInProcess && _counterCreationListeners.Length > 0)
        {
            var firstId = range.Value.Start + GetInitialId(key.IdType);
            foreach (var listener in _counterCreationListeners)
            {
                await listener.OnFirstSegmentReservedAsync(key.IdType, key.Id, firstId, cancellationToken);
            }
        }

        sw.Stop();
        if (sw.ElapsedMilliseconds > 100)
        {
            logger.ReserveIdSegmentIsTooSlow(sw.ElapsedMilliseconds, key.IdType, key.Id);
        }

        segment.Next = range.Value.Start;
        segment.End = range.Value.End;
        segment.Size = segmentSize;
        segment.ReservedAt = _timeProvider.GetTimestamp();
    }

    private int GetSegmentSize(IdType idType, Segment segment)
    {
        var value = options.Value;
        return idType switch
        {
            IdType.Pts or IdType.Qts or IdType.Seq => GetAdaptiveSegmentSize(segment, value),
            IdType.MessageId => Math.Max(value.MessageIdSegmentSize, 1),
            _ => Math.Max(value.DefaultSegmentSize, 1)
        };
    }

    private int GetAdaptiveSegmentSize(Segment segment, IdGeneratorOptions value)
    {
        var min = Math.Max(value.SequenceMinSegmentSize, 1);
        var max = Math.Max(value.SequenceMaxSegmentSize, min);
        if (segment.Size == 0)
        {
            return min;
        }

        var size = segment.Size;
        var elapsed = _timeProvider.GetElapsedTime(segment.ReservedAt);
        if (elapsed < value.SequenceSegmentGrowThreshold)
        {
            size *= 2;
        }
        else if (elapsed > value.SequenceSegmentShrinkThreshold)
        {
            size /= 2;
        }

        return Math.Clamp(size, min, max);
    }

    private async Task RetireSegmentAsync(SegmentKey key,
        Segment segment,
        TimeSpan? idleLifetime,
        CancellationToken cancellationToken)
    {
        await segment.Lock.WaitAsync(cancellationToken);
        try
        {
            if (segment.IsRetired)
            {
                return;
            }

            if (idleLifetime.HasValue && _timeProvider.GetElapsedTime(segment.LastUsedAt) < idleLifetime.Value)
            {
                // Used again in the meantime
                return;
            }

            segment.IsRetired = true;
            _segments.TryRemove(new KeyValuePair<SegmentKey, Segment>(key, segment));

            if (segment.Next <= segment.End)
            {
                var released = await rangeStore.TryReleaseAsync(key.IdType, key.Id, segment.End, segment.Next - 1,
                    cancellationToken);
                if (logger.IsEnabled(LogLevel.Debug))
                {
                    logger.ReleaseIdSegment(key.IdType, key.Id, segment.Next, segment.End, released);
                }

                if (!released)
                {
                    await NotifySegmentTailAbandonedAsync(key, segment.Next, segment.End, cancellationToken);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The unused part becomes a gap, it is never handed out again
            logger.ReleaseIdSegmentFailed(ex, key.IdType, key.Id);
        }
        finally
        {
            segment.Lock.Release();
        }
    }

    /// <summary>
    /// A tail that can not be given back is a gap of the sequence, the listeners mark it as unused
    /// (e.g. pts/qts/seq), otherwise clients wait for the gap until the hole times out.
    /// </summary>
    private async Task NotifySegmentTailAbandonedAsync(SegmentKey key, long tailStart, long tailEnd,
        CancellationToken cancellationToken)
    {
        if (_counterCreationListeners.Length == 0)
        {
            return;
        }

        var initialId = GetInitialId(key.IdType);
        foreach (var listener in _counterCreationListeners)
        {
            try
            {
                await listener.OnSegmentTailAbandonedAsync(key.IdType, key.Id, tailStart + initialId, tailEnd + initialId,
                    cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The gap is closed by the hole timeout instead
                logger.SegmentTailAbandonedNotifyFailed(ex, key.IdType, key.Id, tailStart + initialId, tailEnd + initialId);
            }
        }
    }

    private readonly record struct SegmentKey(IdType IdType, long Id);

    private sealed class Segment(long createdAt)
    {
        public SemaphoreSlim Lock { get; } = new(1, 1);

        // Next > End means the segment is used up (a new segment starts as used up)
        public long Next { get; set; } = 1;
        public long End { get; set; }

        // The adaptive size chosen for the current segment, 0 before the first reservation
        public int Size { get; set; }
        public long ReservedAt { get; set; }
        public long LastUsedAt { get; set; } = createdAt;
        public bool IsRetired { get; set; }
    }
}
