namespace MyTelegram.Domain.Sagas;

public class EditMessageSaga : MyInMemoryAggregateSaga<EditMessageSaga, EditMessageSagaId, EditMessageSagaLocator>,
    IDurableSaga,
ISagaIsStartedBy<MessageAggregate, MessageId, OutboxMessageEditedEventV2>,
        ISagaHandles<MessageAggregate, MessageId, InboxMessageEditedEventV2>
{
    private readonly IIdGenerator _idGenerator;
    private readonly EditMessageState _state = new();

    public EditMessageSaga(EditMessageSagaId id, IEventStore eventStore, IIdGenerator idGenerator) : base(id, eventStore)
    {
        _idGenerator = idGenerator;
        Register(_state);
    }

    public async Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, InboxMessageEditedEventV2> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        Emit(new EditInboxMessageStartedSagaEvent(
            domainEvent.AggregateEvent.OldMessageItem,
            domainEvent.AggregateEvent.NewMessageItem));
        // The recipient deleted its copy or a newer edit was applied already, nothing is pushed and no pts is used
        if (!domainEvent.AggregateEvent.IsSkipped)
        {
            await HandleEditInboxCompletedAsync(domainEvent.AggregateEvent.OldMessageItem.OwnerPeer.PeerId);
        }

        await HandleEditCompletedAsync();
    }

    public async Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, OutboxMessageEditedEventV2> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        Emit(new EditOutboxMessageStartedSagaEvent(
            domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.OldMessageItem,
            domainEvent.AggregateEvent.NewMessageItem
        ));

        await HandleEditOutboxCompletedAsync(domainEvent.AggregateEvent.OldMessageItem.OwnerPeer.PeerId);

        EditInbox(domainEvent.AggregateEvent);
        await HandleEditCompletedAsync();
    }

    private void EditInbox(OutboxMessageEditedEventV2 aggregateEvent)
    {
        var newItem = aggregateEvent.NewMessageItem;

        // The same list as the one counted by the saga state, see EditMessageState.InboxCount
        if (newItem.InboxItems?.Count > 0)
        {
            foreach (var inboxItem in newItem.InboxItems)
            {
                var command = new EditInboxMessageCommand(
                    MessageId.Create(inboxItem.InboxOwnerPeerId, inboxItem.InboxMessageId),
                    _state.RequestInfo,
                    inboxItem.InboxMessageId,
                    newItem.Message,
                    newItem.EditDate ?? DateTime.UtcNow.ToTimestamp(),
                    newItem.Entities,
                    // The inbox message mirrors the outbox message, a removed media is removed from it too
                    newItem.Media ?? new TMessageMediaEmpty(),
                    newItem.ReplyMarkup,
                    newItem.InvertMedia,
                    newItem.Hashtags,
                    newItem.MessageAction,
                    newItem.InboxMessageEncryptedData,
                    editHide: newItem.EditHide,
                    messageType: newItem.MessageType,
                    mentionedUserIds: newItem.MentionedUserIds,
                    sourceEditVersion: newItem.EditVersion
                );

                Publish(command);
            }
        }
    }

    private Task HandleEditCompletedAsync()
    {
        if (_state.IsCompleted)
        {
            return CompleteAsync();
        }
        return Task.CompletedTask;
    }

    private async Task HandleEditInboxCompletedAsync(long inboxOwnerPeerId)
    {
        var pts = await _idGenerator.NextIdAsync(IdType.Pts, inboxOwnerPeerId);
        var oldMessageItem = _state.OldInboxMessageItem;
        var newMessageItem = _state.NewInboxMessageItem with { Pts = pts };

        Emit(new InboxMessageEditCompletedSagaEvent(_state.RequestInfo, oldMessageItem, newMessageItem));
    }
    private async Task HandleEditOutboxCompletedAsync(long outboxOwnerPeerId)
    {
        var pts = await _idGenerator.NextIdAsync(IdType.Pts, outboxOwnerPeerId);
        var oldMessageItem = _state.OldMessageItem;
        var newMessageItem = _state.NewMessageItem with { Pts = pts };
        Emit(new OutboxMessageEditCompletedSagaEvent(_state.RequestInfo, oldMessageItem, newMessageItem));
    }
}
