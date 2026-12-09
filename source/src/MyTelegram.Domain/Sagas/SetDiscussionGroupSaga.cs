namespace MyTelegram.Domain.Sagas;

[JsonConverter(typeof(SystemTextJsonSingleValueObjectConverter<SetDiscussionGroupSagaId>))]
public class SetDiscussionGroupSagaId(string value) : Identity<SetDiscussionGroupSagaId>(value), ISagaId;

public class
    SetDiscussionGroupSagaLocator : DefaultSagaLocator<SetDiscussionGroupSaga, SetDiscussionGroupSagaId>
{
    protected override SetDiscussionGroupSagaId CreateSagaId(string requestId)
    {
        return new SetDiscussionGroupSagaId(requestId);
    }
}

public class SetDiscussionGroupSagaState : AggregateState<SetDiscussionGroupSaga, SetDiscussionGroupSagaId,
    SetDiscussionGroupSagaState>,
    IApply<SetDiscussionGroupSagaStartedSagaEvent>,
    IApply<DiscussionGroupUpdatedSagaEvent>
{
    public RequestInfo RequestInfo { get; private set; } = default!;
    public long BroadcastChannelId { get; private set; }
    public long? GroupChannelId { get; private set; }

    public void Apply(SetDiscussionGroupSagaStartedSagaEvent aggregateEvent)
    {
        RequestInfo = aggregateEvent.RequestInfo;
        BroadcastChannelId = aggregateEvent.BroadcastChannelId;
        GroupChannelId = aggregateEvent.GroupChannelId;
    }

    public void Apply(DiscussionGroupUpdatedSagaEvent aggregateEvent)
    {
    }
}

public class SetDiscussionGroupSagaStartedSagaEvent(RequestInfo requestInfo, long broadcastChannelId = 0, long? groupChannelId = null)
    : AggregateEvent<SetDiscussionGroupSaga, SetDiscussionGroupSagaId>
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public long BroadcastChannelId { get; } = broadcastChannelId;
    public long? GroupChannelId { get; } = groupChannelId;
}

public class DiscussionGroupUpdatedSagaEvent : AggregateEvent<SetDiscussionGroupSaga, SetDiscussionGroupSagaId>
{

}

/// <summary>
/// Links a discussion group to a channel: the group is validated and linked first, then the channel,
/// and finally the previous discussion group of the channel is unlinked.
/// </summary>
public class SetDiscussionGroupSaga :
    MyInMemoryAggregateSaga<SetDiscussionGroupSaga,
        SetDiscussionGroupSagaId, SetDiscussionGroupSagaLocator>,
    ISagaIsStartedBy<TempAggregate, TempId, SetChannelDiscussionGroupStartedEvent>,
    ISagaHandles<ChannelAggregate, ChannelId, DiscussionGroupUpdatedEvent>,
    ISagaHandles<ChannelAggregate, ChannelId, LinkedChannelChangedEvent>
{
    private readonly SetDiscussionGroupSagaState _state = new();

    public SetDiscussionGroupSaga(SetDiscussionGroupSagaId id, IEventStore eventStore) : base(id, eventStore)
    {
        Register(_state);
    }

    public Task HandleAsync(IDomainEvent<TempAggregate, TempId, SetChannelDiscussionGroupStartedEvent> domainEvent,
        ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        Emit(new SetDiscussionGroupSagaStartedSagaEvent(aggregateEvent.RequestInfo, aggregateEvent.BroadcastChannelId,
            aggregateEvent.DiscussionGroupChannelId));

        if (aggregateEvent.DiscussionGroupChannelId.HasValue)
        {
            // The group checks that it can become a discussion group before the channel is changed
            Publish(new SetLinkedChannelIdCommand(ChannelId.Create(aggregateEvent.DiscussionGroupChannelId.Value),
                aggregateEvent.RequestInfo,
                aggregateEvent.BroadcastChannelId));
        }
        else
        {
            PublishSetDiscussionGroupCommand();
        }

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, LinkedChannelChangedEvent> domainEvent,
        ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        // Only the new discussion group continues the workflow, unlinking the previous group ends it
        if (domainEvent.AggregateEvent.ChannelId == _state.GroupChannelId &&
            domainEvent.AggregateEvent.LinkedChannelId == _state.BroadcastChannelId)
        {
            PublishSetDiscussionGroupCommand();
        }

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, DiscussionGroupUpdatedEvent> domainEvent,
        ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        Emit(new DiscussionGroupUpdatedSagaEvent());
        var oldGroupChannelId = domainEvent.AggregateEvent.OldGroupChannelId;
        if (oldGroupChannelId.HasValue && oldGroupChannelId != domainEvent.AggregateEvent.GroupChannelId)
        {
            Publish(new SetLinkedChannelIdCommand(ChannelId.Create(oldGroupChannelId.Value),
                _state.RequestInfo with { RequestId = Guid.NewGuid() },
                null));
        }

        return CompleteAsync(cancellationToken);
    }

    private void PublishSetDiscussionGroupCommand()
    {
        Publish(new SetDiscussionGroupCommand(ChannelId.Create(_state.BroadcastChannelId),
            _state.RequestInfo,
            _state.BroadcastChannelId,
            _state.GroupChannelId));
    }
}
