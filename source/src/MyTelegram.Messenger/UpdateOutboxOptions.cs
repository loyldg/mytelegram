namespace MyTelegram.Messenger;

public class UpdateOutboxOptions
{
    /// <summary>
    /// A record not handled for this long is delivered again. It must be longer than the normal processing delay of the
    /// query server, otherwise events are handled twice.
    /// </summary>
    public TimeSpan RedeliveryDelay { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan RedeliveryInterval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Deliveries of the outbox (after the first one through the event bus) before a record becomes a dead letter.
    /// </summary>
    public int MaxAttempts { get; set; } = 5;

    public int RedeliveryBatchSize { get; set; } = 100;
}
