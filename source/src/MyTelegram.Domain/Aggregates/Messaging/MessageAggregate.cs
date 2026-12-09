namespace MyTelegram.Domain.Aggregates.Messaging;

[EnableAutoGeneration]
public class MessageAggregate : SnapshotAggregateRoot<MessageAggregate, MessageId, MessageSnapshot>
{
    private readonly MessageState _state = new();

    public MessageAggregate(MessageId id) : base(id, SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);

    }

    /// <summary>
    /// Marks a messageActionNoForwardsRequest as expired after it was accepted or refused.
    /// Clients expire the request locally, no update is pushed.
    /// </summary>
    public void ExpireNoForwardsRequest(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.MessageItem.MessageAction is not TMessageActionNoForwardsRequest request)
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
            return;
        }

        // Repeated commands do nothing
        if (request.Expired)
        {
            return;
        }

        var newMessageItem = _state.MessageItem with
        {
            MessageAction = new TMessageActionNoForwardsRequest
            {
                Expired = true,
                PrevValue = request.PrevValue,
                NewValue = request.NewValue
            }
        };
        Emit(new NoForwardsRequestExpiredEvent(requestInfo, newMessageItem));
    }

    [DoNotInheritRequestCommand]
    public void UpdateMessagePinned(RequestInfo requestInfo, bool pinned)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerPeerId = _state.MessageItem.OwnerPeer.PeerId;
        Emit(new MessagePinnedUpdatedEvent(requestInfo, ownerPeerId, _state.MessageItem.MessageId, pinned, _state.MessageItem.ToPeer, _state.MessageItem.Post));
    }

    [DoNotInheritRequestCommand]
    public void UnpinMessage(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerPeerId = _state.MessageItem.OwnerPeer.PeerId;
        Emit(new MessageUnpinnedEvent(requestInfo, ownerPeerId, _state.MessageItem.MessageId));
    }

    public void AddInboxItemsToOutboxMessage(List<InboxItem> inboxItems)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new InboxItemsAddedToOutboxMessageEvent(inboxItems));
    }

    /// <summary>
    ///     Sender's message id and receiver's message id are independent,add receiver's message id to sender,delete messages
    ///     and pin messages need this
    /// </summary>
    /// <param name="inboxOwnerPeerId"></param>
    /// <param name="inboxMessageId"></param>
    public void AddInboxMessageIdToOutboxMessage(long inboxOwnerPeerId,
        int inboxMessageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var inboxItem = new InboxItem(inboxOwnerPeerId, inboxMessageId);
        Emit(new InboxMessageIdAddedToOutboxMessageEvent(inboxItem));
    }

    public void CreateInboxMessage(
        RequestInfo requestInfo,
        MessageItem inboxMessageItem,
        int senderMessageId)
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        if (inboxMessageItem.EncryptedData != null)
        {
            inboxMessageItem = inboxMessageItem with { Message = string.Empty };
        }

        Emit(new InboxMessageCreatedEvent(requestInfo, inboxMessageItem, senderMessageId));
    }

    public void CreateOutboxMessage(RequestInfo requestInfo,
        MessageItem outboxMessageItem,
        List<long>? mentionedUserIds = null,
        List<ReplyToMsgItem>? replyToMsgItems = null,
        //IReplyTo? replyTo,
        //IInputReplyTo? inputReplyTo, 
        bool clearDraft = true,
        int groupItemCount = 1,
        long? linkedChannelId = null,
        List<long>? chatMembers = null)
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        if (outboxMessageItem.Post)
        {
            var reply = new MessageReply(linkedChannelId, 0, 0, null, null);
            outboxMessageItem = outboxMessageItem with { Views = 1, Reply = reply };
        }

        if (!outboxMessageItem.BatchId.HasValue)
        {
            outboxMessageItem = outboxMessageItem with { BatchId = SequentialGuid.Create() };
        }

        if (outboxMessageItem.EncryptedData != null)
        {
            outboxMessageItem = outboxMessageItem with { Message = string.Empty };
        }

        Emit(new OutboxMessageCreatedEvent(requestInfo,
            outboxMessageItem,
            mentionedUserIds,
            replyToMsgItems,
            clearDraft,
            groupItemCount,
            linkedChannelId,
            chatMembers
        ));
    }

    [DoNotInheritRequestCommand]
    public void DeleteChannelMessage(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var channelId = _state.MessageItem.OwnerPeer.PeerId;
        var postChannelId = _state.MessageItem.FwdHeader?.SavedFromPeer?.PeerId;
        var postMessageId = _state.MessageItem.FwdHeader?.SavedFromMsgId;
        // A message deleted again (a repeated or concurrent request) still completes the saga waiting for it,
        // but must not consume pts, remove its reply from the thread root or be logged again
        var isAlreadyDeleted = _state.IsDeleted;

        Emit(new ChannelMessageDeletedEvent(requestInfo,
            channelId,
            _state.MessageItem.MessageId,
            _state.MessageItem.IsForwardFromChannelPost,
            _state.MessageItem,
            postChannelId,
            postMessageId,
            isAlreadyDeleted));
    }

    [DoNotInheritRequestCommand]
    public void DeleteInboxMessage(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new InboxMessageDeletedEvent(
            requestInfo,
            _state.MessageItem.OwnerPeer.PeerId,
            _state.MessageItem.MessageId,
            _state.SenderMessageId
        ));
    }

    public void DeleteMessage(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerPeerId = _state.MessageItem.OwnerPeer.PeerId;
        var senderPeerId = _state.MessageItem.SenderPeer.PeerId;
        
        Emit(new MessageDeleted4Event(
            requestInfo,
            _state.MessageItem.ToPeer,
            ownerPeerId,
            _state.MessageItem.MessageId,
            _state.MessageItem.IsOut,
            senderPeerId,
            _state.SenderMessageId));
    }

    public void DeleteOtherPartyMessage(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerPeerId = _state.MessageItem.OwnerPeer.PeerId;
        Emit(new OtherPartyMessageDeletedEvent(
            requestInfo,
            ownerPeerId,
            _state.MessageItem.MessageId));
    }

    /// <summary>
    /// Applies an edit of the outbox message to the copy of the recipient.
    /// newMessage: null keeps the text, any other value (an empty string included) replaces it.
    /// The edit is skipped when the recipient deleted its copy or a newer edit was applied already
    /// (sourceEditVersion is the version of the outbox message, 0 for commands created before versions existed).
    /// </summary>
    public void EditInboxMessage(
        RequestInfo requestInfo,
        int messageId,
        string? newMessage,
        int editDate,
        TVector<IMessageEntity>? entities = null,
        IMessageMedia? media = null,
        IReplyMarkup? replyMarkup = null,
        bool invertMedia = false,
        List<string>? hashtags = null,
        IMessageAction? messageAction = null,
        ReadOnlyMemory<byte>? encryptedData = null,
        bool onlyEditMessageAction = false,
        bool isRichMessage = false,
        bool editHide = false,
        MessageType? messageType = null,
        List<long>? mentionedUserIds = null,
        int sourceEditVersion = 0
        )
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);

        var oldMessageItem = _state.MessageItem;
        var isSkipped = _state.IsDeleted ||
                        (sourceEditVersion > 0 && sourceEditVersion <= oldMessageItem.EditVersion);
        var isMessageEdited = newMessage != null;
        // The outbox message decides whether the edit is hidden, e.g. todo list updates
        editHide = editHide || (oldMessageItem.SenderUserId == MyTelegramConsts.BotFatherUserId && (replyMarkup != null || oldMessageItem.ReplyMarkup != null));
        var newMedia = media switch
        {
            null => oldMessageItem.Media,
            TMessageMediaEmpty => null,
            _ => media
        };
        var newEntities = isMessageEdited ? entities : oldMessageItem.Entities;
        var resolvedMessageType = messageType ?? oldMessageItem.MessageType;
        var resolvedMentionedUserIds = isMessageEdited
            ? mentionedUserIds ?? oldMessageItem.MentionedUserIds
            : oldMessageItem.MentionedUserIds;
        var resolvedHasUrl = MessageContentUrlHelper.HasUrl(resolvedMessageType, newMedia, newEntities);

        var newMessageItem = oldMessageItem with
        {
            Message = isMessageEdited ? encryptedData != null ? string.Empty : newMessage! : oldMessageItem.Message,
            Entities = newEntities,
            Media = newMedia,
            MessageType = resolvedMessageType,
            MentionedUserIds = resolvedMentionedUserIds,
            HasUrl = resolvedHasUrl,
            ReplyMarkup = replyMarkup,
            EditDate = editDate,
            EditHide = editHide,
            InvertMedia = isMessageEdited || media != null ? invertMedia : oldMessageItem.InvertMedia,
            Hashtags = isMessageEdited ? hashtags : oldMessageItem.Hashtags,
            MessageAction = messageAction ?? oldMessageItem.MessageAction,
            // Text without encrypted data is not encrypted, the old encrypted text must not be shown instead of it
            EncryptedData = isMessageEdited ? encryptedData : oldMessageItem.EncryptedData,
            EditVersion = sourceEditVersion > 0 ? sourceEditVersion : oldMessageItem.EditVersion + 1
        };

        if (onlyEditMessageAction)
        {
            newMessageItem = oldMessageItem with
            {
                MessageAction = messageAction
            };
        }

        if (isSkipped)
        {
            newMessageItem = oldMessageItem;
        }

        Emit(new InboxMessageEditedEventV2(
            requestInfo,
            oldMessageItem,
            newMessageItem,
            isSkipped));
    }

    /// <summary>
    /// Edits the message of its owner (the sender of a private message, or the channel).
    /// newMessage: null keeps the text, any other value (an empty string included) replaces the text and everything that
    /// belongs to it (entities, hashtags, encrypted data, rich message). media: null keeps the media,
    /// TMessageMediaEmpty removes it. The checks that need read models are done by the callers, which pass
    /// ignoreEditTimeLimit for the messages that can be edited at any time.
    /// </summary>
    public void EditOutboxMessage(RequestInfo requestInfo,
        int messageId,
        string? newMessage,
        int editDate,
        TVector<IMessageEntity>? entities = null,
        IMessageMedia? media = null,
        IReplyMarkup? replyMarkup = null,
        bool invertMedia = false,
        List<string>? hashtags = null,
        InboxItem? inboxItem = null,
        ReadOnlyMemory<byte>? encryptedData = null,
        ReadOnlyMemory<byte>? inboxMessageEncryptedData = null,
        string? fromRank = null,
        bool isEditFromRank = false,
        bool isSyncedFromLinkedChannelPost = false,
        MessageType? messageType = null,
        List<long>? mentionedUserIds = null,
        bool ignoreEditTimeLimit = false,
        MessageEditReason editReason = MessageEditReason.Content,
        int sourceEditVersion = 0
        )
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.IsDeleted)
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
        }

        var oldMessageItem = _state.MessageItem;
        // The edits of a channel post may reach its discussion group copy out of order, an older edit is ignored
        if (isSyncedFromLinkedChannelPost && sourceEditVersion > 0 && sourceEditVersion <= oldMessageItem.EditVersion)
        {
            return;
        }

        // A forwarded message would show the new content as written by the original author
        if (editReason == MessageEditReason.Content &&
            (oldMessageItem.FwdHeader != null || oldMessageItem.SendMessageType == SendMessageType.MessageService))
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
        }

        // The copy of a channel post in the discussion group follows the edits of the post
        if (isSyncedFromLinkedChannelPost)
        {
            if (!oldMessageItem.IsForwardFromChannelPost)
            {
                RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
            }
        }
        else if (editReason is MessageEditReason.Content or MessageEditReason.System)
        {
            if (!oldMessageItem.Post && !ignoreEditTimeLimit &&
                oldMessageItem.Date + MyTelegramConsts.EditTimeLimit < DateTime.UtcNow.ToTimestamp() &&
                requestInfo.UserId != MyTelegramConsts.BotFatherUserId)
            {
                RpcErrors.RpcErrors400.MessageEditTimeExpired.ThrowRpcError();
            }

            if (!oldMessageItem.IsOut)
            {
                RpcErrors.RpcErrors403.MessageAuthorRequired.ThrowRpcError();
            }
        }

        var isMessageEdited = newMessage != null;

        var newMedia = media switch
        {
            null => oldMessageItem.Media,
            TMessageMediaEmpty => null,
            _ => media
        };
        var newEntities = isMessageEdited ? entities : oldMessageItem.Entities;
        var inboxItems = oldMessageItem.InboxItems ?? (inboxItem != null ? [inboxItem] : null);
        var resolvedMessageType = messageType ?? oldMessageItem.MessageType;
        var resolvedMentionedUserIds = isMessageEdited
            ? mentionedUserIds ?? oldMessageItem.MentionedUserIds
            : oldMessageItem.MentionedUserIds;
        var resolvedHasUrl = MessageContentUrlHelper.HasUrl(resolvedMessageType, newMedia, newEntities);
        var editVersion = isSyncedFromLinkedChannelPost && sourceEditVersion > 0
            ? sourceEditVersion
            : oldMessageItem.EditVersion + 1;

        var newMessageItem = oldMessageItem with
        {
            Message = isMessageEdited ? encryptedData != null ? string.Empty : newMessage! : oldMessageItem.Message,
            Entities = newEntities,
            Media = newMedia,
            MessageType = resolvedMessageType,
            MentionedUserIds = resolvedMentionedUserIds,
            HasUrl = resolvedHasUrl,
            EditDate = editDate,
            InvertMedia = isMessageEdited || media != null ? invertMedia : oldMessageItem.InvertMedia,
            Hashtags = isMessageEdited ? hashtags : oldMessageItem.Hashtags,
            InboxItems = inboxItems,
            // Text without encrypted data is not encrypted, the old encrypted text must not be shown instead of it
            EncryptedData = isMessageEdited ? encryptedData : oldMessageItem.EncryptedData,
            InboxMessageEncryptedData = isMessageEdited ? inboxMessageEncryptedData : oldMessageItem.InboxMessageEncryptedData,
            EditVersion = editVersion
        };

        if (isEditFromRank)
        {
            newMessageItem = oldMessageItem with
            {
                EditDate = editDate,
                EditVersion = editVersion
            };
        }

        Emit(new OutboxMessageEditedEventV2(requestInfo,
            oldMessageItem,
            newMessageItem,
            editReason
        ));
    }

    private void UpdateTodoMedia(RequestInfo requestInfo, IMessageMedia todoMedia, int editDate)
    {
        var oldMessageItem = _state.MessageItem;
        if (oldMessageItem.Media is not TMessageMediaToDo || todoMedia is not TMessageMediaToDo)
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
        }

        var newMessageItem = oldMessageItem with
        {
            Media = todoMedia,
            EditHide = true,
            EditDate = editDate,
            EditVersion = oldMessageItem.EditVersion + 1
        };

        Emit(new OutboxMessageEditedEventV2(requestInfo,
            oldMessageItem,
            newMessageItem,
            MessageEditReason.Todo
        ));
    }

    [DoNotInheritRequestCommand]
    public void ForwardMessage(
        RequestInfo requestInfo,
        long randomId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        // A deleted message must not become readable again through a forwarded copy
        if (_state.IsDeleted)
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
        }

        var originalMessageItem = _state.MessageItem;
        Emit(new MessageForwardedEvent(requestInfo, randomId, originalMessageItem));
    }

    public void IncrementViews()
    {
        // Only messages that carry a view counter (channel posts) can be incremented
        if (IsNew || _state.IsDeleted || _state.MessageItem.Views == null)
        {
            return;
        }

        // The local name and type define the generated event property (int? Views), keep them for event compatibility
        int? views = _state.MessageItem.Views + 1;
        Emit(new MessageViewsIncrementedEvent(_state.MessageItem.MessageId, views));
    }

    [DoNotInheritRequestCommand]
    public void PinChannelMessage(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var channelId = _state.MessageItem.ToPeer.PeerId;
        Emit(new ChannelMessagePinnedEvent(requestInfo, channelId, _state.MessageItem.MessageId));
    }

    [DoNotInheritRequestCommand]
    public void ReadInboxHistory(RequestInfo requestInfo,
        long readerUid)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var isOut = _state.MessageItem.SenderPeer.PeerId == readerUid;
        Emit(new InboxMessageHasReadEvent(requestInfo,
            readerUid,
            _state.MessageItem.MessageId,
            _state.MessageItem.SenderPeer.PeerId,
            _state.SenderMessageId,
            _state.MessageItem.ToPeer,
            isOut
        ));
    }

    [DoNotInheritRequestCommand]
    public void ReplyToMessage(RequestInfo requestInfo, Peer replierPeer, int repliesPts, int messageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var currentReply = _state.MessageItem.Reply;
        // Replies are counted once, a repeated delivery of the same reply is ignored
        if (currentReply?.MaxId >= messageId)
        {
            return;
        }

        // The state is only changed by applying the event
        var recentRepliers = new List<Peer>(currentReply?.RecentRepliers ?? []);
        recentRepliers.RemoveAll(p => p.PeerId == replierPeer.PeerId);
        recentRepliers.Insert(0, replierPeer);
        if (recentRepliers.Count > MyTelegramConsts.MaxRecentRepliersCount)
        {
            recentRepliers.RemoveRange(MyTelegramConsts.MaxRecentRepliersCount,
                recentRepliers.Count - MyTelegramConsts.MaxRecentRepliersCount);
        }

        var reply = new MessageReply(currentReply?.ChannelId, (currentReply?.Replies ?? 0) + 1, repliesPts, messageId, recentRepliers);

        long? postChannelId = null;
        int? postMessageId = null;
        if (_state.MessageItem.FwdHeader?.ForwardFromLinkedChannel ?? false)
        {
            postChannelId = _state.MessageItem.PostChannelId;
            postMessageId = _state.MessageItem.PostMessageId;
        }

        var channelId = _state.MessageItem.ToPeer.PeerId;
        var replyToMessageId = _state.MessageItem.MessageId;
        Emit(new ReplyChannelMessageCompletedEvent(requestInfo, channelId,
            replyToMessageId, reply, postChannelId, postMessageId));
    }

    /// <summary>
    /// A reply in the thread of this message was deleted.
    /// </summary>
    [DoNotInheritRequestCommand]
    public void RemoveReply(RequestInfo requestInfo, int deletedMessageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var currentReply = _state.MessageItem.Reply;
        if (currentReply == null || currentReply.Replies <= 0 || deletedMessageId > (currentReply.MaxId ?? 0))
        {
            return;
        }

        var reply = new MessageReply(currentReply.ChannelId, currentReply.Replies - 1, currentReply.RepliesPts,
            currentReply.MaxId, currentReply.RecentRepliers?.ToList());

        long? postChannelId = null;
        int? postMessageId = null;
        if (_state.MessageItem.FwdHeader?.ForwardFromLinkedChannel ?? false)
        {
            postChannelId = _state.MessageItem.PostChannelId;
            postMessageId = _state.MessageItem.PostMessageId;
        }

        var channelId = _state.MessageItem.ToPeer.PeerId;
        var replyToMessageId = _state.MessageItem.MessageId;
        Emit(new MessageReplyRemovedEvent(requestInfo, channelId, replyToMessageId, reply, postChannelId, postMessageId));
    }

    [DoNotInheritRequestCommand]
    public void UpdateInboxMessagePinned(
        RequestInfo requestInfo,
        bool pinned,
        bool pmOneSide,
        bool silent,
        int date)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var item = _state.MessageItem;
        var ownerPeerId = item.OwnerPeer.PeerId;
        Emit(new InboxMessagePinnedUpdatedEvent(
            requestInfo,
            ownerPeerId,
            item.MessageId,
            pinned,
            pmOneSide,
            silent,
            date,
            item.ToPeer,
            _state.Pts));
    }

    public void UpdateMessageRely(int pts)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var ownerChannelId = _state.MessageItem.OwnerPeer.PeerId;
        var channelId = MyTelegramConsts.DeletedChannelIdForChannelPost;
        Emit(new MessageReplyUpdatedEvent(ownerChannelId,
            channelId, _state.MessageItem.MessageId, pts));
    }

    [DoNotInheritRequestCommand]
    public void UpdateOutboxMessagePinned(
        RequestInfo requestInfo,
        bool pinned,
        bool pmOneSide,
        bool silent,
        int date)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var item = _state.MessageItem;
        var ownerPeerId = item.OwnerPeer.PeerId;
        var senderPeerId = item.SenderPeer.PeerId;
        Emit(new OutboxMessagePinnedUpdatedEvent(
            requestInfo,
            ownerPeerId,
            item.MessageId,
            pinned,
            pmOneSide,
            silent,
            date,
            _state.InboxItems,
            senderPeerId,
            _state.SenderMessageId,
            item.ToPeer,
            _state.Pts,
            _state.MessageItem.Post
        ));
    }

    protected override Task<MessageSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new MessageSnapshot(_state.MessageItem,
            _state.InboxItems,
            _state.SenderMessageId,
            _state.Pinned,
            _state.EditDate,
            //_state.EditHide,
            _state.Edited,
            _state.Pts,
            _state.IsDeleted
        ));
    }

    protected override Task LoadSnapshotAsync(MessageSnapshot snapshot,
      ISnapshotMetadata metadata,
      CancellationToken cancellationToken)
    {
        _state.LoadSnapshot(snapshot);
        return Task.CompletedTask;
    }
}