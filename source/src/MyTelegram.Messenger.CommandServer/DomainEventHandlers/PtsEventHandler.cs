using MyTelegram.Messenger.Services.Caching;

namespace MyTelegram.Messenger.CommandServer.DomainEventHandlers;

public partial class PtsEventHandler(IPtsHelper ptsHelper) :
    //ISubscribeSynchronousTo<UpdatePinnedMessageSaga, UpdatePinnedMessageSagaId, UpdatePinnedBoxPtsCompletedSagaEvent>,
    ISubscribeAsynchronousTo<ClearHistorySaga, ClearHistorySagaId, ClearSingleUserHistoryCompletedSagaEvent>,
    ISubscribeAsynchronousTo<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteMessagePtsIncrementedSagaEvent>,
    ISubscribeAsynchronousTo<ReadHistorySaga, ReadHistorySagaId, ReadHistoryPtsIncrementSagaEvent>,
    ISubscribeAsynchronousTo<ReadHistorySaga, ReadHistorySagaId, ReadHistoryPtsIncrementedSagaEvent>,
    ISubscribeAsynchronousTo<EditMessageSaga, EditMessageSagaId, OutboxMessageEditCompletedSagaEvent>,
    ISubscribeAsynchronousTo<EditMessageSaga, EditMessageSagaId, InboxMessageEditCompletedSagaEvent>,
    ISubscribeAsynchronousTo<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId,
        DeleteChannelMessagePtsIncrementedSagaEvent>,
    ISubscribeAsynchronousTo<PinForwardedChannelMessageSaga, PinForwardedChannelMessageSagaId,
        PinChannelMessagePtsIncrementedSagaEvent>,
    ISubscribeAsynchronousTo<MessageAggregate, MessageId, MessageReplyUpdatedEvent>,
    ISubscribeAsynchronousTo<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId, DeleteReplyMessagePtsIncrementedSagaEvent>,
    ISubscribeAsynchronousTo<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, MessageUnpinnedSagaEvent>,
    ISubscribeAsynchronousTo<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllMessagesCompletedSagaEvent>,
    ISubscribeAsynchronousTo<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllParticipantMessagesCompletedSagaEvent>,
    ISubscribeAsynchronousTo<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, MessagePinnedUpdatedSagaEvent>,
    ISubscribeAsynchronousTo<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, UpdateMessagePinnedCompletedSagaEvent>,
    ISubscribeAsynchronousTo<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, UpdateParticipantMessagePinnedCompletedSagaEvent>,
    ISubscribeAsynchronousTo<EditPeerFoldersSaga, EditPeerFoldersSagaId, EditPeerFoldersCompletedSagaEvent>,
    ISubscribeAsynchronousTo<SendMessageSaga, SendMessageSagaId, SendOutboxMessageCompletedSagaEvent>,
    ISubscribeAsynchronousTo<SendMessageSaga, SendMessageSagaId, ReceiveInboxMessageCompletedSagaEvent>
{
    public Task HandleAsync(
        IDomainEvent<ClearHistorySaga, ClearHistorySagaId, ClearSingleUserHistoryCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.DeletedBoxItem.OwnerPeerId,
            domainEvent.AggregateEvent.DeletedBoxItem.Pts,
            domainEvent.AggregateEvent.DeletedBoxItem.PtsCount
        );
    }

    public Task HandleAsync(
        IDomainEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteMessagePtsIncrementedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.UserId, domainEvent.AggregateEvent.Pts);
    }

    public Task HandleAsync(
        IDomainEvent<EditMessageSaga, EditMessageSagaId, InboxMessageEditCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.NewMessageItem.OwnerPeer.PeerId,
            domainEvent.AggregateEvent.NewMessageItem.Pts
        );
    }

    public Task HandleAsync(
        IDomainEvent<EditMessageSaga, EditMessageSagaId, OutboxMessageEditCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.NewMessageItem.OwnerPeer.PeerId,
            domainEvent.AggregateEvent.NewMessageItem.Pts);
    }

    public Task HandleAsync(IDomainEvent<ReadHistorySaga, ReadHistorySagaId, ReadHistoryPtsIncrementSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.PeerId, domainEvent.AggregateEvent.Pts);
    }
    public Task HandleAsync(IDomainEvent<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId, DeleteChannelMessagePtsIncrementedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.Pts);
    }

    public Task HandleAsync(IDomainEvent<PinForwardedChannelMessageSaga, PinForwardedChannelMessageSagaId, PinChannelMessagePtsIncrementedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.Pts);
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessageReplyUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.OwnerChannelId, domainEvent.AggregateEvent.Pts);
    }

    public Task HandleAsync(IDomainEvent<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId, DeleteReplyMessagePtsIncrementedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.Pts);
    }

    public Task HandleAsync(IDomainEvent<ReadHistorySaga, ReadHistorySagaId, ReadHistoryPtsIncrementedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.UserId, domainEvent.AggregateEvent.Pts);
    }

    public Task HandleAsync(IDomainEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, MessageUnpinnedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return domainEvent.AggregateEvent.Pts > 0
            ? UpdatePtsAsync(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.Pts)
            : Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllMessagesCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        var ownerPeerId = domainEvent.AggregateEvent.ToPeer.PeerType == PeerType.Channel
            ? domainEvent.AggregateEvent.ToPeer.PeerId
            : domainEvent.AggregateEvent.RequestInfo.UserId;
        return UpdatePtsAsync(ownerPeerId, domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount);
    }

    public Task HandleAsync(IDomainEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllParticipantMessagesCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount);
    }

    public Task HandleAsync(IDomainEvent<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, MessagePinnedUpdatedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return domainEvent.AggregateEvent.Pts > 0
            ? UpdatePtsAsync(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.Pts)
            : Task.CompletedTask;
    }

    public Task HandleAsync(IDomainEvent<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, UpdateMessagePinnedCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        var ownerPeerId = domainEvent.AggregateEvent.ToPeer.PeerType == PeerType.Channel
            ? domainEvent.AggregateEvent.ToPeer.PeerId
            : (domainEvent.AggregateEvent.OwnerUserId ?? domainEvent.AggregateEvent.RequestInfo.UserId);
        return UpdatePtsAsync(ownerPeerId, domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount);
    }

    public Task HandleAsync(IDomainEvent<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, UpdateParticipantMessagePinnedCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return UpdatePtsAsync(domainEvent.AggregateEvent.OwnerPeerId, domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount);
    }

    public Task HandleAsync(IDomainEvent<EditPeerFoldersSaga, EditPeerFoldersSagaId, EditPeerFoldersCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        return domainEvent.AggregateEvent.Pts > 0
            ? UpdatePtsAsync(domainEvent.AggregateEvent.RequestInfo.UserId, domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount)
            : Task.CompletedTask;
    }

    public async Task HandleAsync(IDomainEvent<SendMessageSaga, SendMessageSagaId, SendOutboxMessageCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        // Quick reply messages use no pts
        foreach (var item in domainEvent.AggregateEvent.MessageItems)
        {
            //await ptsHelper.IncrementPtsAsync(item.OwnerPeer.PeerId, item.Pts);
            await UpdatePtsAsync(item.OwnerPeer.PeerId, item.Pts, messageId: item.MessageId);
        }
    }

    public async Task HandleAsync(IDomainEvent<SendMessageSaga, SendMessageSagaId, ReceiveInboxMessageCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        foreach (var item in domainEvent.AggregateEvent.MessageItems)
        {
            //await ptsHelper.IncrementPtsAsync(item.OwnerPeer.PeerId, item.Pts);
            await UpdatePtsAsync(item.OwnerPeer.PeerId, item.Pts, messageId: item.MessageId);
        }
    }


    private Task UpdatePtsAsync(long ownerPeerId, int newPts, int ptsCount = 1,
        int changedUnreadCount = 0, int? messageId = null)
    {
        return ptsHelper.IncrementPtsAsync(ownerPeerId, newPts, ptsCount, changedUnreadCount);
    }
}