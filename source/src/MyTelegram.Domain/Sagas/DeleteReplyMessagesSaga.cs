namespace MyTelegram.Domain.Sagas;

[JsonConverter(typeof(SystemTextJsonSingleValueObjectConverter<DeleteReplyMessagesSagaId>))]
public class DeleteReplyMessagesSagaId(string value) : Identity<DeleteReplyMessagesSagaId>(value), ISagaId;

public class DeleteReplyMessagesSagaLocator : DefaultSagaLocator<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId>
{
    protected override DeleteReplyMessagesSagaId CreateSagaId(string requestId)
    {
        return new DeleteReplyMessagesSagaId(requestId);
    }
}

public class DeleteReplyMessagesSagaState : AggregateState<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId,
    DeleteReplyMessagesSagaState>,
    IApply<DeleteReplyMessagesSagaStartedSagaEvent>,
    IApply<ReplyMessageDeletedSagaEvent>,
    IApply<DeleteReplyMessagePtsIncrementedSagaEvent>,
    IApply<DeleteReplyMessagesCompletedSagaEvent>
{
    public long ChannelId { get; private set; }
    public int Pts { get; set; }
    public List<int> MessageIds { get; set; } = new();
    public List<int> ProcessedMessageIds { get; private set; } = new();
    public List<int> DeletedMessageIds { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int DeletedCount { get; private set; }
    public int NewTopMessageId { get; private set; }
    public void Apply(DeleteReplyMessagesSagaStartedSagaEvent aggregateEvent)
    {
        ChannelId = aggregateEvent.ChannelId;
        MessageIds = aggregateEvent.MessageIds;
        TotalCount = MessageIds.Count;
        NewTopMessageId = aggregateEvent.NewTopMessageId;
    }

    public void Apply(ReplyMessageDeletedSagaEvent aggregateEvent)
    {
        ProcessedMessageIds.Add(aggregateEvent.MessageId);
        if (!aggregateEvent.IsAlreadyDeleted)
        {
            DeletedMessageIds.Add(aggregateEvent.MessageId);
        }

        DeletedCount++;
    }

    public void Apply(DeleteReplyMessagePtsIncrementedSagaEvent aggregateEvent)
    {
        if (Pts < aggregateEvent.Pts)
        {
            Pts = aggregateEvent.Pts;
        }
    }

    public void Apply(DeleteReplyMessagesCompletedSagaEvent aggregateEvent)
    {

    }
}

public class DeleteReplyMessagesSaga : MyInMemoryAggregateSaga<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId,
        DeleteReplyMessagesSagaLocator>,
    ISagaIsStartedBy<TempAggregate, TempId, DeleteReplyMessagesStartedEvent>,
    ISagaHandles<MessageAggregate, MessageId, ChannelMessageDeletedEvent>
{
    private readonly IIdGenerator _idGenerator;
    private readonly DeleteReplyMessagesSagaState _state = new();

    public DeleteReplyMessagesSaga(DeleteReplyMessagesSagaId id, IEventStore eventStore, IIdGenerator idGenerator) : base(id, eventStore)
    {
        _idGenerator = idGenerator;
        Register(_state);
    }

    public Task HandleAsync(IDomainEvent<TempAggregate, TempId, DeleteReplyMessagesStartedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        Emit(new DeleteReplyMessagesSagaStartedSagaEvent(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId,
            domainEvent.AggregateEvent.MessageIds,
            domainEvent.AggregateEvent.NewTopMessageId
        ));

        foreach (var messageId in domainEvent.AggregateEvent.MessageIds)
        {
            var command = new DeleteChannelMessageCommand(MessageId.Create(domainEvent.AggregateEvent.ChannelId, messageId),
                domainEvent.AggregateEvent.RequestInfo);
            Publish(command);
        }

        return Task.CompletedTask;
    }

    public async Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, ChannelMessageDeletedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        // Events are delivered at least once, a repeated one must not be counted again
        if (_state.ProcessedMessageIds.Contains(domainEvent.AggregateEvent.MessageId))
        {
            return;
        }

        Emit(new ReplyMessageDeletedSagaEvent(domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.MessageId,
            domainEvent.AggregateEvent.IsAlreadyDeleted));

        await HandleDeleteCompletedAsync(cancellationToken);
    }


    private async Task HandleDeleteCompletedAsync(CancellationToken cancellationToken)
    {
        if (_state.TotalCount == _state.DeletedCount)
        {
            // One pts range for all deleted messages, the update has pts_count = deleted count.
            // Messages that were already deleted consume no pts, pts 0 is replied with the current pts
            if (_state.DeletedMessageIds.Count > 0)
            {
                var pts = await _idGenerator.NextIdAsync(IdType.Pts, _state.ChannelId, _state.DeletedMessageIds.Count, cancellationToken);
                Emit(new DeleteReplyMessagePtsIncrementedSagaEvent(_state.ChannelId, pts));
            }
            Emit(new DeleteReplyMessagesCompletedSagaEvent(_state.ChannelId, _state.Pts, _state.DeletedMessageIds.Count, _state.DeletedMessageIds, _state.NewTopMessageId));

            await CompleteAsync(cancellationToken);
        }
    }

}

public class DeleteReplyMessagesCompletedSagaEvent(long channelId, int pts, int ptsCount,
        List<int> messageIds, int newTopMessageId)
    : AggregateEvent<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId>
{
    public long ChannelId { get; } = channelId;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public List<int> MessageIds { get; } = messageIds;
    public int NewTopMessageId { get; } = newTopMessageId;
}

public class DeleteReplyMessagePtsIncrementedSagaEvent(long channelId, int pts) : AggregateEvent<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId>
{
    public long ChannelId { get; } = channelId;
    public int Pts { get; } = pts;
}

public class ReplyMessageDeletedSagaEvent(long channelId, int messageId, bool isAlreadyDeleted = false) : AggregateEvent<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId>
{
    public long ChannelId { get; } = channelId;
    public int MessageId { get; } = messageId;
    public bool IsAlreadyDeleted { get; } = isAlreadyDeleted;
}

public class
    DeleteReplyMessagesSagaStartedSagaEvent(RequestInfo requestInfo, long channelId, List<int> messageIds, int newTopMessageId)
    : AggregateEvent<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId>
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public long ChannelId { get; } = channelId;
    public List<int> MessageIds { get; } = messageIds;
    public int NewTopMessageId { get; } = newTopMessageId;
}


[JsonConverter(typeof(SystemTextJsonSingleValueObjectConverter<DeleteChannelMessagesSagaId>))]
public class DeleteChannelMessagesSagaId(string value) : Identity<DeleteChannelMessagesSagaId>(value), ISagaId;

public class
    DeleteChannelMessagesSagaLocator : DefaultSagaLocator<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId>
{
    protected override DeleteChannelMessagesSagaId CreateSagaId(string requestId)
    {
        return new DeleteChannelMessagesSagaId(requestId);
    }
}

public class DeleteChannelMessagesSagaState : AggregateState<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId,
    DeleteChannelMessagesSagaState>,
    IApply<DeleteChannelMessagesSagaStartedSagaEvent>,
    IApply<ChannelMessageDeletedSagaEvent>,
    IApply<DeleteChannelMessagePtsIncrementedSagaEvent>,
    IApply<DeleteChannelMessagesCompletedSagaEvent>,
    IApply<DeleteChannelHistoryCompletedSagaEvent>
{
    public RequestInfo RequestInfo { get; private set; } = null!;
    public long ChannelId { get; private set; }
    public int Pts { get; set; }
    public List<int> MessageIds { get; set; } = new();
    public List<int> ProcessedMessageIds { get; private set; } = new();
    public List<int> DeletedMessageIds { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int DeletedCount { get; private set; }
    public bool IsDeleteHistory { get; private set; }
    public bool IsLastPage { get; private set; }
    public bool IsDeleteHistoryForEveryone { get; private set; }

    public long? DiscussionGroupChannelId { get; private set; }
    public List<int>? RepliesMessageIds { get; private set; }

    public int NewTopMessageId { get; private set; }
    public int? NewTopMessageIdForDiscussionGroup { get; private set; }

    public void Apply(DeleteChannelMessagesSagaStartedSagaEvent aggregateEvent)
    {
        RequestInfo = aggregateEvent.RequestInfo;
        ChannelId = aggregateEvent.ChannelId;
        MessageIds = aggregateEvent.MessageIds;
        TotalCount = aggregateEvent.MessageIds.Count;
        IsDeleteHistory = aggregateEvent.IsDeleteHistory;
        IsLastPage = aggregateEvent.IsLastPage;
        IsDeleteHistoryForEveryone = aggregateEvent.IsDeleteHistoryForEveryone;
        DiscussionGroupChannelId = aggregateEvent.DiscussionGroupChannelId;
        RepliesMessageIds = aggregateEvent.RepliesMessageIds?.ToList() ?? null;
        NewTopMessageId = aggregateEvent.NewTopMessageId;
        NewTopMessageIdForDiscussionGroup = aggregateEvent.NewTopMessageIdForDiscussionGroup;
    }

    public void Apply(ChannelMessageDeletedSagaEvent aggregateEvent)
    {
        ProcessedMessageIds.Add(aggregateEvent.MessageId);
        if (!aggregateEvent.IsAlreadyDeleted)
        {
            DeletedMessageIds.Add(aggregateEvent.MessageId);
        }

        DeletedCount++;
    }

    public void Apply(DeleteChannelMessagePtsIncrementedSagaEvent aggregateEvent)
    {
        if (Pts < aggregateEvent.Pts)
        {
            Pts = aggregateEvent.Pts;
        }
    }

    public void Apply(DeleteChannelMessagesCompletedSagaEvent aggregateEvent)
    {
        //throw new NotImplementedException();
    }

    public void Apply(DeleteChannelHistoryCompletedSagaEvent aggregateEvent)
    {
        //throw new NotImplementedException();
    }
}

public class DeleteChannelMessagesSaga : MyInMemoryAggregateSaga<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId,
    DeleteChannelMessagesSagaLocator>,
    IDurableSaga,
    ISagaIsStartedBy<TempAggregate, TempId, DeleteChannelMessagesStartedEvent>,
    ISagaIsStartedBy<TempAggregate, TempId, DeleteParticipantHistoryStartedEvent>,
    ISagaHandles<MessageAggregate, MessageId, ChannelMessageDeletedEvent>
{
    private readonly IIdGenerator _idGenerator;
    private readonly DeleteChannelMessagesSagaState _state = new();

    public DeleteChannelMessagesSaga(DeleteChannelMessagesSagaId id, IEventStore eventStore, IIdGenerator idGenerator) : base(id, eventStore)
    {
        _idGenerator = idGenerator;
        Register(_state);
    }

    public Task HandleAsync(IDomainEvent<TempAggregate, TempId, DeleteChannelMessagesStartedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        Emit(new DeleteChannelMessagesSagaStartedSagaEvent(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId,
            domainEvent.AggregateEvent.MessageIds,
            domainEvent.AggregateEvent.NewTopMessageId,
            domainEvent.AggregateEvent.NewTopMessageIdForDiscussionGroup,
            false,
            domainEvent.AggregateEvent.DiscussionGroupChannelId,
            domainEvent.AggregateEvent.RepliesMessageIds
            ));
        foreach (var messageId in domainEvent.AggregateEvent.MessageIds)
        {
            var command = new DeleteChannelMessageCommand(MessageId.Create(domainEvent.AggregateEvent.ChannelId, messageId),
                domainEvent.AggregateEvent.RequestInfo);
            Publish(command);
        }

        return Task.CompletedTask;
    }

    public async Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, ChannelMessageDeletedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        // Events are delivered at least once, a repeated one must not be counted again
        if (_state.ProcessedMessageIds.Contains(domainEvent.AggregateEvent.MessageId))
        {
            return;
        }

        Emit(new ChannelMessageDeletedSagaEvent(domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.MessageId,
            domainEvent.AggregateEvent.IsAlreadyDeleted));
        if (!domainEvent.AggregateEvent.IsAlreadyDeleted)
        {
            RemoveReplyFromThreadRoot(domainEvent.AggregateEvent);
        }

        if (!domainEvent.AggregateEvent.IsAlreadyDeleted &&
            domainEvent.AggregateEvent.IsForwardFromChannelPost &&
            domainEvent.AggregateEvent.PostChannelId.HasValue &&
            domainEvent.AggregateEvent.PostMessageId.HasValue
            )
        {
            await HandleUpdateChannelPostMessageReplyAsync(domainEvent.AggregateEvent.PostChannelId.Value, domainEvent.AggregateEvent.PostMessageId.Value);
        }

        await HandleDeleteCompletedAsync(cancellationToken);
    }

    private void RemoveReplyFromThreadRoot(ChannelMessageDeletedEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        var rootMessageId = item.TopMsgId ?? (item.InputReplyTo as TInputReplyToMessage)?.ReplyToMsgId;
        if (rootMessageId is not > 0 || rootMessageId == item.MessageId || _state.MessageIds.Contains(rootMessageId.Value))
        {
            return;
        }

        var command = new RemoveReplyCommand(MessageId.Create(aggregateEvent.ChannelId, rootMessageId.Value),
            _state.RequestInfo with { RequestId = Guid.NewGuid() }, item.MessageId);
        Publish(command);
    }

    private async Task HandleUpdateChannelPostMessageReplyAsync(long postChannelId, int postChannelMessageId)
    {
        var pts = await _idGenerator.NextIdAsync(IdType.Pts, postChannelId);

        var command = new UpdateMessageRelyCommand(MessageId.Create(postChannelId, postChannelMessageId), pts);
        Publish(command);
    }

    private async Task HandleDeleteCompletedAsync(CancellationToken cancellationToken)
    {
        if (_state.TotalCount == _state.DeletedCount)
        {
            // One pts range for all deleted messages, the update has pts_count = deleted count.
            // Messages that were already deleted consume no pts, pts 0 is replied with the current pts
            if (_state.DeletedMessageIds.Count > 0)
            {
                var pts = await _idGenerator.NextIdAsync(IdType.Pts, _state.ChannelId, _state.DeletedMessageIds.Count, cancellationToken);
                Emit(new DeleteChannelMessagePtsIncrementedSagaEvent(_state.ChannelId, pts));
            }

            if (_state.IsDeleteHistory)
            {
                Emit(new DeleteChannelHistoryCompletedSagaEvent(_state.RequestInfo, _state.ChannelId, _state.Pts,
                    _state.DeletedMessageIds.Count, _state.DeletedMessageIds, _state.NewTopMessageId, _state.IsLastPage,
                    _state.IsDeleteHistoryForEveryone));
            }
            else
            {
                Emit(new DeleteChannelMessagesCompletedSagaEvent(_state.RequestInfo, _state.ChannelId, _state.Pts, _state.DeletedMessageIds.Count, _state.DeletedMessageIds, _state.NewTopMessageId));
                HandleDeleteReplyMessages();
            }

            await CompleteAsync(cancellationToken);
        }
    }

    private void HandleDeleteReplyMessages()
    {
        if (_state is { DiscussionGroupChannelId: not null, RepliesMessageIds.Count: > 0 })
        {
            var command = new StartDeleteReplyMessagesCommand(TempId.New,
                _state.RequestInfo with { RequestId = Guid.NewGuid() }, _state.DiscussionGroupChannelId.Value,
                _state.RepliesMessageIds,
                _state.NewTopMessageIdForDiscussionGroup ?? 0
                );
            Publish(command);
        }
    }

    public Task HandleAsync(IDomainEvent<TempAggregate, TempId, DeleteParticipantHistoryStartedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        Emit(new DeleteChannelMessagesSagaStartedSagaEvent(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId,
            domainEvent.AggregateEvent.MessageIds,
            domainEvent.AggregateEvent.NewTopMessageId,
            null,
            true, null, null,
            domainEvent.AggregateEvent.IsLastPage,
            domainEvent.AggregateEvent.IsDeleteHistoryForEveryone));
        foreach (var messageId in domainEvent.AggregateEvent.MessageIds)
        {
            var command = new DeleteChannelMessageCommand(MessageId.Create(domainEvent.AggregateEvent.ChannelId, messageId),
                domainEvent.AggregateEvent.RequestInfo);
            Publish(command);
        }

        return Task.CompletedTask;
    }
}

public class DeleteChannelMessagesCompletedSagaEvent(RequestInfo requestInfo, long channelId, int pts, int ptsCount,
        List<int> messageIds, int newTopMessageId)
    : RequestAggregateEvent2<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId>(requestInfo)
{
    public long ChannelId { get; } = channelId;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public List<int> MessageIds { get; } = messageIds;
    public int NewTopMessageId { get; } = newTopMessageId;
}

/// <param name="isLastPage">No message is left to delete, the reply offset is 0.</param>
/// <param name="isDeleteHistoryForEveryone">channels.deleteHistory with for_everyone, replied with updates instead of messages.affectedHistory.</param>
public class DeleteChannelHistoryCompletedSagaEvent(RequestInfo requestInfo, long channelId, int pts, int ptsCount,
        List<int> messageIds, int newTopMessageId, bool isLastPage = false, bool isDeleteHistoryForEveryone = false)
    : RequestAggregateEvent2<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId>(requestInfo)
{
    public long ChannelId { get; } = channelId;
    public int Pts { get; } = pts;
    public int PtsCount { get; } = ptsCount;
    public List<int> MessageIds { get; } = messageIds;
    public int NewTopMessageId { get; } = newTopMessageId;
    public bool IsLastPage { get; } = isLastPage;
    public bool IsDeleteHistoryForEveryone { get; } = isDeleteHistoryForEveryone;
}

public class DeleteChannelMessagePtsIncrementedSagaEvent(long channelId, int pts) : AggregateEvent<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId>
{
    public long ChannelId { get; } = channelId;
    public int Pts { get; } = pts;
}

public class ChannelMessageDeletedSagaEvent(long channelId, int messageId, bool isAlreadyDeleted = false) : AggregateEvent<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId>
{
    public long ChannelId { get; } = channelId;
    public int MessageId { get; } = messageId;
    public bool IsAlreadyDeleted { get; } = isAlreadyDeleted;
}

public class
    DeleteChannelMessagesSagaStartedSagaEvent(RequestInfo requestInfo, long channelId, List<int> messageIds,
        int newTopMessageId,
        int? newTopMessageIdForDiscussionGroup,
        bool isDeleteHistory, long? discussionGroupChannelId, IReadOnlyCollection<int>? repliesMessageIds,
        bool isLastPage = false, bool isDeleteHistoryForEveryone = false)
    : AggregateEvent<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId>
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public long ChannelId { get; } = channelId;
    public List<int> MessageIds { get; } = messageIds;
    public int NewTopMessageId { get; } = newTopMessageId;
    public int? NewTopMessageIdForDiscussionGroup { get; } = newTopMessageIdForDiscussionGroup;
    public bool IsDeleteHistory { get; } = isDeleteHistory;
    public long? DiscussionGroupChannelId { get; } = discussionGroupChannelId;
    public IReadOnlyCollection<int>? RepliesMessageIds { get; } = repliesMessageIds;
    public bool IsLastPage { get; } = isLastPage;
    public bool IsDeleteHistoryForEveryone { get; } = isDeleteHistoryForEveryone;
}
