namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Used until a slow write path (update outbox) is registered: only the hole timeout decides.
/// </summary>
public sealed class NullUpdateLogPendingWriteChecker : IUpdateLogPendingWriteChecker
{
    public Task<bool> HasPendingWritesAsync(UpdateBoxKey box, int ptsStart, int pts, long successorCreatedAt,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(false);
    }
}
