namespace MyTelegram.Domain.Sagas;

public class ReadHistoryPtsIncrementedSagaEvent
    (RequestInfo requestInfo, long userId, int pts) : AggregateEvent<ReadHistorySaga, ReadHistorySagaId>,
        IHasRequestInfo
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public long UserId { get; } = userId;
    public int Pts { get; } = pts;
}

public class ReadHistoryStartedSagaEvent(RequestInfo requestInfo, long? ownerUserId = null) : AggregateEvent<ReadHistorySaga, ReadHistorySagaId>
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public long? OwnerUserId { get; } = ownerUserId;
}

public class UpdateInboxMaxIdCompletedSagaEvent(RequestInfo requestInfo, int maxId, int pts, long? ownerUserId = null, long? toPeerId = null, bool alreadyRead = false) : RequestAggregateEvent2<ReadHistorySaga, ReadHistorySagaId>(requestInfo)
{
    public int MaxId { get; } = maxId;
    public int Pts { get; } = pts;
    public long? OwnerUserId { get; } = ownerUserId;
    public long? ToPeerId { get; } = toPeerId;

    /// <summary>
    /// The inbox was already read up to <see cref="MaxId"/>: no pts was consumed and nothing should be pushed.
    /// </summary>
    public bool AlreadyRead { get; } = alreadyRead;
}

public class UpdateOutboxMaxIdCompletedSagaEvent(long userId, long toPeerId, int maxId, int pts, int ptsCount)
    : AggregateEvent<ReadHistorySaga, ReadHistorySagaId>, IHasUpdateRoutingKey
{
    public long UserId { get; } = userId;
    public long ToPeerId { get; } = toPeerId;
    public int MaxId { get; } = maxId;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    long IHasUpdateRoutingKey.RoutingKey => UserId;
}


public class ReadHistorySaga : MyInMemoryAggregateSaga<ReadHistorySaga, ReadHistorySagaId,
        ReadHistorySagaLocator>,
        IDurableSaga,
        ISagaIsStartedBy<DialogAggregate, DialogId, ReadInboxMaxIdUpdatedEvent>,
        ISagaHandles<DialogAggregate, DialogId, ReadOutboxMaxIdUpdatedEvent>
{
    private readonly IIdGenerator _idGenerator;
    private readonly ReadHistoryState _state = new();

    public ReadHistorySaga(ReadHistorySagaId id, IEventStore eventStore, IIdGenerator idGenerator) : base(id, eventStore)
    {
        _idGenerator = idGenerator;
        Register(_state);
    }

    public async Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, ReadInboxMaxIdUpdatedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var ownerUserId = aggregateEvent.OwnerId;
        var toPeerId = aggregateEvent.PeerId;
        Emit(new ReadHistoryStartedSagaEvent(aggregateEvent.RequestInfo, ownerUserId));
        if (aggregateEvent.AlreadyRead)
        {
            Emit(new UpdateInboxMaxIdCompletedSagaEvent(_state.RequestInfo, aggregateEvent.ReadInboxMaxId, 0, ownerUserId, toPeerId, alreadyRead: true));
            await CompleteAsync(cancellationToken);
            return;
        }

        var pts = await IncrementPtsAsync(ownerUserId);
        Emit(new UpdateInboxMaxIdCompletedSagaEvent(_state.RequestInfo, aggregateEvent.ReadInboxMaxId, pts, ownerUserId, toPeerId));

        // The sender's outbox is not moved for bots, for the owner's own messages, or when no incoming message was read
        if (aggregateEvent.SenderMessageId <= 0 || aggregateEvent.SenderUserId == ownerUserId || aggregateEvent.SenderUserId.IsBotPeer())
        {
            await CompleteAsync(cancellationToken);
            return;
        }

        CreateReadingHistory(aggregateEvent.SenderUserId, aggregateEvent.SenderMessageId);
        UpdateReadOutboxMaxId(aggregateEvent.SenderUserId, aggregateEvent.SenderMessageId);
    }

    public async Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, ReadOutboxMaxIdUpdatedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        if (domainEvent.AggregateEvent.AlreadyRead)
        {
            await CompleteAsync(cancellationToken);
            return;
        }

        var pts = await IncrementPtsAsync(domainEvent.AggregateEvent.OwnerUserId);
        Emit(new UpdateOutboxMaxIdCompletedSagaEvent(domainEvent.AggregateEvent.OwnerUserId,
            _state.OwnerUserId, domainEvent.AggregateEvent.ReadOutboxMaxId, pts, 1));

        await CompleteAsync(cancellationToken);
    }

    private void UpdateReadOutboxMaxId(long senderUserId, int senderMessageId)
    {
        var command = new UpdateReadOutboxMaxIdCommand(
            DialogId.Create(senderUserId, PeerType.User, _state.OwnerUserId), _state.RequestInfo,
            senderMessageId);
        Publish(command);
    }

    private async Task<int> IncrementPtsAsync(long userId)
    {
        var pts = await _idGenerator.NextIdAsync(IdType.Pts, userId);
        Emit(new ReadHistoryPtsIncrementedSagaEvent(_state.RequestInfo, userId, pts));

        return pts;
    }

    private void CreateReadingHistory(long senderUserId, int senderMessageId)
    {
        var command = new CreateReadingHistoryCommand(
            ReadingHistoryId.Create(_state.OwnerUserId, senderUserId, senderMessageId), _state.OwnerUserId,
            senderUserId, senderMessageId, DateTime.UtcNow.ToTimestamp());
        Publish(command);
    }
}