namespace MyTelegram.Messenger.Services.Impl;

public sealed class UpdateLogWriter(
    IUpdateLogService updateLogService,
    IUpdateLogStore store,
    ILogger<UpdateLogWriter> logger) : IUpdateLogWriter
{
    private const int LockCount = 64;
    private const int MaxReallocations = 3;
    private readonly SemaphoreSlim[] _boxLocks = Enumerable.Range(0, LockCount).Select(_ => new SemaphoreSlim(1, 1)).ToArray();

    public Task<IUpdates> WriteUpdatesAsync(long ownerPeerId,
        IUpdates updates,
        long? onlyVisibleToUserId = null,
        IReadOnlyCollection<long>? users = null,
        IReadOnlyCollection<long>? chats = null,
        CancellationToken cancellationToken = default,
        long? onlyVisibleToAuthKeyId = null)
    {
        return WriteUpdatesAsync(ownerPeerId, updates, onlyVisibleToUserId, users, chats, cancellationToken,
            onlyVisibleToAuthKeyId, excludeAuthKeyId: null);
    }

    public async Task<IUpdates> WriteUpdatesAsync(long ownerPeerId,
        IUpdates updates,
        long? onlyVisibleToUserId,
        IReadOnlyCollection<long>? users,
        IReadOnlyCollection<long>? chats,
        CancellationToken cancellationToken,
        long? onlyVisibleToAuthKeyId,
        long? excludeAuthKeyId)
    {
        var visibleToAuthKeyId = onlyVisibleToAuthKeyId is not (null or 0) ? onlyVisibleToAuthKeyId : null;
        var excludedAuthKeyId = excludeAuthKeyId is not (null or 0) ? excludeAuthKeyId : null;
        var entries = UpdateLogEntryFactory.Create(ownerPeerId, updates, UpdateLogSourceContext.EventId,
            onlyVisibleToUserId, users, chats, visibleToAuthKeyId);
        foreach (var entry in entries)
        {
            try
            {
                var result = await WriteAsync(entry, cancellationToken);
                if (result.Status == UpdateLogAppendStatus.PtsUnavailable)
                {
                    UpdateLogSourceContext.ReportFailedWrite();
                }
                else if (result.Status is UpdateLogAppendStatus.Appended or UpdateLogAppendStatus.Duplicate && result.Pts != entry.Pts)
                {
                    // Propagate shifted pts to top-level short updates (TUpdateShortMessage/TUpdateShortSentMessage)
                    UpdateLogEntryFactory.ShiftShortUpdatePts(updates, result.Pts - entry.Pts);
                }
            }
            catch
            {
                UpdateLogSourceContext.ReportFailedWrite();
                throw;
            }
        }

        var seqEntry = UpdateLogEntryFactory.CreateSeqEntry(ownerPeerId, updates, UpdateLogSourceContext.EventId,
            visibleToAuthKeyId, excludedAuthKeyId);
        var seq = 0;
        if (seqEntry != null)
        {
            try
            {
                seq = await WriteSeqAsync(seqEntry, cancellationToken);
            }
            catch
            {
                UpdateLogSourceContext.ReportFailedWrite();
                throw;
            }

            if (seq == 0)
            {
                UpdateLogSourceContext.ReportFailedWrite();
            }
        }

        return WithSeq(updates, seq);
    }

    /// <summary>
    /// Allocates the seq of the entry and writes it, a repeated delivery gets the seq of the first one.
    /// </summary>
    /// <returns>The seq, 0 when the entry could not be written.</returns>
    private async Task<int> WriteSeqAsync(UpdateLogEntry entry, CancellationToken cancellationToken)
    {
        var boxLock = _boxLocks[(uint)entry.Box.GetHashCode() % LockCount];
        await boxLock.WaitAsync(cancellationToken);
        try
        {
            if (entry.SourceId != null &&
                await store.FindBySourceIdAsync(entry.Box, entry.SourceId, cancellationToken) is { } existing)
            {
                return existing.Pts;
            }

            for (var i = 0; i < MaxReallocations; i++)
            {
                // Allocated and written under the box lock, so the seq of a box has no holes unless the process stops
                var seq = await updateLogService.ReallocatePtsAsync(entry.Box, 1, cancellationToken);
                var result = await updateLogService.AppendAsync(entry with
                {
                    Pts = seq,
                    SourceId = entry.SourceId ?? UpdateLogEntryFactory.CreateSourceId(null, entry.Box, seq)
                }, cancellationToken);
                if (result.Status is UpdateLogAppendStatus.Appended or UpdateLogAppendStatus.Duplicate)
                {
                    return result.Pts;
                }

                logger.UpdateLogSeqIsUnavailable(entry.Box, seq, entry.SourceId);
                UpdateLogMetrics.Reallocated(entry.Box.Type);
            }

            logger.UpdateLogSeqEntryCouldNotBe(entry.Box, entry.SourceId);
            return 0;
        }
        finally
        {
            boxLock.Release();
        }
    }

    /// <summary>
    /// Sets the seq of the updates. 0 is set too: the same object may have been pushed to another user with its seq.
    /// </summary>
    private static IUpdates WithSeq(IUpdates updates, int seq)
    {
        switch (updates)
        {
            case TUpdates tUpdates:
                tUpdates.Seq = seq;
                return tUpdates;
            case TUpdatesCombined updatesCombined:
                updatesCombined.SeqStart = seq;
                updatesCombined.Seq = seq;
                return updatesCombined;
            case TUpdateShort updateShort when seq != 0:
                // updateShort has no seq
                return new TUpdates
                {
                    Updates = [updateShort.Update],
                    Users = [],
                    Chats = [],
                    Date = updateShort.Date,
                    Seq = seq
                };
            default:
                return updates;
        }
    }

    public async Task<UpdateLogAppendResult> WriteAsync(UpdateLogEntry entry, CancellationToken cancellationToken = default)
    {
        var consumedPtsCount = UpdateLogEntryFactory.GetConsumedPtsCount(entry);
        if (entry.Box.Type != UpdateBoxType.Seq && consumedPtsCount != entry.PtsCount)
        {
            // The pts of the updates were not allocated as one range, the gaps inside the entry are covered by it
            logger.UpdateLogEntryPtsAreNotContiguous(entry.Box, entry.PtsStart, entry.Pts, consumedPtsCount);
        }

        // Entries of one box are written one after the other
        var boxLock = _boxLocks[(uint)entry.Box.GetHashCode() % LockCount];
        await boxLock.WaitAsync(cancellationToken);
        try
        {
            var result = await updateLogService.AppendAsync(entry, cancellationToken);
            for (var i = 0; i < MaxReallocations && result.Status == UpdateLogAppendStatus.PtsUnavailable; i++)
            {
                // A repeated delivery of an entry that already got new pts
                var existing = await store.FindBySourceIdAsync(entry.Box, entry.SourceId!, cancellationToken);
                if (existing != null)
                {
                    if (existing.Pts != entry.Pts)
                    {
                        UpdateLogEntryFactory.ShiftPts(entry.Updates, existing.Pts - entry.Pts);
                    }

                    return new UpdateLogAppendResult(UpdateLogAppendStatus.Duplicate, existing.Pts);
                }

                var newPts = await updateLogService.ReallocatePtsAsync(entry.Box, entry.PtsCount, cancellationToken);
                logger.UpdateLogEntryGetsNewPts(entry.Box, entry.Pts, newPts, entry.SourceId);
                UpdateLogMetrics.Reallocated(entry.Box.Type);
                UpdateLogEntryFactory.ShiftPts(entry.Updates, newPts - entry.Pts);
                entry = entry with { Pts = newPts };
                result = await updateLogService.AppendAsync(entry, cancellationToken);
            }

            if (result.Status == UpdateLogAppendStatus.PtsUnavailable)
            {
                logger.UpdateLogEntryCouldNotBeWritten(entry.Box, entry.Pts, entry.SourceId);
            }
            else if (result.Status is UpdateLogAppendStatus.Appended or UpdateLogAppendStatus.Duplicate)
            {
                await RedactDeletedMessagesAsync(entry, cancellationToken);
            }

            return result;
        }
        finally
        {
            boxLock.Release();
        }
    }

    /// <summary>
    /// Deleted messages must not stay readable in the snapshots of earlier entries of the box.
    /// </summary>
    private Task RedactDeletedMessagesAsync(UpdateLogEntry entry, CancellationToken cancellationToken)
    {
        var deletedMessageIds = entry.Updates?
            .SelectMany(p => p switch
            {
                TUpdateDeleteMessages deleteMessages => deleteMessages.Messages,
                TUpdateDeleteChannelMessages deleteChannelMessages => deleteChannelMessages.Messages,
                _ => (IEnumerable<int>)[]
            })
            .Distinct()
            .ToList();

        return deletedMessageIds is { Count: > 0 }
            ? updateLogService.RedactSnapshotsAsync(entry.Box, deletedMessageIds, cancellationToken)
            : Task.CompletedTask;
    }
}
