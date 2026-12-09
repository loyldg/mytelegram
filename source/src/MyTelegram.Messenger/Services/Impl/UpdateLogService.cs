namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Pts are allocated before their entries are written, so the log can have holes. The horizon (committed pts) only
/// moves over a hole once it is filled or voided. Voiding and appending both insert first and then look for the other,
/// so an entry is never stored inside a voided range: the later writer backs off and the entry gets new pts.
/// </summary>
public sealed class UpdateLogService(
    IUpdateLogStore store,
    IIdGenerator idGenerator,
    IUpdateLogPendingWriteChecker pendingWriteChecker,
    IOptions<UpdateLogOptions> options,
    ILogger<UpdateLogService> logger,
    TimeProvider? timeProvider = null) : IUpdateLogService
{
    private const int MaxVoidRetries = 3;
    private const int BoxLockCount = 64;
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    // Tracks boxes whose horizon is currently paused at a hole, with the CreatedAt timestamp of the blocking entry
    private readonly ConcurrentDictionary<UpdateBoxKey, long> _pendingHoleBoxes = new();
    private readonly SemaphoreSlim[] _boxLocks = Enumerable.Range(0, BoxLockCount)
        .Select(_ => new SemaphoreSlim(1, 1))
        .ToArray();

    public async Task<UpdateLogAppendResult> AppendAsync(UpdateLogEntry entry, CancellationToken cancellationToken = default)
    {
        ValidateRange(entry.Box, entry.Pts, entry.PtsCount);
        if (entry.Type != UpdateLogEntryType.Updates || string.IsNullOrEmpty(entry.SourceId))
        {
            throw new ArgumentException(
                $"An update log entry must be of type {UpdateLogEntryType.Updates} and have a source id, box={entry.Box} pts={entry.Pts}",
                nameof(entry));
        }

        var box = await GetOrCreateBoxAsync(entry.Box, entry.PtsStart - 1, cancellationToken);
        if (entry.Pts <= box.FloorPts)
        {
            logger.UpdateLogEntryBelowTheFloorIs(entry.Box, entry.Pts, entry.PtsCount, box.FloorPts);
            UpdateLogMetrics.BelowFloor(entry.Box.Type);
            return new UpdateLogAppendResult(UpdateLogAppendStatus.BelowFloor, entry.Pts);
        }

        var now = _timeProvider.GetUtcNow();
        var storedEntry = entry with
        {
            CreatedAt = now.ToUnixTimeMilliseconds(),
            ExpireAt = GetExpireAt(entry.Box, now)
        };

        var insertResult = await store.TryInsertAsync(storedEntry, cancellationToken);
        if (!insertResult.IsInserted)
        {
            var existing = insertResult.Existing!;
            if (existing.Type == UpdateLogEntryType.Updates && existing.SourceId == entry.SourceId)
            {
                logger.UpdateLogEntryAlreadyExists(entry.Box, entry.Pts);
                // The earlier delivery may have stopped before moving the horizon
                await AdvanceHorizonAsync(box, cancellationToken);
                return new UpdateLogAppendResult(UpdateLogAppendStatus.Duplicate, existing.Pts);
            }

            LogPtsUnavailable(entry, existing);
            return new UpdateLogAppendResult(UpdateLogAppendStatus.PtsUnavailable, entry.Pts);
        }

        var overlapping = await store.GetOverlappingEntriesAsync(entry.Box, storedEntry.PtsStart, storedEntry.Pts,
            MaxEntryPtsCount, cancellationToken);
        var other = overlapping.FirstOrDefault(p => p.Pts != storedEntry.Pts);
        if (other != null)
        {
            // Inside a range voided meanwhile (or taken by another entry): back off, the entry gets new pts
            await store.DeleteEntryAsync(entry.Box, storedEntry.Pts, UpdateLogEntryType.Updates, storedEntry.SourceId,
                cancellationToken);
            LogPtsUnavailable(entry, other);
            return new UpdateLogAppendResult(UpdateLogAppendStatus.PtsUnavailable, entry.Pts);
        }

        // Guard against a concurrent TrimAsync raising the floor past entry.Pts while we were inserting
        var currentBox = await store.GetBoxAsync(entry.Box, cancellationToken);
        if (currentBox != null && storedEntry.Pts <= currentBox.FloorPts)
        {
            await store.DeleteEntryAsync(entry.Box, storedEntry.Pts, UpdateLogEntryType.Updates, storedEntry.SourceId,
                cancellationToken);
            logger.UpdateLogEntryFellBelowTheFloor(entry.Box, storedEntry.Pts, currentBox.FloorPts);
            UpdateLogMetrics.BelowFloor(entry.Box.Type);
            return new UpdateLogAppendResult(UpdateLogAppendStatus.BelowFloor, storedEntry.Pts);
        }

        UpdateLogMetrics.Appended(entry.Box.Type);
        await AdvanceHorizonAsync(currentBox ?? box, cancellationToken);

        return new UpdateLogAppendResult(UpdateLogAppendStatus.Appended, storedEntry.Pts);
    }

    public async Task<bool> VoidAsync(UpdateBoxKey box, int pts, int ptsCount, CancellationToken cancellationToken = default)
    {
        ValidateRange(box, pts, ptsCount);
        var ptsStart = pts - ptsCount + 1;
        var state = await GetOrCreateBoxAsync(box, ptsStart - 1, cancellationToken);
        var voided = await TryVoidRangeAsync(box, Math.Max(ptsStart, state.FloorPts + 1), pts, cancellationToken);
        await AdvanceHorizonAsync(state, cancellationToken);

        return voided;
    }

    public Task<int> ReallocatePtsAsync(UpdateBoxKey box, int ptsCount, CancellationToken cancellationToken = default)
    {
        var idType = box.CounterIdType ??
                     throw new NotSupportedException($"The update box {box} has no id counter");

        if (idGenerator is HiLoIdGenerator hiLoIdGenerator)
        {
            return hiLoIdGenerator.AllocateDirectAsync(idType, box.OwnerId, ptsCount, cancellationToken);
        }

        return idGenerator.NextIdAsync(idType, box.OwnerId, ptsCount, cancellationToken);
    }

    public async Task<UpdateBoxState?> GetCommittedStateAsync(UpdateBoxKey box, CancellationToken cancellationToken = default)
    {
        var state = await store.GetBoxAsync(box, cancellationToken);
        return state == null ? null : (await AdvanceHorizonAsync(state, cancellationToken)).Box;
    }

    public async Task<IReadOnlyList<UpdateBoxState>> GetCommittedStatesAsync(IReadOnlyCollection<UpdateBoxKey> boxes,
        CancellationToken cancellationToken = default)
    {
        if (!_pendingHoleBoxes.IsEmpty)
        {
            var nowMs = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
            var holeTimeoutMs = options.Value.HoleTimeout.TotalMilliseconds;
            foreach (var box in boxes)
            {
                if (_pendingHoleBoxes.TryGetValue(box, out var blockingCreatedAt) &&
                    nowMs - blockingCreatedAt >= holeTimeoutMs)
                {
                    var state = await store.GetBoxAsync(box, cancellationToken);
                    if (state != null)
                    {
                        await AdvanceHorizonAsync(state, cancellationToken);
                    }
                }
            }
        }

        return await store.GetBoxesAsync(boxes, cancellationToken);
    }

    public async Task<UpdateLogDifference> GetDifferenceAsync(UpdateBoxKey box, int fromPts, int limit,
        long? viewerUserId = null, CancellationToken cancellationToken = default, long? viewerAuthKeyId = null)
    {
        var storedState = await store.GetBoxAsync(box, cancellationToken);
        if (storedState == null)
        {
            return new UpdateLogDifference([], fromPts, false, false, false);
        }

        var (state, isBlockedByHole) = await AdvanceHorizonAsync(storedState, cancellationToken);
        if (fromPts < state.FloorPts)
        {
            return TooLong(state);
        }

        if (fromPts >= state.CommittedPts)
        {
            return new UpdateLogDifference([], fromPts, false, false, isBlockedByHole);
        }

        limit = Math.Max(limit, 1);
        var entries = (await store.GetEntriesAsync(box, fromPts, limit, cancellationToken))
            .Where(p => p.Pts <= state.CommittedPts)
            .ToList();

        // Below the horizon every pts has an entry, so a gap means entries were removed by the retention
        var lastPts = fromPts;
        foreach (var entry in entries)
        {
            if (entry.PtsStart > lastPts + 1)
            {
                return TooLong(state);
            }

            lastPts = Math.Max(lastPts, entry.Pts);
        }

        var isSlice = entries.Count == limit && lastPts < state.CommittedPts;
        if (!isSlice && lastPts < state.CommittedPts)
        {
            return TooLong(state);
        }

        var visibleEntries = entries
            .Where(p => p.Type == UpdateLogEntryType.Updates &&
                        p.Updates != null &&
                        (p.OnlyVisibleToUserId == null || p.OnlyVisibleToUserId == viewerUserId) &&
                        (p.OnlyVisibleToAuthKeyId == null || p.OnlyVisibleToAuthKeyId == viewerAuthKeyId))
            .ToList();

        return new UpdateLogDifference(visibleEntries, isSlice ? lastPts : state.CommittedPts, isSlice, false,
            !isSlice && isBlockedByHole);
    }

    public async Task<IReadOnlyList<UpdateBoxState>> SweepPendingHolesAsync(CancellationToken cancellationToken = default)
    {
        if (_pendingHoleBoxes.IsEmpty)
        {
            return [];
        }

        var nowMs = _timeProvider.GetUtcNow().ToUnixTimeMilliseconds();
        var holeTimeoutMs = options.Value.HoleTimeout.TotalMilliseconds;
        List<UpdateBoxState>? advanced = null;

        foreach (var (boxKey, blockingEntryCreatedAt) in _pendingHoleBoxes.ToArray())
        {
            if (nowMs - blockingEntryCreatedAt < holeTimeoutMs)
            {
                continue;
            }

            var state = await store.GetBoxAsync(boxKey, cancellationToken);
            if (state == null)
            {
                _pendingHoleBoxes.TryRemove(boxKey, out _);
                continue;
            }

            var (updated, _) = await AdvanceHorizonAsync(state, cancellationToken);
            if (updated.CommittedPts > state.CommittedPts)
            {
                advanced ??= [];
                advanced.Add(updated);
            }
        }

        return advanced ?? (IReadOnlyList<UpdateBoxState>)[];
    }

    public async Task RedactSnapshotsAsync(UpdateBoxKey box, IReadOnlyCollection<int> messageIds,
        CancellationToken cancellationToken = default)
    {
        if (messageIds.Count == 0)
        {
            return;
        }

        var count = await store.RedactSnapshotsAsync(box, messageIds, cancellationToken);
        if (count > 0 && logger.IsEnabled(LogLevel.Debug))
        {
            logger.UpdateLogSnapshotsRedacted(box, count);
        }
    }

    public async Task RedactQtsEntriesAsync(UpdateBoxKey box, long permAuthKeyId, int maxQts,
        CancellationToken cancellationToken = default)
    {
        if (permAuthKeyId == 0 || maxQts <= 0)
        {
            return;
        }

        var count = await store.RedactQtsEntriesAsync(box, permAuthKeyId, maxQts, cancellationToken);
        if (count > 0 && logger.IsEnabled(LogLevel.Debug))
        {
            logger.UpdateLogQtsEntriesRedacted(box, permAuthKeyId, maxQts, count);
        }
    }

    private int MaxEntryPtsCount => Math.Max(options.Value.MaxEntryPtsCount, 1);

    private void ValidateRange(UpdateBoxKey box, int pts, int ptsCount)
    {
        if (pts <= 0 || ptsCount <= 0 || ptsCount > pts || ptsCount > MaxEntryPtsCount)
        {
            throw new ArgumentException($"Invalid update log range, box={box} pts={pts} ptsCount={ptsCount}");
        }
    }

    private async Task<UpdateBoxState> GetOrCreateBoxAsync(UpdateBoxKey box, int floorPts,
        CancellationToken cancellationToken)
    {
        var state = await store.GetBoxAsync(box, cancellationToken);
        if (state != null)
        {
            return state;
        }

        // The box is normally created with the id counter of its owner
        logger.UpdateBoxDoesNotExist(box, floorPts);

        return await store.CreateBoxAsync(box, floorPts, _timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
            cancellationToken);
    }

    private async Task<(UpdateBoxState Box, bool IsBlockedByHole)> AdvanceHorizonAsync(UpdateBoxState box,
        CancellationToken cancellationToken)
    {
        var boxLock = _boxLocks[(uint)box.Box.GetHashCode() % BoxLockCount];
        await boxLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            box = await store.GetBoxAsync(box.Box, cancellationToken) ?? box;
            var value = options.Value;
            var batchSize = Math.Max(value.HorizonBatchSize, 1);
            var cursor = box.CommittedPts;
            var lastCommitDate = box.LastCommitDate;
            var isBlockedByHole = false;
            long blockingEntryCreatedAt = 0;
            var voidRetries = 0;

            while (true)
            {
                var entries = await store.GetEntriesAsync(box.Box, cursor, batchSize, cancellationToken);
                if (entries.Count == 0)
                {
                    break;
                }

                var reread = false;
                foreach (var entry in entries)
                {
                    if (entry.Pts <= cursor)
                    {
                        continue;
                    }

                    if (entry.PtsStart > cursor + 1)
                    {
                        var holeStart = cursor + 1;
                        var holeEnd = entry.PtsStart - 1;
                        if (holeStart <= box.FloorPts ||
                            _timeProvider.GetUtcNow().ToUnixTimeMilliseconds() - entry.CreatedAt <
                            value.HoleTimeout.TotalMilliseconds ||
                            voidRetries >= MaxVoidRetries ||
                            await pendingWriteChecker.HasPendingWritesAsync(box.Box, holeStart, holeEnd, entry.CreatedAt,
                                cancellationToken))
                        {
                            isBlockedByHole = true;
                            blockingEntryCreatedAt = entry.CreatedAt;
                            break;
                        }

                        if (!await TryVoidRangeAsync(box.Box, holeStart, holeEnd, cancellationToken))
                        {
                            // An entry was written into the hole meanwhile, read again
                            voidRetries++;
                            reread = true;
                            break;
                        }

                        logger.UpdateLogHoleVoided(box.Box, holeStart, holeEnd);
                        UpdateLogMetrics.HoleVoided(box.Box.Type, holeEnd - holeStart + 1);
                    }

                    cursor = entry.Pts;
                    if (entry.Type == UpdateLogEntryType.Updates)
                    {
                        lastCommitDate = Math.Max(lastCommitDate, entry.Date);
                    }
                }

                if (reread)
                {
                    continue;
                }

                if (isBlockedByHole || entries.Count < batchSize)
                {
                    break;
                }
            }

            if (cursor > box.CommittedPts)
            {
                await store.AdvanceCommittedPtsAsync(box.Box, cursor, lastCommitDate, cancellationToken);
                box = box with { CommittedPts = cursor, LastCommitDate = lastCommitDate };
                box = await TrimAsync(box, cancellationToken);
            }

            if (isBlockedByHole)
            {
                _pendingHoleBoxes[box.Box] = blockingEntryCreatedAt;
            }
            else
            {
                _pendingHoleBoxes.TryRemove(box.Box, out _);
            }

            return (box, isBlockedByHole);
        }
        finally
        {
            boxLock.Release();
        }
    }

    /// <summary>
    /// Keeps at most <see cref="UpdateLogOptions.GetMaxPts"/> committed pts in the box. The floor is raised before the
    /// entries are deleted, a client below the new floor gets a too long difference.
    /// </summary>
    private async Task<UpdateBoxState> TrimAsync(UpdateBoxState box, CancellationToken cancellationToken)
    {
        var value = options.Value;
        var maxPts = Math.Max(value.GetMaxPts(box.Box.Type), 1);
        if (box.CommittedPts - box.FloorPts <= maxPts + Math.Max(value.TrimBatchSize, 0))
        {
            return box;
        }

        var floorPts = box.CommittedPts - maxPts;
        await store.RaiseFloorAsync(box.Box, floorPts, cancellationToken);
        var count = await store.DeleteEntriesUpToAsync(box.Box, floorPts, cancellationToken);
        UpdateLogMetrics.Trimmed(box.Box.Type, count);
        if (logger.IsEnabled(LogLevel.Debug))
        {
            logger.UpdateLogTrimmed(box.Box, floorPts, count);
        }

        return box with { FloorPts = floorPts };
    }

    /// <summary>
    /// Voids [ptsStart, pts] in chunks of at most <see cref="UpdateLogOptions.MaxEntryPtsCount"/> pts.
    /// Returns false when an entry uses part of the range.
    /// </summary>
    private async Task<bool> TryVoidRangeAsync(UpdateBoxKey box, int ptsStart, int pts, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        for (var chunkStart = ptsStart; chunkStart <= pts; chunkStart += MaxEntryPtsCount)
        {
            var chunkEnd = Math.Min(pts, chunkStart + MaxEntryPtsCount - 1);
            var voidEntry = new UpdateLogEntry
            {
                Box = box,
                Pts = chunkEnd,
                PtsCount = chunkEnd - chunkStart + 1,
                Date = (int)now.ToUnixTimeSeconds(),
                Type = UpdateLogEntryType.Void,
                CreatedAt = now.ToUnixTimeMilliseconds(),
                ExpireAt = GetExpireAt(box, now)
            };

            var insertResult = await store.TryInsertAsync(voidEntry, cancellationToken);
            if (!insertResult.IsInserted)
            {
                if (insertResult.Existing!.Type == UpdateLogEntryType.Void)
                {
                    // Voided concurrently
                    continue;
                }

                return false;
            }

            var overlapping = await store.GetOverlappingEntriesAsync(box, chunkStart, chunkEnd, MaxEntryPtsCount,
                cancellationToken);
            if (overlapping.Any(p => p.Type == UpdateLogEntryType.Updates))
            {
                await store.DeleteEntryAsync(box, chunkEnd, UpdateLogEntryType.Void, null, cancellationToken);
                return false;
            }
        }

        return true;
    }

    private DateTime GetExpireAt(UpdateBoxKey box, DateTimeOffset now)
    {
        return now.UtcDateTime + options.Value.GetRetention(box.Type);
    }

    private void LogPtsUnavailable(UpdateLogEntry entry, UpdateLogEntry existing)
    {
        if (existing.Type == UpdateLogEntryType.Void)
        {
            logger.UpdateLogEntryArrivedAfterItsPts(entry.Box, entry.Pts, entry.PtsCount, entry.SourceId);
        }
        else
        {
            logger.UpdateLogPtsIsUsedByAnother(entry.Box, entry.Pts, entry.SourceId, existing.Pts, existing.SourceId);
        }
    }

    private static UpdateLogDifference TooLong(UpdateBoxState state)
    {
        return new UpdateLogDifference([], state.CommittedPts, false, true, false);
    }
}
