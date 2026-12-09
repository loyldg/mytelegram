namespace MyTelegram.EventBus.RabbitMQ;

public class RabbitMqOptions
{
    public string HostName { get; set; } = string.Empty;
    public int Port { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Whether the direct exchange is declared durable. Defaults to false for backward compatibility
    /// with existing brokers; set to true on fresh deployments or alongside a new ExchangeName.
    /// </summary>
    public bool ExchangeDurable { get; set; } = false;

    /// <summary>
    /// RabbitMQ consumer QoS prefetch count.
    /// </summary>
    public ushort PrefetchCount { get; set; } = 256;

    /// <summary>
    /// Maximum worker concurrency for processing delivered messages before ACK.
    /// </summary>
    public int ConsumerConcurrency { get; set; } = 16;

    /// <summary>
    /// Number of in-process retry attempts before negatively acknowledging a failing delivery.
    /// </summary>
    public int ConsumerMaxRetries { get; set; } = 3;

    /// <summary>
    /// Enables a dead-letter exchange/queue binding when declaring new queues.
    /// </summary>
    public bool EnableDeadLetterExchange { get; set; } = false;
}