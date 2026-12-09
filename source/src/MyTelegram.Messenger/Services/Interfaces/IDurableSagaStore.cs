namespace MyTelegram.Messenger.Services.Interfaces;

public enum DurableSagaStatus
{
    InFlight = 0,
    Completed = 1,
    Failed = 2
}

public sealed record DurableSagaRecord(
    string SagaId,
    string SagaType,
    DurableSagaStatus Status,
    int Version,
    IReadOnlyList<string> PendingCommandTypes,
    long CreatedAt,
    long UpdatedAt,
    int RecoveryAttempts = 0,
    string? LastError = null,
    DateTime? ExpireAt = null);

/// <summary>
/// Tracks in-flight checkpoints for <see cref="MyTelegram.EventFlow.IDurableSaga"/> instances so crashes mid-saga
/// or between commit and command publication are visible and recoverable.
/// </summary>
public interface IDurableSagaStore
{
    Task UpsertInFlightAsync(DurableSagaRecord record, CancellationToken cancellationToken = default);

    Task MarkCompletedAsync(string sagaId, long completedAtMs, DateTime expireAt,
        CancellationToken cancellationToken = default);

    Task MarkPublishFailedAsync(string sagaId, string error, long updatedAtMs,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DurableSagaRecord>> GetStaleInFlightAsync(long updatedBeforeMs, int maxAttempts, int limit,
        CancellationToken cancellationToken = default);

    Task RecordRecoveryAttemptAsync(string sagaId, int attempts, DurableSagaStatus status, string? error,
        long updatedAtMs, DateTime? expireAt = null, CancellationToken cancellationToken = default);

    Task<DurableSagaRecord?> GetAsync(string sagaId, CancellationToken cancellationToken = default);
}
