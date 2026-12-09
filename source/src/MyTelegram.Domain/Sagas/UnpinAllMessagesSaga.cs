namespace MyTelegram.Domain.Sagas;

[JsonConverter(typeof(SystemTextJsonSingleValueObjectConverter<UnpinAllMessagesSagaId>))]
public class UnpinAllMessagesSagaId(string value) : SingleValueObject<string>(value), ISagaId;

public class UnPinAllMessagesSagaLocator : DefaultSagaLocator<UnpinAllMessagesSaga, UnpinAllMessagesSagaId>
{
    protected override UnpinAllMessagesSagaId CreateSagaId(string requestId)
    {
        return new UnpinAllMessagesSagaId(requestId);
    }
}

public class
    UnpinAllMessagesSagaState : AggregateState<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllMessagesSagaState>,
    IApply<UnpinAllMessagesStartedSagaEvent>,
    IApply<MessageUnpinnedSagaEvent>,
    IApply<UnpinAllMessagesCompletedSagaEvent>,
    IApply<UnpinAllParticipantMessagesCompletedSagaEvent>
{
    public RequestInfo RequestInfo { get; private set; } = default!;
    public IReadOnlyCollection<SimpleMessageItem> MessageItems { get; private set; } = default!;

    public Peer ToPeer { get; private set; } = default!;
    public bool HasMore { get; private set; }
    public long? OwnerUserId { get; private set; }
    public long EffectiveUserId => OwnerUserId ?? RequestInfo.UserId;

    // key=ownerPeerId
    public Dictionary<long, UnPinnedItem> UnPinnedItems { get; set; } = new();
    public int TotalCount { get; private set; }
    public int UnPinnedCount { get; private set; }

    public void Apply(UnpinAllMessagesStartedSagaEvent aggregateEvent)
    {
        RequestInfo = aggregateEvent.RequestInfo;
        ToPeer = aggregateEvent.ToPeer;
        TotalCount = aggregateEvent.MessageItems.Count;
        MessageItems = aggregateEvent.MessageItems;
        HasMore = aggregateEvent.HasMore;
        OwnerUserId = aggregateEvent.OwnerUserId;
    }

    public void Apply(MessageUnpinnedSagaEvent aggregateEvent)
    {
        if (!UnPinnedItems.TryGetValue(aggregateEvent.OwnerPeerId, out var item))
        {
            item = new(aggregateEvent.OwnerPeerId, [], aggregateEvent.Pts);
            UnPinnedItems.TryAdd(aggregateEvent.OwnerPeerId, item);
        }

        item.MessageIds.Add(aggregateEvent.MessageId);
        item.Pts = aggregateEvent.Pts;

        UnPinnedCount++;
    }

    public class UnPinnedItem(long userId, List<int> messageIds, int pts)
    {
        public long UserId { get; set; } = userId;
        public List<int> MessageIds { get; } = messageIds;
        public int Pts { get; set; } = pts;
    }

    public void Apply(UnpinAllMessagesCompletedSagaEvent aggregateEvent)
    {
    }

    public void Apply(UnpinAllParticipantMessagesCompletedSagaEvent aggregateEvent)
    {
    }
}

public class UnpinAllMessagesStartedSagaEvent(
    RequestInfo requestInfo,
    IReadOnlyCollection<SimpleMessageItem> messageItems,
    Peer toPeer,
    bool hasMore = false,
    long? ownerUserId = null)
    : AggregateEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId>
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public IReadOnlyCollection<SimpleMessageItem> MessageItems { get; } = messageItems;
    public Peer ToPeer { get; } = toPeer;
    public bool HasMore { get; } = hasMore;
    public long? OwnerUserId { get; } = ownerUserId;
}

public class MessageUnpinnedSagaEvent(long ownerPeerId, int messageId, int pts) : AggregateEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId>
{
    public long OwnerPeerId { get; } = ownerPeerId;
    public int MessageId { get; } = messageId;
    public int Pts { get; } = pts;
}

public class UnpinAllMessagesSaga : MyInMemoryAggregateSaga<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnPinAllMessagesSagaLocator>,
        ISagaIsStartedBy<TempAggregate, TempId, UnpinAllMessagesStartedEvent>,
        ISagaHandles<MessageAggregate, MessageId, MessageUnpinnedEvent>
{
    private readonly UnpinAllMessagesSagaState _state = new();
    private readonly IIdGenerator _idGenerator;

    public UnpinAllMessagesSaga(UnpinAllMessagesSagaId id, IEventStore eventStore, IIdGenerator idGenerator) : base(id, eventStore)
    {
        _idGenerator = idGenerator;
        Register(_state);
    }

    public Task HandleAsync(IDomainEvent<TempAggregate, TempId, UnpinAllMessagesStartedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        Emit(new UnpinAllMessagesStartedSagaEvent(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.MessageItems, domainEvent.AggregateEvent.ToPeer,
            domainEvent.AggregateEvent.HasMore, domainEvent.AggregateEvent.OwnerUserId));

        foreach (var item in domainEvent.AggregateEvent.MessageItems)
        {
            var command = new UnpinMessageCommand(MessageId.Create(item.OwnerPeerId, item.MessageId),
                domainEvent.AggregateEvent.RequestInfo);
            Publish(command);
        }

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessageUnpinnedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        Emit(new MessageUnpinnedSagaEvent(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.MessageId, 0));

        return HandleUnpinnedMessagesCompletedAsync(cancellationToken);
    }

    private async Task HandleUnpinnedMessagesCompletedAsync(CancellationToken cancellationToken)
    {
        if (_state.UnPinnedCount == _state.TotalCount)
        {
            var toPeer = _state.ToPeer;
            if (toPeer.PeerType == PeerType.User)
            {
                toPeer = new Peer(PeerType.User, _state.EffectiveUserId);
            }
            // Allocate one contiguous pts block per box once all messages are unpinned
            foreach (var kv in _state.UnPinnedItems)
            {
                var item = kv.Value;
                var pts = await _idGenerator.NextIdAsync(IdType.Pts, item.UserId, item.MessageIds.Count, cancellationToken);
                if (_state.ToPeer.PeerType == PeerType.Channel || item.UserId == _state.EffectiveUserId)
                {
                    // A positive offset tells the client to call messages.unpinAllMessages again, only set it when the page was full
                    var offset = _state.HasMore ? item.MessageIds.Max() : 0;

                    Emit(new UnpinAllMessagesCompletedSagaEvent(_state.RequestInfo, _state.ToPeer, pts, item.MessageIds.Count, offset, item.MessageIds, _state.OwnerUserId));
                }
                else
                {
                    Emit(new UnpinAllParticipantMessagesCompletedSagaEvent(item.UserId, toPeer, pts, item.MessageIds.Count, item.MessageIds));
                }
            }

            await CompleteAsync(cancellationToken);
        }
    }
}

public class UnpinAllParticipantMessagesCompletedSagaEvent(long ownerPeerId, Peer toPeer, int pts, int ptsCount, List<int> messageIds)
    : AggregateEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId>
{
    public long OwnerPeerId { get; } = ownerPeerId;
    public Peer ToPeer { get; } = toPeer;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public List<int> MessageIds { get; } = messageIds;
}

public class UnpinAllMessagesCompletedSagaEvent(RequestInfo requestInfo, Peer toPeer, int pts, int ptsCount, int offset, List<int> messageIds, long? ownerUserId = null)
    : AggregateEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId>
{
    public long? OwnerUserId { get; } = ownerUserId;
    public RequestInfo RequestInfo { get; } = requestInfo;
    public Peer ToPeer { get; } = toPeer;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public int Offset { get; } = offset;
    public List<int> MessageIds { get; } = messageIds;
}
