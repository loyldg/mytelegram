namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// The pts of a hole were allocated before the entry after it was appended. If their domain event is still in the
/// outbox, it was added before that entry, so a pending record created at or before it may still write the hole.
/// </summary>
public sealed class UpdateOutboxPendingWriteChecker(IUpdateOutboxStore outboxStore) : IUpdateLogPendingWriteChecker
{
    public Task<bool> HasPendingWritesAsync(UpdateBoxKey box, int ptsStart, int pts, long successorCreatedAt,
        CancellationToken cancellationToken = default)
    {
        return outboxStore.HasPendingCreatedAtOrBeforeAsync(successorCreatedAt, box.OwnerId, cancellationToken);
    }
}
