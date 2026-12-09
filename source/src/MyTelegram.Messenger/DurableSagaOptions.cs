namespace MyTelegram.Messenger;

public sealed class DurableSagaOptions
{
    /// <summary>
    /// Age after which an <c>InFlight</c> durable saga checkpoint is considered stale and eligible for recovery scanning.
    /// </summary>
    public TimeSpan StaleThreshold { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Interval between background scans for stale <c>InFlight</c> durable sagas.
    /// </summary>
    public TimeSpan RecoveryInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Retention duration for completed durable saga records before TTL expiration.
    /// </summary>
    public TimeSpan CompletedRetention { get; set; } = TimeSpan.FromHours(1);

    /// <summary>
    /// Maximum recovery scans before a stuck saga is marked <see cref="Services.Interfaces.DurableSagaStatus.Failed"/>.
    /// </summary>
    public int MaxRecoveryAttempts { get; set; } = 5;

    /// <summary>
    /// Maximum number of stale records processed per recovery pass.
    /// </summary>
    public int BatchSize { get; set; } = 100;
}
