namespace MyTelegram;

/// <summary>
/// Provides a stable queue routing key for domain/saga events (such as recipient-side inbox updates)
/// that do not carry a requester PermAuthKeyId, preventing global head-of-line blocking on queue 0.
/// </summary>
public interface IHasUpdateRoutingKey
{
    long RoutingKey { get; }
}
