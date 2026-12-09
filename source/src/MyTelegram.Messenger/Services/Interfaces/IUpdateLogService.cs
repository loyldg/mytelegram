namespace MyTelegram.Messenger.Services.Interfaces;

/// <param name="Entries">Visible entries in (fromPts, StatePts]: void, redacted and hidden entries excluded.</param>
/// <param name="StatePts">The pts the client can move to: every pts up to it has been returned or is not visible.</param>
/// <param name="IsSlice">More committed entries follow StatePts.</param>
/// <param name="IsTooLong">Updates after the client pts are not available (below the floor or removed by the retention).</param>
/// <param name="IsBlockedByHole">A pending hole stops the difference before the last appended entry.</param>
public sealed record UpdateLogDifference(
    IReadOnlyList<UpdateLogEntry> Entries,
    int StatePts,
    bool IsSlice,
    bool IsTooLong,
    bool IsBlockedByHole);

public enum UpdateLogAppendStatus
{
    Appended,

    /// <summary>
    /// The same entry (same source) was appended before, a repeated delivery.
    /// </summary>
    Duplicate,

    /// <summary>
    /// The pts of the entry can no longer be used (it was voided after the hole timeout, or another entry has it).
    /// Nothing was stored: allocate new pts with <see cref="IUpdateLogService.ReallocatePtsAsync"/>,
    /// rebuild the entry with them and append it again.
    /// </summary>
    PtsUnavailable,

    /// <summary>
    /// The pts was handed out before the log of the box existed, the entry is not stored.
    /// </summary>
    BelowFloor
}

public readonly record struct UpdateLogAppendResult(UpdateLogAppendStatus Status, int Pts);

/// <summary>
/// Appends pts-consuming updates to the per-box log and reads them back up to the commit horizon:
/// the largest pts such that every lower pts has an entry, so a difference never skips an update still being written.
/// </summary>
public interface IUpdateLogService
{
    Task<UpdateLogAppendResult> AppendAsync(UpdateLogEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks pts that were allocated but will not be used (the operation failed), so the horizon does not wait for them.
    /// Returns false when an entry already uses some of them.
    /// </summary>
    Task<bool> VoidAsync(UpdateBoxKey box, int pts, int ptsCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// Allocates new pts for an entry whose pts became unavailable, returns the pts after the entry.
    /// </summary>
    Task<int> ReallocatePtsAsync(UpdateBoxKey box, int ptsCount, CancellationToken cancellationToken = default);

    /// <summary>
    /// The committed state of a box, null when the box does not exist.
    /// </summary>
    Task<UpdateBoxState?> GetCommittedStateAsync(UpdateBoxKey box, CancellationToken cancellationToken = default);

    /// <summary>
    /// The stored states of the boxes, the committed pts may lag behind while a hole is pending.
    /// </summary>
    Task<IReadOnlyList<UpdateBoxState>> GetCommittedStatesAsync(IReadOnlyCollection<UpdateBoxKey> boxes,
        CancellationToken cancellationToken = default);

    Task<UpdateLogDifference> GetDifferenceAsync(UpdateBoxKey box, int fromPts, int limit, long? viewerUserId = null,
        CancellationToken cancellationToken = default, long? viewerAuthKeyId = null);

    /// <summary>
    /// Advances the commit horizon of boxes that currently have pending holes whose timeout has elapsed,
    /// returning the boxes whose committed pts moved forward.
    /// </summary>
    Task<IReadOnlyList<UpdateBoxState>> SweepPendingHolesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the snapshots of deleted messages from the log of the box.
    /// </summary>
    Task RedactSnapshotsAsync(UpdateBoxKey box, IReadOnlyCollection<int> messageIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes acknowledged encrypted message payloads for a device up to <paramref name="maxQts"/>.
    /// </summary>
    Task RedactQtsEntriesAsync(UpdateBoxKey box, long permAuthKeyId, int maxQts,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Tells whether pts are still being written by a slow path (e.g. an update outbox record waiting for redelivery),
/// a hole covering such pts must not be voided.
/// </summary>
public interface IUpdateLogPendingWriteChecker
{
    /// <param name="successorCreatedAt">Unix time in milliseconds when the entry right after the hole was appended.</param>
    Task<bool> HasPendingWritesAsync(UpdateBoxKey box, int ptsStart, int pts, long successorCreatedAt,
        CancellationToken cancellationToken = default);
}
