namespace MyTelegram.Messenger.CommandServer.DomainEventHandlers;

public class AllDomainEventsHandler(
    IMessageQueueProcessor<IReadOnlyCollection<IDomainEvent>> domainEventsMessageQueueProcessor)
    : ISubscribeSynchronousToAll
{
    public Task HandleAsync(IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken cancellationToken)
    {
        var queueKey = 0L;
        foreach (var domainEvent in domainEvents)
        {
            var aggregateEvent = domainEvent.GetAggregateEvent();
            if (aggregateEvent is IHasUpdateRoutingKey { RoutingKey: not 0 } routingKeyOwner)
            {
                queueKey = routingKeyOwner.RoutingKey;
                break;
            }

            if (aggregateEvent is IHasRequestInfo hasRequestInfo)
            {
                var candidateKey = hasRequestInfo.RequestInfo.PermAuthKeyId != 0
                    ? hasRequestInfo.RequestInfo.PermAuthKeyId
                    : hasRequestInfo.RequestInfo.UserId;
                if (candidateKey != 0)
                {
                    queueKey = candidateKey;
                }
            }
        }

        if (queueKey == 0 && domainEvents.Count > 0)
        {
            var firstId = domainEvents.First().GetIdentity().Value;
            queueKey = ((uint)StringComparer.Ordinal.GetHashCode(firstId) % 128) + 1;
        }

        domainEventsMessageQueueProcessor.Enqueue(domainEvents, queueKey);

        return Task.CompletedTask;
    }
}