namespace MyTelegram.Domain.Aggregates.Dialog;

//// For compatibility with existing historical data.
//public partial class DialogLastMessageDateUpdatedEvent(
//    int lastMessageDate
//) : AggregateEvent<DialogAggregate, DialogId>
//{
//    public int LastMessageDate { get; } = lastMessageDate;

//}

[EnableAutoGeneration]
public class DialogAggregate : MyInMemorySnapshotAggregateRoot<DialogAggregate, DialogId, DialogSnapshot>
{
    private readonly DialogState _state = new();

    public DialogAggregate(DialogId id) : base(id, SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);
    }

    public void UpdateDialogPinnedMsgId(int pinnedMsgId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new DialogPinnedMsgIdUpdatedEvent(pinnedMsgId));
    }

    public void UpdateDialogPeerNotifySettings(/*long ownerUserId, long toPeerId,*/ IPeerNotifySettings? peerNotifySettings)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new DialogPeerNotifySettingsUpdatedEvent(_state.OwnerId, _state.ToPeer, peerNotifySettings));
    }

    public void UpdateLastMessageDate(int lastMessageDate)
    {
        //Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new DialogLastMessageDateUpdatedEvent(lastMessageDate));
    }
    [DoNotInheritRequestCommand]
    public void UpdateDialogFolder(RequestInfo requestInfo, int? folderId)
    {
        //Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerUserId = _state.OwnerId;
        Emit(new DialogFolderUpdatedEvent(requestInfo, ownerUserId, _state.ToPeer, folderId));
    }

    [DoNotInheritRequestCommand]
    public void UpdateDialog(RequestInfo requestInfo, long ownerUserId, Peer toPeer, int topMessageId, int pts, int? defaultHistoryTtl, bool isMonoForum,
        int messageDate
        )
    {
        // Only the dialog of the sender of a private chat message is updated with a user peer
        var isFirstOutgoingMessage = !_state.HasOutgoingMessage && toPeer.PeerType == PeerType.User && toPeer.PeerId != ownerUserId;
        Emit(new DialogUpdatedEvent(requestInfo, ownerUserId, toPeer, topMessageId, pts, IsNew, defaultHistoryTtl, isMonoForum, messageDate));

        // The first reply in a private chat removes the "report spam" action bar
        if (isFirstOutgoingMessage)
        {
            Emit(new DialogFirstOutgoingMessageSentEvent(ownerUserId, toPeer));
        }
    }

    public void ClearChannelHistory(RequestInfo requestInfo, int availableMinId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var channelId = _state.ToPeer.PeerId;
        // The available min id only moves forward, a smaller one would show the history hidden from new members again
        var historyMinId = Math.Max(_state.ChannelHistoryMinId, availableMinId);
        Emit(new ChannelHistoryClearedEvent(requestInfo, channelId, historyMinId));
    }

    public void ClearDraft()
    {
        if (!IsNew && _state.Draft != null)
        {
            Emit(new DraftClearedEvent());
        }
    }

    public void ClearHistory(RequestInfo requestInfo,
        bool revoke,
        string messageActionData,
        long randomId,
        List<int> messageIdListToBeDelete,
        int historyMinId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new HistoryClearedEvent(requestInfo,
            _state.OwnerId,
            _state.TopMessageId,
            revoke,
            _state.ToPeer,
            messageActionData,
            randomId,
            messageIdListToBeDelete,
            historyMinId
        ));
    }

    public void ClearParticipantHistory(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var historyMinId = _state.TopMessageId;
        Emit(new ParticipantHistoryClearedEvent(requestInfo, _state.OwnerId, historyMinId));
    }

    public void CreateDialog(
        RequestInfo requestInfo,
        long ownerId,
        Peer toPeer,
        int channelHistoryMinId,
        int topMessageId
        )
    {
        //Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        var creationTime = DateTime.UtcNow;
        Emit(new DialogCreatedEvent(ownerId,
            toPeer,
            channelHistoryMinId,
            topMessageId,
            creationTime
        ));
    }

    public void CreateMention(int messageId)
    {
        var unreadMentionsCount = _state.UnreadMentionsCount + 1;
        var ownerUserId = _state.OwnerId;
        Emit(new MentionCreatedEvent(ownerUserId, _state.ToPeer, messageId, unreadMentionsCount));
    }

    public void MarkDialogAsUnread(bool unread)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var unreadMark = unread;
        Emit(new DialogUnreadMarkChangedEvent(unreadMark));
    }

    public void OutboxMessageHasRead(RequestInfo requestInfo,
        int maxMessageId,
        long ownerPeerId,
        Peer toPeer
    )
    {
        //Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var hasRead = maxMessageId > _state.ReadOutboxMaxId;
        if (_state.ReadOutboxMaxId > maxMessageId)
        {
            maxMessageId = _state.ReadOutboxMaxId;
        }
        Emit(new OutboxMessageHasReadEvent(requestInfo,
            maxMessageId,
            ownerPeerId,
            toPeer,
            hasRead
            ));
    }

    public void ReadChannelInboxMessage(RequestInfo requestInfo,
        long readerUserId,
        long channelId,
        int maxId,
        long senderUserId,
        int? topMsgId)
    {
        // Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);

        // When user reading channel messages and does not join the channel,
        // the dialog has not been created,no verification required
        Emit(new ReadChannelInboxMessageEvent(requestInfo,
            readerUserId,
            channelId,
            maxId,
            senderUserId,
            topMsgId));
    }

    [DoNotInheritRequestCommand]
    public void ReadInboxMessage2(RequestInfo requestInfo,
        long readerUserId,
        long ownerPeerId,
        int maxMessageId,
        int unreadCount,
        Peer toPeer,
        int date
    )
    {
        var readCount = _state.UnreadCount - unreadCount;
        if (readCount < 0)
        {
            readCount = 0;
        }

        Emit(new ReadInboxMessage2Event(requestInfo,
            readerUserId,
            ownerPeerId,
            maxMessageId,
            readCount,
            unreadCount,
            toPeer, date));
    }

    public void ReadMention(int messageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var unreadMentionsCount = _state.UnreadMentionsCount - 1;
        if (unreadMentionsCount < 0)
        {
            unreadMentionsCount = 0;
        }
        var ownerUserId = _state.OwnerId;
        Emit(new MentionReadEvent(ownerUserId, _state.ToPeer, messageId, unreadMentionsCount));
    }

    [DoNotInheritRequestCommand]
    public void ReceiveInboxMessage(
        RequestInfo requestInfo,
        int messageId,
        long ownerPeerId,
        Peer toPeer,
        int messageDate
        )
    {
        Emit(new InboxMessageReceivedEvent(
            requestInfo,
            messageId,
            ownerPeerId,
            toPeer,
            messageDate
        ));
    }

    public void SaveDraft(RequestInfo requestInfo,
        Draft draft,
        int? topicId
    )
    {
        //Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerPeerId = _state.OwnerId;
        var peer = _state.ToPeer;
        Emit(new DraftSavedEvent(requestInfo,
            ownerPeerId,
            peer,
           draft, topicId));
    }

    [DoNotInheritRequestCommand]
    public void SetOutboxTopMessage(
        //RequestInfo requestInfo,
        int messageId,
        long ownerPeerId,
        //int pts, 
        Peer toPeer,
        bool clearDraft)
    {
        Emit(new SetOutboxTopMessageSuccessEvent(
            //requestInfo,
            messageId,
            ownerPeerId,
            toPeer,
            clearDraft));
    }

    public void SetPinnedMsgId(int pinnedMsgId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new DialogMsgIdPinnedEvent(pinnedMsgId));
    }

    public void SetPinnedOrder(int order)
    {
        //Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new PinnedOrderChangedEvent(order));
    }

    public void ToggleDialogPinned(RequestInfo requestInfo,
        bool pinned)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerPeerId = _state.OwnerId;
        var toPeer = _state.ToPeer;
        Emit(new DialogPinChangedEvent(requestInfo, ownerPeerId, pinned, toPeer));
    }

    [DoNotInheritRequestCommand]
    public void UpdateReadChannelInbox(RequestInfo requestInfo, long channelId, List<long> outboxSenderUserIds, int maxId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        // Read positions never move backwards; a stale request is still emitted so the reader gets its rpc result
        var alreadyRead = maxId <= _state.ReadInboxMaxId;
        if (alreadyRead)
        {
            maxId = _state.ReadInboxMaxId;
            outboxSenderUserIds = [];
        }

        Emit(new UpdateReadChannelInboxEvent(requestInfo, channelId, outboxSenderUserIds, maxId, alreadyRead));
    }

    [DoNotInheritRequestCommand]
    public void UpdateReadChannelOutbox(RequestInfo requestInfo, int maxId)
    {
        // The sender may have no dialog with the channel (e.g. never joined it), there is no outbox to move then
        if (IsNew || maxId <= _state.ReadOutboxMaxId)
        {
            return;
        }

        var messageSenderUserId = _state.OwnerId;
        var channelId = _state.ToPeer.PeerId;
        Emit(new UpdateReadChannelOutboxEvent(requestInfo, messageSenderUserId, channelId, maxId));
    }

    public void UpdateReadInboxMaxId(RequestInfo requestInfo, int maxId, long senderUserId, int senderMessageId, int unreadCount)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        // Read positions never move backwards; a stale request is still emitted so the reader gets its rpc result
        var alreadyRead = maxId <= _state.ReadInboxMaxId;
        var readInboxMaxId = alreadyRead ? _state.ReadInboxMaxId : maxId;
        if (alreadyRead)
        {
            unreadCount = _state.UnreadCount;
        }

        Emit(new ReadInboxMaxIdUpdatedEvent(requestInfo, _state.OwnerId, _state.ToPeer.PeerId, readInboxMaxId, senderUserId,
            senderMessageId,
            unreadCount,
            alreadyRead
            ));
    }

    public void UpdateReadOutboxMaxId(RequestInfo requestInfo, int readOutboxMaxId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        // A stale request is still emitted so the read history saga can complete
        var alreadyRead = readOutboxMaxId <= _state.ReadOutboxMaxId;
        if (alreadyRead)
        {
            readOutboxMaxId = _state.ReadOutboxMaxId;
        }

        var ownerUserId = _state.OwnerId;
        Emit(new ReadOutboxMaxIdUpdatedEvent(requestInfo, ownerUserId, _state.ToPeer.PeerId, readOutboxMaxId, alreadyRead));
    }

    public void UpdateDialogTopMessageId(int newTopMessageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new TopMessageIdUpdatedEvent(_state.OwnerId, _state.ToPeer, newTopMessageId));
    }

    /// <summary>
    /// Messages of the dialog were deleted: they are no longer the top message nor counted as unread.
    /// </summary>
    /// <param name="topMessageId">The last message left, it is only used when the current top message was deleted
    /// (a message received after it was queried stays the top message).</param>
    /// <param name="deletedMessageIds">The deleted messages of the owner.</param>
    /// <param name="deletedIncomingMessageIds">The deleted messages the owner received.</param>
    public void RemoveDeletedMessages(int topMessageId, List<int> deletedMessageIds, List<int> deletedIncomingMessageIds)
    {
        // A dialog that was never created has nothing to update
        if (IsNew)
        {
            return;
        }

        var ownerUserId = _state.OwnerId;
        var toPeer = _state.ToPeer;
        var newTopMessageId = deletedMessageIds.Contains(_state.TopMessageId) ? topMessageId : _state.TopMessageId;
        // The unread count is reduced by the deleted unread messages, it is stored by the read model
        var deletedUnreadCount = deletedIncomingMessageIds.Distinct().Count(p => p > _state.ReadInboxMaxId);
        Emit(new DialogMessagesDeletedEvent(ownerUserId, toPeer, newTopMessageId, deletedUnreadCount, deletedMessageIds));
    }

    /// <summary>
    /// Removes the dialog from the dialog list after its whole history was deleted, a new message shows it again.
    /// </summary>
    public void DeleteDialog()
    {
        // A dialog that was never created has nothing to remove
        if (IsNew)
        {
            return;
        }

        var ownerUserId = _state.OwnerId;
        var toPeer = _state.ToPeer;
        Emit(new DialogDeletedEvent(ownerUserId, toPeer));
    }
    protected override Task<DialogSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new DialogSnapshot(
            _state.OwnerId,
            _state.TopMessageId,
            _state.ReadInboxMaxId,
            _state.ReadOutboxMaxId,
            _state.UnreadCount,
            _state.ToPeer,
            _state.UnreadMark,
            _state.Pinned,
            _state.ChannelHistoryMinId,
            _state.Draft,
            _state.UnreadMentionsCount,
            _state.FolderId
        )
        {
            TtlPeriod = _state.TtlPeriod,
            HasOutgoingMessage = _state.HasOutgoingMessage
        });
    }

    protected override Task LoadSnapshotAsync(DialogSnapshot snapshot,
        ISnapshotMetadata metadata,
        CancellationToken cancellationToken)
    {
        _state.LoadSnapshot(snapshot);
        return Task.CompletedTask;
    }
}