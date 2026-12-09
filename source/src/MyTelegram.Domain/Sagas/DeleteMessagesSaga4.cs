namespace MyTelegram.Domain.Sagas;

public class DeleteMessageSaga4StartedEvent(RequestInfo requestInfo,
    //List<int> messageIds,
    IReadOnlyCollection<MessageItemToBeDeleted> messageItems,
    bool revoke,
    bool deleteGroupMessagesForEveryone,
    bool isDeleteHistory,
    int? newTopMessageId,
    int? newTopMessageIdForOtherParticipant,
    bool isDeletePhoneCallHistory,
    long? ownerUserId = null,
    IReadOnlyCollection<DialogTopMessageItem>? dialogTopMessageItems = null,
    bool isLastPage = false
    ) : AggregateEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id>
{
    public bool DeleteGroupMessagesForEveryone { get; } = deleteGroupMessagesForEveryone;
    public bool IsDeleteHistory { get; } = isDeleteHistory;
    public int? NewTopMessageId { get; } = newTopMessageId;
    public int? NewTopMessageIdForOtherParticipant { get; } = newTopMessageIdForOtherParticipant;

    public bool IsDeletePhoneCallHistory { get; } = isDeletePhoneCallHistory;
    public long? OwnerUserId { get; } = ownerUserId;
    public IReadOnlyCollection<DialogTopMessageItem>? DialogTopMessageItems { get; } = dialogTopMessageItems;
    public bool IsLastPage { get; } = isLastPage;
    //public List<int> MessageIds { get; } = messageIds;
    public RequestInfo RequestInfo { get; } = requestInfo;
    public IReadOnlyCollection<MessageItemToBeDeleted> MessageItems { get; } = messageItems;
    public bool Revoke { get; } = revoke;
}

public class MessageDeletedSagaEvent(MessageItemToBeDeleted messageItem, int pts)
    : AggregateEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id>
{
    public MessageItemToBeDeleted MessageItem { get; } = messageItem;
    public int Pts { get; } = pts;
}

public class
    DeleteMessagesSaga4 : MyInMemoryAggregateSaga<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteMessagesSaga4Locator>,
    IDurableSaga,
    ISagaIsStartedBy<TempAggregate, TempId, DeleteMessagesStartedEvent>,
    ISagaIsStartedBy<TempAggregate, TempId, DeleteHistoryStartedEvent>,

    ISagaHandles<MessageAggregate, MessageId, MessageDeleted4Event>,
    IApply<DeleteSelfMessagesCompletedSagaEvent>,
    IApply<DeleteOtherParticipantMessagesCompletedSagaEvent>,
    IApply<DeleteSelfHistoryCompletedSagaEvent>,
    IApply<DeleteOtherParticipantHistoryCompletedSagaEvent>

{
    private readonly IIdGenerator _idGenerator;
    private readonly DeleteMessagesSaga4State _state = new();

    public DeleteMessagesSaga4(DeleteMessagesSaga4Id id, IEventStore eventStore, IIdGenerator idGenerator) : base(id, eventStore)
    {
        _idGenerator = idGenerator;
        Register(_state);
    }

    public DeleteMessagesSaga4State SagaState => _state;
    public void Apply(DeleteSelfMessagesCompletedSagaEvent aggregateEvent)
    {
        HandleDeleteAllMessagesCompleted();
    }

    public void Apply(DeleteOtherParticipantMessagesCompletedSagaEvent aggregateEvent)
    {
        HandleDeleteAllMessagesCompleted();
    }

    public Task HandleAsync(IDomainEvent<TempAggregate, TempId, DeleteMessagesStartedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        StartDeleteMessagesOrDeleteHistory(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.MessageItems, domainEvent.AggregateEvent.Revoke,
            domainEvent.AggregateEvent.DeleteGroupMessagesForEveryone, false,
            domainEvent.AggregateEvent.NewTopMessageId,
            domainEvent.AggregateEvent.NewTopMessageIdForOtherParticipant,
            false,
            domainEvent.AggregateEvent.OwnerUserId,
            domainEvent.AggregateEvent.DialogTopMessageItems
            );

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<TempAggregate, TempId, DeleteHistoryStartedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        StartDeleteMessagesOrDeleteHistory(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.MessageItems,
            domainEvent.AggregateEvent.Revoke,
            domainEvent.AggregateEvent.DeleteGroupMessagesForEveryone,
            true,
            null,
            null,
            domainEvent.AggregateEvent.IsDeletePhoneCallHistory,
            dialogTopMessageItems: domainEvent.AggregateEvent.DialogTopMessageItems,
            isLastPage: domainEvent.AggregateEvent.IsLastPage
            );

        return Task.CompletedTask;
    }

    public async Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessageDeleted4Event> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        // Events are delivered at least once, a repeated one must not be counted again
        if (_state.IsMessageDeleted(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.MessageId))
        {
            return;
        }

        // The pts are allocated as one range per box when all messages are deleted
        Emit(new MessageDeletedSagaEvent(new MessageItemToBeDeleted(domainEvent.AggregateEvent.OwnerPeerId,
            domainEvent.AggregateEvent.MessageId,
            domainEvent.AggregateEvent.ToPeer.PeerType,
            domainEvent.AggregateEvent.ToPeer.PeerId,
            domainEvent.AggregateEvent.IsOut), 0));
        await HandleDeleteMessagesCompletedAsync(cancellationToken);
    }

    private void HandleDeleteAllMessagesCompleted()
    {
        if (_state.DeletedCount == _state.TotalCount)
        {
            CompleteAsync();
        }
    }

    private async Task HandleDeleteMessagesCompletedAsync(CancellationToken cancellationToken)
    {
        if (_state.DeletedCount == _state.TotalCount)
        {
            foreach (var userId in _state.DeletedMessageIds.Keys.ToList())
            {
                var deletedCount = _state.DeletedMessageIds[userId].MessageIds.Count;
                var pts = await _idGenerator.NextIdAsync(IdType.Pts, userId, deletedCount, cancellationToken);
                Emit(new DeleteMessagePtsIncrementedSagaEvent(userId, pts));
            }

            UpdateDialogs();

            foreach (var kv in _state.DeletedMessageIds)
            {
                var userId = kv.Key;
                var item = kv.Value;
                var pts = item.Pts;
                if (userId == _state.EffectiveUserId)
                {
                    if (_state.IsDeleteHistory)
                    {
                        Emit(new DeleteSelfHistoryCompletedSagaEvent(_state.RequestInfo,
                            pts,
                            item.MessageIds.Count,
                            // Clients call the method again while the offset is greater than 0
                            _state.IsLastPage ? 0 : item.MessageIds.Min(),
                            item.MessageIds,
                            _state.IsDeletePhoneCallHistory,
                            item.Items
                            ));
                    }
                    else
                    {
                        Emit(new DeleteSelfMessagesCompletedSagaEvent(_state.RequestInfo, pts, item.MessageIds.Count, item.MessageIds, _state.OwnerUserId, _state.ToPeer, item.Items));
                    }
                }
                else
                {
                    if (_state.IsDeleteHistory)
                    {
                        Emit(new DeleteOtherParticipantHistoryCompletedSagaEvent(userId, pts, item.MessageIds.Count, item.MessageIds, item.Items));
                    }
                    else
                    {
                        var otherToPeer = _state.ToPeer?.PeerType == PeerType.User ? _state.EffectiveUserId.ToUserPeer() : _state.ToPeer;
                        Emit(new DeleteOtherParticipantMessagesCompletedSagaEvent(userId, pts, item.MessageIds.Count, item.MessageIds, otherToPeer, item.Items));
                    }
                }
            }
        }

        HandleDeleteAllMessagesCompleted();
    }

    private void UpdateDialogs()
    {
        if (_state.DialogTopMessageItems != null)
        {
            foreach (var item in _state.DialogTopMessageItems)
            {
                var dialogId = DialogId.Create(item.OwnerUserId, item.ToPeer);
                if (item.DeleteDialog)
                {
                    Publish(new DeleteDialogCommand(dialogId));
                }
                else if (item.DeletedMessageIds != null)
                {
                    Publish(new RemoveDeletedMessagesCommand(dialogId, item.TopMessageId, item.DeletedMessageIds,
                        item.DeletedIncomingMessageIds ?? []));
                }
                else
                {
                    Publish(new UpdateDialogTopMessageIdCommand(dialogId, item.TopMessageId));
                }
            }

            return;
        }

        if (_state.NewTopMessageId.HasValue && _state.ToPeer != null)
        {
            var command = new UpdateDialogTopMessageIdCommand(
                DialogId.Create(_state.EffectiveUserId, _state.ToPeer), _state.NewTopMessageId.Value);
            Publish(command);
        }

        if (_state.NewTopMessageIdForOtherParticipant.HasValue && _state.ToPeer != null)
        {
            var command = new UpdateDialogTopMessageIdCommand(
                DialogId.Create(_state.ToPeer.PeerId, PeerType.User, _state.EffectiveUserId),
                _state.NewTopMessageIdForOtherParticipant.Value);
            Publish(command);
        }
    }

    private void StartDeleteMessagesOrDeleteHistory(RequestInfo requestInfo,
        IReadOnlyCollection<MessageItemToBeDeleted> messageItems,
        bool revoke,
        bool deleteGroupMessagesForEveryone,
        bool isDeleteHistory,
        int? newTopMessageId,
        int? newTopMessageIdForOtherParticipant,
        bool isDeletePhoneCallHistory,
        long? ownerUserId = null,
        IReadOnlyCollection<DialogTopMessageItem>? dialogTopMessageItems = null,
        bool isLastPage = false
        )
    {
        var distinctMessageItems = messageItems
            .DistinctBy(p => (p.OwnerUserId, p.MessageId))
            .ToList();
        Emit(new DeleteMessageSaga4StartedEvent(requestInfo, distinctMessageItems, revoke, deleteGroupMessagesForEveryone, isDeleteHistory, newTopMessageId, newTopMessageIdForOtherParticipant, isDeletePhoneCallHistory, ownerUserId, dialogTopMessageItems, isLastPage));
        foreach (var item in distinctMessageItems)
        {
            var command = new DeleteMessageCommand(
                MessageId.Create(item.OwnerUserId, item.MessageId),
                requestInfo);
            Publish(command);
        }
    }

    public void Apply(DeleteSelfHistoryCompletedSagaEvent aggregateEvent)
    {
        HandleDeleteAllMessagesCompleted();
    }

    public void Apply(DeleteOtherParticipantHistoryCompletedSagaEvent aggregateEvent)
    {
        HandleDeleteAllMessagesCompleted();
    }
}

[JsonConverter(typeof(SystemTextJsonSingleValueObjectConverter<DeleteMessagesSaga4Id>))]
public class DeleteMessagesSaga4Id(string value) : SingleValueObject<string>(value), ISagaId;

public class DeleteMessagesSaga4Locator : DefaultSagaLocator<DeleteMessagesSaga4, DeleteMessagesSaga4Id>
{
    protected override DeleteMessagesSaga4Id CreateSagaId(string requestId)
    {
        return new DeleteMessagesSaga4Id(requestId);
    }
}
public class DeleteMessagesSaga4State : AggregateState<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteMessagesSaga4State>,
    IApply<DeleteMessageSaga4StartedEvent>,
    IApply<DeleteMessagePtsIncrementedSagaEvent>,
    IApply<MessageDeletedSagaEvent>
{
    public bool DeleteGroupMessagesForEveryone { get; private set; }
    public bool IsDeleteHistory { get; private set; }
    public RequestInfo RequestInfo { get; private set; } = default!;
    public bool Revoke { get; private set; }
    public Peer ToPeer { get; private set; } = default!;

    public int? NewTopMessageId { get; private set; }
    public int? NewTopMessageIdForOtherParticipant { get; private set; }
    public IReadOnlyCollection<DialogTopMessageItem>? DialogTopMessageItems { get; private set; }
    public bool IsLastPage { get; private set; }
    public Dictionary<long, DeletedItem> DeletedMessageIds { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int DeletedCount { get; private set; }
    public bool IsDeletePhoneCallHistory { get; private set; }
    public long? OwnerUserId { get; private set; }
    public long EffectiveUserId => OwnerUserId ?? RequestInfo.UserId;

    public void Apply(DeleteMessageSaga4StartedEvent aggregateEvent)
    {
        RequestInfo = aggregateEvent.RequestInfo;
        OwnerUserId = aggregateEvent.OwnerUserId;
        Revoke = aggregateEvent.Revoke;
        DeleteGroupMessagesForEveryone = aggregateEvent.DeleteGroupMessagesForEveryone;
        IsDeleteHistory = aggregateEvent.IsDeleteHistory;
        NewTopMessageId = aggregateEvent.NewTopMessageId;
        NewTopMessageIdForOtherParticipant = aggregateEvent.NewTopMessageIdForOtherParticipant;
        DialogTopMessageItems = aggregateEvent.DialogTopMessageItems;

        IsLastPage = aggregateEvent.IsLastPage;
        IsDeletePhoneCallHistory = aggregateEvent.IsDeletePhoneCallHistory;

        TotalCount = aggregateEvent.MessageItems.Count;

        var item = aggregateEvent.MessageItems.FirstOrDefault(p => p.OwnerUserId == EffectiveUserId);
        if (item != null)
        {
            ToPeer = new Peer(item.ToPeerType, item.ToPeerId);
        }
    }

    public void Apply(DeleteMessagePtsIncrementedSagaEvent aggregateEvent)
    {
        if (DeletedMessageIds.TryGetValue(aggregateEvent.UserId, out var item))
        {
            item.Pts = aggregateEvent.Pts;
        }
    }

    public void Apply(MessageDeletedSagaEvent aggregateEvent)
    {
        if (!DeletedMessageIds.TryGetValue(aggregateEvent.MessageItem.OwnerUserId, out var item))
        {
            item = new(aggregateEvent.MessageItem.OwnerUserId, new(), aggregateEvent.Pts);
            DeletedMessageIds.TryAdd(aggregateEvent.MessageItem.OwnerUserId, item);
        }
        item.MessageIds.Add(aggregateEvent.MessageItem.MessageId);
        item.Items.Add(aggregateEvent.MessageItem);
        if (aggregateEvent.Pts > item.Pts)
        {
            item.Pts = aggregateEvent.Pts;
        }

        DeletedCount++;
    }

    public bool IsMessageDeleted(long ownerUserId, int messageId)
    {
        return DeletedMessageIds.TryGetValue(ownerUserId, out var item) && item.MessageIds.Contains(messageId);
    }

    public class DeletedItem(long userId, List<int> messageIds, int pts)
    {
        public long UserId { get; init; } = userId;
        public List<int> MessageIds { get; init; } = messageIds;
        public List<MessageItemToBeDeleted> Items { get; init; } = new();
        public int Pts { get; set; } = pts;
    }
}



public class DeleteOtherParticipantHistoryCompletedSagaEvent(long userId, int pts, int ptsCount, List<int> messageIds,
    IReadOnlyCollection<MessageItemToBeDeleted>? messageItems = null)
    : AggregateEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id>, IHasUpdateRoutingKey
{
    public List<int> MessageIds { get; } = messageIds;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public long UserId { get; } = userId;
    public IReadOnlyCollection<MessageItemToBeDeleted>? MessageItems { get; } = messageItems;
    long IHasUpdateRoutingKey.RoutingKey => UserId;
}

public class DeleteOtherParticipantMessagesCompletedSagaEvent(long userId, int pts, int ptsCount, List<int> messageIds, Peer? toPeer = null,
    IReadOnlyCollection<MessageItemToBeDeleted>? messageItems = null)
    : AggregateEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id>, IHasUpdateRoutingKey
{
    public List<int> MessageIds { get; } = messageIds;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public long UserId { get; } = userId;
    public Peer? ToPeer { get; } = toPeer;
    public IReadOnlyCollection<MessageItemToBeDeleted>? MessageItems { get; } = messageItems;
    long IHasUpdateRoutingKey.RoutingKey => UserId;
}

public class DeleteSelfHistoryCompletedSagaEvent(RequestInfo requestInfo, int pts, int ptsCount, int offset, List<int> messageIds, bool isDeletePhoneCallHistory,
    IReadOnlyCollection<MessageItemToBeDeleted>? messageItems = null)
    : RequestAggregateEvent2<DeleteMessagesSaga4, DeleteMessagesSaga4Id>(requestInfo)
{
    public int Offset { get; } = offset;
    public List<int> MessageIds { get; } = messageIds;
    public bool IsDeletePhoneCallHistory { get; } = isDeletePhoneCallHistory;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public IReadOnlyCollection<MessageItemToBeDeleted>? MessageItems { get; } = messageItems;
}

public class DeleteSelfMessagesCompletedSagaEvent(RequestInfo requestInfo, int pts, int ptsCount, List<int> messageIds, long? ownerUserId = null, Peer? toPeer = null,
    IReadOnlyCollection<MessageItemToBeDeleted>? messageItems = null)
    : RequestAggregateEvent2<DeleteMessagesSaga4, DeleteMessagesSaga4Id>(requestInfo)
{
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public List<int> MessageIds { get; } = messageIds;
    public long? OwnerUserId { get; } = ownerUserId;
    public Peer? ToPeer { get; } = toPeer;
    public IReadOnlyCollection<MessageItemToBeDeleted>? MessageItems { get; } = messageItems;
}

public class DeleteMessagePtsIncrementedSagaEvent(
    long userId,
    int pts) : AggregateEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id>
{
    public int Pts { get; } = pts;
    public long UserId { get; } = userId;
}