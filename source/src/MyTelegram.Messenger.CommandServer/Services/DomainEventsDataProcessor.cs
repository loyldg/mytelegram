using MyTelegram.Domain.Aggregates.Temp;
using MyTelegram.Domain.Aggregates.UserName;
using MyTelegram.Messenger.Services.Caching;

namespace MyTelegram.Messenger.CommandServer.Services;

public class DomainEventsDataProcessor(
    IEventBus eventBus,
    IDomainEventMessageFactory domainEventMessageFactory,
    ICachedReadModelUpdater cachedReadModelUpdater,
    IUpdateOutboxStore updateOutboxStore,
    ILogger<DomainEventsDataProcessor> logger) : IDataProcessor<IReadOnlyCollection<IDomainEvent>>, ITransientDependency
{
    public async Task ProcessAsync(IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        await cachedReadModelUpdater.UpdateAsync(domainEvents, CancellationToken.None);

        var records = new List<(DomainEventMessage Message, long? OwnerPeerId)>(domainEvents.Count);
        foreach (var domainEvent in domainEvents)
        {
            var aggregateEvent = domainEvent.GetAggregateEvent();
            if (domainEvent.AggregateType == typeof(RpcResultAggregate) ||
                domainEvent.AggregateType == typeof(UpdatesAggregate) ||
                domainEvent.AggregateType == typeof(TempAggregate)
                )
            {
                continue;
            }
            if (aggregateEvent is IHasRequestInfo requestInfo)
            {
                var totalMilliseconds = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - requestInfo.RequestInfo.Date;
                if (totalMilliseconds > 500)
                {
                    logger.SlowDomainEventProcessing(domainEvent.GetAggregateEvent().GetType().Name, totalMilliseconds, requestInfo.RequestInfo.ReqMsgId);
                }
            }

            records.Add((domainEventMessageFactory.CreateDomainEventMessage(domainEvent), ResolveOutboxOwnerPeerId(domainEvent)));
        }

        await AddToOutboxAsync(records);
        foreach (var item in records)
        {
            await eventBus.PublishAsync(item.Message);
        }
    }

    internal static long? ResolveOutboxOwnerPeerId(IDomainEvent domainEvent)
    {
        var aggregateEvent = domainEvent.GetAggregateEvent();
        if (aggregateEvent is IHasUpdateRoutingKey { RoutingKey: not 0 } routingKey)
        {
            return routingKey.RoutingKey;
        }

        return aggregateEvent switch
        {
            SendOutboxMessageCompletedSagaEvent sendOutbox =>
                sendOutbox.MessageItem.ToPeer.PeerType == PeerType.Channel
                    ? sendOutbox.MessageItem.ToPeer.PeerId
                    : sendOutbox.MessageItem.SenderPeer.PeerId,
            OutboxMessageEditCompletedSagaEvent editOutbox =>
                editOutbox.NewMessageItem.ToPeer.PeerType == PeerType.Channel
                    ? editOutbox.NewMessageItem.ToPeer.PeerId
                    : editOutbox.NewMessageItem.OwnerPeer.PeerId,
            UserCreatedEvent { UserId: not 0 } userCreated => userCreated.UserId,
            UserNameUpdatedEvent { UserItem.UserId: not 0 } userNameUpdated => userNameUpdated.UserItem.UserId,
            UserNameChangedEvent { Peer.PeerId: not 0 } userNameChanged => userNameChanged.Peer.PeerId,
            UserNameCreatedEvent { Peer.PeerId: not 0 } userNameCreated => userNameCreated.Peer.PeerId,
            IHasRequestInfo { RequestInfo.UserId: not 0 } hasRequestInfo => hasRequestInfo.RequestInfo.UserId,
            _ => null
        };
    }

    private async Task AddToOutboxAsync(IReadOnlyCollection<(DomainEventMessage Message, long? OwnerPeerId)> records)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try
        {
            await updateOutboxStore.AddAsync(
                records.Select(p => new UpdateOutboxRecord(p.Message.EventId, p.Message, now, OwnerPeerId: p.OwnerPeerId)).ToList());
        }
        catch (Exception ex)
        {
            // The event bus still delivers the events, only the redelivery after a lost delivery is missing
            logger.UpdateOutboxAddFailed(ex, records.Count);
        }
    }
}