namespace MyTelegram.Messenger.Services.Interfaces;

public enum UpdateOutboxStatus
{
    Pending = 0,

    /// <summary>
    /// Delivered too many times without being handled, no longer redelivered.
    /// </summary>
    DeadLetter = 1
}

/// <summary>
/// A domain event forwarded from the command server to the query server, kept until the query server handled it.
/// </summary>
/// <param name="CreatedAt">Unix time in milliseconds.</param>
public sealed record UpdateOutboxRecord(
    string EventId,
    DomainEventMessage Message,
    long CreatedAt,
    int Attempts = 0,
    UpdateOutboxStatus Status = UpdateOutboxStatus.Pending,
    long? OwnerPeerId = null);

/// <summary>
/// Durable path of the domain events whose subscribers write update log entries. The event bus is the fast path,
/// a record left after a lost or failed delivery is delivered again.
/// </summary>
public interface IUpdateOutboxStore
{
    Task AddAsync(IReadOnlyCollection<UpdateOutboxRecord> records, CancellationToken cancellationToken = default);

    Task MarkHandledAsync(string eventId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Pending records created before <paramref name="createdBefore"/>, oldest first.
    /// </summary>
    Task<IReadOnlyList<UpdateOutboxRecord>> GetPendingAsync(long createdBefore, int limit,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts a delivery attempt, the record becomes a dead letter after <paramref name="maxAttempts"/> attempts.
    /// Returns the updated record, null when it was handled meanwhile or another delivery holds its lease.
    /// </summary>
    /// <param name="lease">
    /// The record is not claimed again (by this or another query server) for this time, while the redelivered event
    /// is handled.
    /// </param>
    Task<UpdateOutboxRecord?> AddAttemptAsync(string eventId, int maxAttempts, CancellationToken cancellationToken = default,
        TimeSpan? lease = null);

    /// <summary>
    /// Whether a pending record was created at or before <paramref name="createdAt"/>, optionally scoped to a single owner peer.
    /// </summary>
    Task<bool> HasPendingCreatedAtOrBeforeAsync(long createdAt, long? ownerPeerId = null,
        CancellationToken cancellationToken = default);
}
