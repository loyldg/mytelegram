namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Creates the update box when the pts/qts/seq counter of its owner is created, and voids any orphaned segment gap
/// left behind by an ungraceful restart when the first segment of an existing counter is reserved in a new process.
/// </summary>
public sealed class UpdateBoxCounterCreationListener(
    IUpdateLogStore store,
    IUpdateLogPendingWriteChecker? pendingWriteChecker = null,
    IOptions<UpdateLogOptions>? options = null,
    ILogger<UpdateBoxCounterCreationListener>? logger = null,
    TimeProvider? timeProvider = null)
    : IIdCounterCreationListener
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private readonly UpdateLogOptions _options = options?.Value ?? new UpdateLogOptions();

    public async Task OnCounterCreatingAsync(IdType idType, long key, long floorId,
        CancellationToken cancellationToken = default)
    {
        var box = ToUpdateBoxKey(idType, key);
        if (box == null)
        {
            return;
        }

        await store.CreateBoxAsync(box.Value, checked((int)floorId), _timeProvider.GetUtcNow().ToUnixTimeMilliseconds(),
            cancellationToken);
    }

    public async Task OnFirstSegmentReservedAsync(IdType idType, long key, long firstId,
        CancellationToken cancellationToken = default)
    {
        var box = ToUpdateBoxKey(idType, key);
        if (box == null)
        {
            return;
        }

        var state = await store.GetBoxAsync(box.Value, cancellationToken);
        if (state == null || firstId <= state.CommittedPts + 1)
        {
            return;
        }

        var holeStart = state.CommittedPts + 1;
        var holeEnd = checked((int)firstId - 1);
        var now = _timeProvider.GetUtcNow();

        // Never void when an outbox record may still deliver an entry into the gap
        if (pendingWriteChecker != null &&
            await pendingWriteChecker.HasPendingWritesAsync(box.Value, holeStart, holeEnd,
                now.ToUnixTimeMilliseconds(), cancellationToken))
        {
            return;
        }

        // If any entry already exists above CommittedPts (e.g. from another active node), leave hole handling to AdvanceHorizonAsync
        var existingAfterHorizon = await store.GetEntriesAsync(box.Value, state.CommittedPts, 1, cancellationToken);
        if (existingAfterHorizon.Count > 0)
        {
            return;
        }

        var maxEntryPtsCount = Math.Max(_options.MaxEntryPtsCount, 1);
        var expireAt = now.UtcDateTime + _options.GetRetention(box.Value.Type);
        for (var chunkStart = holeStart; chunkStart <= holeEnd; chunkStart += maxEntryPtsCount)
        {
            var chunkEnd = Math.Min(holeEnd, chunkStart + maxEntryPtsCount - 1);
            var voidEntry = new UpdateLogEntry
            {
                Box = box.Value,
                Pts = chunkEnd,
                PtsCount = chunkEnd - chunkStart + 1,
                Date = (int)now.ToUnixTimeSeconds(),
                Type = UpdateLogEntryType.Void,
                CreatedAt = now.ToUnixTimeMilliseconds(),
                ExpireAt = expireAt
            };

            var insertResult = await store.TryInsertAsync(voidEntry, cancellationToken);
            if (!insertResult.IsInserted)
            {
                if (insertResult.Existing!.Type == UpdateLogEntryType.Void)
                {
                    continue;
                }

                return;
            }

            var overlapping = await store.GetOverlappingEntriesAsync(box.Value, chunkStart, chunkEnd, maxEntryPtsCount,
                cancellationToken);
            if (overlapping.Any(p => p.Type == UpdateLogEntryType.Updates))
            {
                await store.DeleteEntryAsync(box.Value, chunkEnd, UpdateLogEntryType.Void, null, cancellationToken);
                return;
            }
        }

        logger?.OrphanedUpdateLogHoleVoided(box.Value, holeStart, holeEnd);
        UpdateLogMetrics.HoleVoided(box.Value.Type, holeEnd - holeStart + 1);
    }

    private static UpdateBoxKey? ToUpdateBoxKey(IdType idType, long key) => idType switch
    {
        IdType.Pts => UpdateBoxKey.ForPts(key),
        IdType.Qts => UpdateBoxKey.ForQts(key),
        IdType.Seq => UpdateBoxKey.ForSeq(key),
        _ => null
    };
}
