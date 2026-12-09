namespace MyTelegram.Messenger.Services.Interfaces;

/// <summary>
/// Writes update log entries one box at a time, and gives an entry new pts when its pts became unavailable.
/// </summary>
public interface IUpdateLogWriter
{
    /// <summary>
    /// Writes the entries of updates pushed for <paramref name="ownerPeerId"/> (only the pts-consuming updates of its
    /// own box). When an entry gets new pts, the pts of the updates are changed in place before they are pushed.
    /// Account state updates of a user are also written to its updates sequence (seq).
    /// </summary>
    /// <returns>The updates to push: <paramref name="updates"/> with the seq set, or a <see cref="TUpdates"/> that wraps
    /// an <see cref="TUpdateShort"/> when it got a seq.</returns>
    Task<IUpdates> WriteUpdatesAsync(long ownerPeerId,
        IUpdates updates,
        long? onlyVisibleToUserId = null,
        IReadOnlyCollection<long>? users = null,
        IReadOnlyCollection<long>? chats = null,
        CancellationToken cancellationToken = default,
        long? onlyVisibleToAuthKeyId = null);

    Task<IUpdates> WriteUpdatesAsync(long ownerPeerId,
        IUpdates updates,
        long? onlyVisibleToUserId,
        IReadOnlyCollection<long>? users,
        IReadOnlyCollection<long>? chats,
        CancellationToken cancellationToken,
        long? onlyVisibleToAuthKeyId,
        long? excludeAuthKeyId) =>
        WriteUpdatesAsync(ownerPeerId, updates, onlyVisibleToUserId, users, chats, cancellationToken, onlyVisibleToAuthKeyId);

    Task<UpdateLogAppendResult> WriteAsync(UpdateLogEntry entry, CancellationToken cancellationToken = default);
}
