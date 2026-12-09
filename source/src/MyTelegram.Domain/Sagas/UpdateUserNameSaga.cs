namespace MyTelegram.Domain.Sagas;

/// <summary>
/// Claim the new username on <see cref="UserNameAggregate"/>, apply it to the owner (user or channel),
/// then release the old username using the old value recorded by the owner aggregate.
/// </summary>
public class UpdateUserNameSaga(UpdateUserNameSagaId id, IEventStore eventStore)
    : MyInMemoryAggregateSaga<UpdateUserNameSaga, UpdateUserNameSagaId, UpdateUserNameSagaLocator>(id, eventStore),
        ISagaIsStartedBy<UserNameAggregate, UserNameId, UserNameChangedEvent>,
        ISagaHandles<UserAggregate, UserId, UserNameUpdatedEvent>,
        ISagaHandles<ChannelAggregate, ChannelId, ChannelUserNameChangedEvent>,
        IApply<UpdateUserNameStartedSagaEvent>
{
    public void Apply(UpdateUserNameStartedSagaEvent aggregateEvent)
    {
    }

    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelUserNameChangedEvent> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        ReleaseOldUserName(domainEvent.AggregateEvent.OldUserName, domainEvent.AggregateEvent.UserName,
            domainEvent.AggregateEvent.ChannelId.ToChannelPeer());

        return CompleteAsync(cancellationToken);
    }

    public Task HandleAsync(IDomainEvent<UserAggregate, UserId, UserNameUpdatedEvent> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        ReleaseOldUserName(domainEvent.AggregateEvent.OldUserName, domainEvent.AggregateEvent.UserItem.UserName,
            domainEvent.AggregateEvent.UserItem.UserId.ToUserPeer());

        return CompleteAsync(cancellationToken);
    }

    public Task HandleAsync(IDomainEvent<UserNameAggregate, UserNameId, UserNameChangedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        // The saga must have an event, otherwise it stays new and the owner events below (ISagaHandles) are ignored
        Emit(new UpdateUserNameStartedSagaEvent());
        switch (aggregateEvent.Peer.PeerType)
        {
            case PeerType.User:
                Publish(new UpdateUserNameCommand2(UserId.Create(aggregateEvent.Peer.PeerId),
                    aggregateEvent.RequestInfo,
                    aggregateEvent.UserName ?? string.Empty));
                break;

            case PeerType.Channel:
                Publish(new UpdateChannelUserNameCommand(ChannelId.Create(aggregateEvent.Peer.PeerId),
                    aggregateEvent.RequestInfo,
                    aggregateEvent.UserName ?? string.Empty));
                break;
        }

        // The old username is released after the owner aggregate is updated (see the handlers above),
        // the old value in this event comes from a read model and may be stale.
        return Task.CompletedTask;
    }

    private void ReleaseOldUserName(string? oldUserName, string? newUserName, Peer ownerPeer)
    {
        if (string.IsNullOrEmpty(oldUserName) ||
            string.Equals(oldUserName, newUserName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        Publish(new DeleteUserNameCommand(UserNameId.Create(oldUserName), ownerPeer));
    }
}
