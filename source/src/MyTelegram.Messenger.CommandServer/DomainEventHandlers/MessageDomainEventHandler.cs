using EventFlow.Aggregates.ExecutionResults;
using MyTelegram.Messenger.Converters.ConverterServices;
using MyTelegram.Schema.Extensions;

namespace MyTelegram.Messenger.CommandServer.DomainEventHandlers;

public class MessageDomainEventHandler(ICommandBus commandBus,
    IMessageConverterService messageConverterService,
    IQueuedCommandExecutor<MessageTokenAggregate, MessageTokenId, IExecutionResult> queuedCommandExecutor,
    ITokenizer tokenizer) :
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, OutboxMessageCreatedEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, InboxMessageCreatedEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, OutboxMessageEditedEventV2>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, InboxMessageEditedEventV2>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, MessageDeleted4Event>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, ChannelMessageDeletedEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, InboxMessagePinnedUpdatedEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, OutboxMessagePinnedUpdatedEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, ChannelMessagePinnedEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, MessagePinnedUpdatedEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, MessageUnpinnedEvent>
{
    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, OutboxMessageCreatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        UpdateMessageTokens(domainEvent.AggregateEvent.OutboxMessageItem);

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, InboxMessageCreatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        UpdateMessageTokens(domainEvent.AggregateEvent.InboxMessageItem);

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, OutboxMessageEditedEventV2> domainEvent, CancellationToken cancellationToken)
    {
        UpdateMessageTokens(domainEvent.AggregateEvent.NewMessageItem, isEdit: true);

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, InboxMessageEditedEventV2> domainEvent, CancellationToken cancellationToken)
    {
        // The recipient deleted its copy or a newer edit was applied, the tokens must not be created again
        if (domainEvent.AggregateEvent.IsSkipped)
        {
            return Task.CompletedTask;
        }

        UpdateMessageTokens(domainEvent.AggregateEvent.NewMessageItem, isEdit: true);

        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessageDeleted4Event> domainEvent, CancellationToken cancellationToken)
    {
        var command = new DeleteMessageTokenCommand(MessageTokenId.Create(domainEvent.AggregateEvent.OwnerPeerId,
            domainEvent.AggregateEvent.MessageId));
        return commandBus.PublishAsync(command, cancellationToken);
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, ChannelMessageDeletedEvent> domainEvent, CancellationToken cancellationToken)
    {
        // The tokens were deleted with the message the first time
        if (domainEvent.AggregateEvent.IsAlreadyDeleted)
        {
            return Task.CompletedTask;
        }

        var command = new DeleteMessageTokenCommand(MessageTokenId.Create(domainEvent.AggregateEvent.ChannelId,
            domainEvent.AggregateEvent.MessageId));
        return commandBus.PublishAsync(command, cancellationToken);
    }
    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, InboxMessagePinnedUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        queuedCommandExecutor.Enqueue(new UpdateMessageTokenPinnedCommand(
            MessageTokenId.Create(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.MessageId),
            domainEvent.AggregateEvent.Pinned));
        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, OutboxMessagePinnedUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        queuedCommandExecutor.Enqueue(new UpdateMessageTokenPinnedCommand(
            MessageTokenId.Create(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.MessageId),
            domainEvent.AggregateEvent.Pinned));
        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, ChannelMessagePinnedEvent> domainEvent, CancellationToken cancellationToken)
    {
        queuedCommandExecutor.Enqueue(new UpdateMessageTokenPinnedCommand(
            MessageTokenId.Create(domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.MessageId),
            true));
        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessagePinnedUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        queuedCommandExecutor.Enqueue(new UpdateMessageTokenPinnedCommand(
            MessageTokenId.Create(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.MessageId),
            domainEvent.AggregateEvent.Pinned));
        return Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessageUnpinnedEvent> domainEvent, CancellationToken cancellationToken)
    {
        queuedCommandExecutor.Enqueue(new UpdateMessageTokenPinnedCommand(
            MessageTokenId.Create(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.MessageId),
            false));
        return Task.CompletedTask;
    }
    private void UpdateMessageTokens(MessageItem item, bool isEdit = false)
    {
        var message = item.Message;
        if (string.IsNullOrEmpty(message) && item.EncryptedData != null)
        {
            message = messageConverterService.DecryptMessage(item.OwnerPeer.PeerId, item.MessageId, item.EncryptedData);
        }

        var tokens = tokenizer.BuildSearchTokens(message);
        if (tokens is { Count: > 0 })
        {
            var command = new CreateMessageTokenCommand(MessageTokenId.Create(item.OwnerPeer.PeerId, item.MessageId),
                item.OwnerPeer.PeerId,
                item.MessageId,
                item.ToPeer.PeerType,
                item.ToPeer.PeerId,
                item.SenderUserId,
                item.SavedPeerId,
                item.TopMsgId,
                item.InputReplyTo.ToReplyToMsgId(),
                item.MessageType,
                item.Pinned,
                item.Post,
                item.Date,
                item.PublicPosts,
                item.Hashtags,
                tokens,
                item.HasUrl,
                //item.MentionedUserIds,
                item.MessageActionType
                );

            queuedCommandExecutor.Enqueue(command);
        }
        else if (isEdit)
        {
            queuedCommandExecutor.Enqueue(new DeleteMessageTokenCommand(
                MessageTokenId.Create(item.OwnerPeer.PeerId, item.MessageId)));
        }
    }
}