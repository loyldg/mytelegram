namespace MyTelegram.Messenger.Services.Interfaces;

/// <summary>
/// Remembers the random_id of the messages a user sent, so that a resent request does not create the message twice.
/// </summary>
public interface ISentRandomIdAppService
{
    /// <summary>
    /// Atomically reserves the random ids as pending and throws RANDOM_ID_DUPLICATE if one of them
    /// is already pending or was already sent by the sender.
    /// </summary>
    Task CheckRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds);

    /// <summary>
    /// Promotes reserved random ids to completed state with full retention TTL.
    /// </summary>
    Task SaveRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds);

    /// <summary>
    /// Releases pending reservations when message sending fails before command publication completes,
    /// allowing legitimate client retries.
    /// </summary>
    Task ReleaseRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds) => Task.CompletedTask;
}
