namespace MyTelegram.Messenger.QueryServer.EventHandlers;

public class DistributedDomainEventHandler(
    IEventJsonSerializer eventJsonSerializer,
    ILogger<DistributedDomainEventHandler> logger,
    IMessageQueueProcessor<IDomainEvent> messageQueueProcessor )
    : IEventHandler<DomainEventMessage>, ITransientDependency
{
    public Task HandleEventAsync(DomainEventMessage eventData)
    {
        var domainEvent = eventJsonSerializer.Deserialize(eventData.Message, new Metadata(eventData.Headers));

        var queueKey = 0L;
        var aggregateEvent = domainEvent.GetAggregateEvent();
        if (aggregateEvent is IHasUpdateRoutingKey { RoutingKey: not 0 } routingKeyOwner)
        {
            queueKey = routingKeyOwner.RoutingKey;
        }

        if (aggregateEvent is IHasRequestInfo hasRequestInfo)
        {
            if (queueKey == 0)
            {
                queueKey = hasRequestInfo.RequestInfo.PermAuthKeyId != 0
                    ? hasRequestInfo.RequestInfo.PermAuthKeyId
                    : hasRequestInfo.RequestInfo.UserId;
            }

            var totalMilliseconds =
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - hasRequestInfo.RequestInfo.Date;
            const int maxMillSeconds = 500;

            if (totalMilliseconds > maxMillSeconds)
            {
                logger.SlowDistributedDomainEvent(domainEvent.GetAggregateEvent().GetType().Name, totalMilliseconds, hasRequestInfo.RequestInfo.ReqMsgId);
            }
        }

        if (queueKey == 0)
        {
            // Spread remaining background/system events across fixed shards instead of funneling all into queue 0.
            queueKey = ((uint)StringComparer.Ordinal.GetHashCode(domainEvent.GetIdentity().Value) % 128) + 1;
        }

        // Not delivered again by the outbox while it waits in the queue or is handled
        UpdateOutboxInFlightTracker.Begin(domainEvent.Metadata.EventId.Value);
        messageQueueProcessor.Enqueue(domainEvent, queueKey);

        return Task.CompletedTask;
    }
}