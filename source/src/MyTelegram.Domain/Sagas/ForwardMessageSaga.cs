namespace MyTelegram.Domain.Sagas;

public class MessageReplyCreatedSagaEvent(long postChannelId, int postMessageId, long channelId, int messageId)
    : AggregateEvent<ForwardMessageSaga, ForwardMessageSagaId>
{
    public long PostChannelId { get; } = postChannelId;
    public int PostMessageId { get; } = postMessageId;
    public long ChannelId { get; } = channelId;
    public int MessageId { get; } = messageId;
}

public class ForwardMessageSaga : MyInMemoryAggregateSaga<ForwardMessageSaga, ForwardMessageSagaId, ForwardMessageSagaLocator>,
        IDurableSaga,
        ISagaIsStartedBy<TempAggregate, TempId, ForwardMessagesStartedEvent>,
        ISagaHandles<MessageAggregate, MessageId, MessageForwardedEvent>
{
    private readonly IDataEncryptionHelper2 _dataEncryptionHelper2;
    private readonly IIdGenerator _idGenerator;
    private readonly ForwardMessageState _state = new();

    public ForwardMessageSaga(ForwardMessageSagaId id, IEventStore eventStore,
        IDataEncryptionHelper2 dataEncryptionHelper2,
        IIdGenerator idGenerator) : base(id, eventStore)
    {
        _dataEncryptionHelper2 = dataEncryptionHelper2;
        _idGenerator = idGenerator;
        Register(_state);
    }

    public async Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessageForwardedEvent> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        var index = GetSourceMessageIndex(domainEvent.AggregateEvent);
        if (index < 0)
        {
            return;
        }

        var messageItem = CreateForwardedMessageItem(domainEvent.AggregateEvent.OriginalMessageItem,
            domainEvent.AggregateEvent.RandomId, index);
        Emit(new ForwardSingleMessageSuccessSagaEvent(new SendMessageItem(messageItem), index));

        await HandleForwardCompletedAsync();
    }

    private int GetSourceMessageIndex(MessageForwardedEvent aggregateEvent)
    {
        for (var i = 0; i < _state.RandomIdList.Count; i++)
        {
            if (_state.RandomIdList[i] == aggregateEvent.RandomId &&
                _state.IdList[i] == aggregateEvent.OriginalMessageItem.MessageId)
            {
                return i;
            }
        }

        return -1;
    }


    public async Task HandleAsync(IDomainEvent<TempAggregate, TempId, ForwardMessagesStartedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        var sourceMessageItems = domainEvent.AggregateEvent.SourceMessageItems;
        Emit(new ForwardMessageSagaStartedSagaEvent(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.FromPeer,
            domainEvent.AggregateEvent.ToPeer,
            domainEvent.AggregateEvent.MessageIds,
            domainEvent.AggregateEvent.RandomIds,
            domainEvent.AggregateEvent.ForwardFromLinkedChannel,
            domainEvent.AggregateEvent.Post,
            domainEvent.AggregateEvent.FromNames,
            domainEvent.AggregateEvent.SendAs,
            domainEvent.AggregateEvent.ReplyTo,
            domainEvent.AggregateEvent.DropAuthor,
            domainEvent.AggregateEvent.DropMediaCaptions,
            domainEvent.AggregateEvent.ForwardTarget,
            domainEvent.AggregateEvent.Silent,
            domainEvent.AggregateEvent.NoForwards,
            domainEvent.AggregateEvent.VideoTimestamp,
            domainEvent.AggregateEvent.PostAuthor
        ));

        if (sourceMessageItems == null)
        {
            ForwardMessage(domainEvent.AggregateEvent);
            return;
        }

        // The source messages (e.g. ephemeral messages) were read by the request handler
        for (var i = 0; i < sourceMessageItems.Count; i++)
        {
            var messageItem = CreateForwardedMessageItem(sourceMessageItems[i], _state.RandomIdList[i], i);
            Emit(new ForwardSingleMessageSuccessSagaEvent(new SendMessageItem(messageItem), i));
        }

        await HandleForwardCompletedAsync();
    }

    private void ForwardMessage(ForwardMessagesStartedEvent aggregateEvent)
    {
        var ownerPeerId = _state.FromPeer.PeerType == PeerType.Channel
            ? _state.FromPeer.PeerId
            : _state.RequestInfo.UserId;
        var index = 0;
        foreach (var messageId in aggregateEvent.MessageIds)
        {
            var randomId = aggregateEvent.RandomIds[index];
            var command = new ForwardMessageCommand(MessageId.Create(ownerPeerId, messageId),
                aggregateEvent.RequestInfo,
                randomId);
            Publish(command);
            index++;
        }
    }

    private async Task HandleForwardCompletedAsync()
    {
        if (!_state.IsCompleted)
        {
            return;
        }

        var items = await AllocateMessageIdsAsync();

        {
            // All messages are sent together, so the rpc result contains the updateMessageID of every random_id
            var command = new StartSendMessageCommand(TempId.New, _state.RequestInfo with
            {
                RequestId = Guid.NewGuid(),
                ReqMsgId = _state.ForwardFromLinkedChannel ? 0 : _state.RequestInfo.ReqMsgId
            },
                items,
                isSendGroupedMessages: items.Count > 1);
            Publish(command);

            if (_state.ForwardFromLinkedChannel)
            {
                foreach (var messageItem in items.Select(p => p.MessageItem))
                {
                    Emit(new MessageReplyCreatedSagaEvent(messageItem.PostChannelId!.Value,
                        messageItem.PostMessageId!.Value, _state.ToPeer.PeerId, messageItem.MessageId));
                }
            }
        }

        await CompleteAsync();
    }

    /// <summary>
    /// Allocates the message ids in the order of the source message ids in the request,
    /// and gives the messages of each forwarded album a new common group id.
    /// </summary>
    private async Task<List<SendMessageItem>> AllocateMessageIdsAsync()
    {
        var idType = IdType.MessageId;
        var newGroupIds = new Dictionary<long, long>();
        var items = new List<SendMessageItem>(_state.ForwardedItems.Count);
        foreach (var sendMessageItem in _state.ForwardedItems.Values)
        {
            var messageItem = sendMessageItem.MessageItem;
            var messageId = messageItem.MessageId;
            if (messageId == 0)
            {
                messageId = await _idGenerator.NextIdAsync(idType, messageItem.OwnerPeer.PeerId);
            }

            long? groupId = null;
            if (messageItem.GroupId.HasValue)
            {
                if (!newGroupIds.TryGetValue(messageItem.GroupId.Value, out var newGroupId))
                {
                    newGroupId = Random.Shared.NextInt64();
                    newGroupIds[messageItem.GroupId.Value] = newGroupId;
                }

                groupId = newGroupId;
            }

            messageItem = messageItem with { MessageId = messageId, GroupId = groupId };

            items.Add(sendMessageItem with { MessageItem = messageItem });
        }

        return items;
    }

    private MessageItem CreateForwardedMessageItem(MessageItem item, long randomId, int index)
    {
        var isForwardToSavedMessages = _state.ToPeer.PeerId == _state.RequestInfo.UserId;
        long? postChannelId = null;
        int? postMessageId = null;
        Peer? savedPeerId = null;
        Peer? sendAs = _state.SendAs;
        var isOut = true;
        string? fromName = null;
        _state.FromNames?.TryGetValue(item.SenderUserId, out fromName);

        var fwd = new MessageFwdHeader
        {
            Imported = false,
            SavedOut = false,
            FromName = fromName,
            SavedDate = null,
            PsaType = null,
            Date = item.Date
        };

        if (_state.ForwardFromLinkedChannel)
        {
            fwd.ChannelPost = item.MessageId;
            fwd.PostAuthor = item.PostAuthor;
            fwd.SavedFromPeer = item.ToPeer;
            fwd.SavedFromMsgId = item.MessageId;
            fwd.FromId = item.ToPeer;

            fwd.ForwardFromLinkedChannel = true;

            postChannelId = item.ToPeer.PeerId;
            postMessageId = item.MessageId;
            savedPeerId = _state.FromPeer;
            isOut = false;
        }
        else
        {
            switch (item.ToPeer.PeerType)
            {
                case PeerType.Channel:
                    fwd.FromId = item.SenderPeer;
                    fwd.SavedFromMsgId = item.MessageId;
                    fwd.SavedFromPeer = item.OwnerPeer;
                    fwd.PostAuthor = item.PostAuthor;
                    if (item.Post)
                    {
                        fwd.FromId = item.ToPeer;
                        fwd.ChannelPost = item.MessageId;
                    }

                    if (item.SendAs != null)
                    {
                        // When item.SendAs in a message is not null, it indicates that the message comes from a channel post or a discussion group admin.
                        // In this case, fwd.FromId should be set to the channel's ID or the discussion group's ID.
                        fwd.FromId = item.ToPeer;
                    }

                    if (item.IsForwardFromChannelPost)
                    {
                        fwd.FromId = item.ToPeer;
                        fwd.ChannelPost = item.FwdHeader?.ChannelPost;

                        if (item.FwdHeader != null)
                        {
                            fwd.FromId = item.FwdHeader.FromId;
                            fwd.ChannelPost = item.FwdHeader.ChannelPost;
                            fwd.SavedFromMsgId = item.FwdHeader.SavedFromMsgId;
                            fwd.SavedFromPeer = item.OwnerPeer;
                        }
                    }

                    if (item.FwdHeader != null)
                    {
                        fwd.ChannelPost = item.FwdHeader.ChannelPost;
                    }

                    break;

                case PeerType.User:
                    fwd.FromId = item.SenderPeer;
                    break;
            }

            // Forwarding an already forwarded message keeps its original source (e.g. forwarding from Saved Messages)
            if (item.FwdHeader != null && !item.IsForwardFromChannelPost)
            {
                fwd.FromId = item.FwdHeader.FromId;
                fwd.FromName = item.FwdHeader.FromName;
                fwd.Date = item.FwdHeader.Date;
                fwd.ChannelPost = item.FwdHeader.ChannelPost;
                fwd.PostAuthor = item.FwdHeader.PostAuthor;
            }

            if (isForwardToSavedMessages)
            {
                fwd.SavedOut = item.SenderUserId == _state.RequestInfo.UserId;
                fwd.SavedFromMsgId = item.MessageId;
                fwd.SavedFromPeer = _state.FromPeer;

                sendAs = item.SendAs;
                // Messages are grouped by their original dialog

                // Messages of a private chat with a user who hides forwards go to the anonymous saved dialog
                if (_state.FromPeer.PeerType == PeerType.User && !string.IsNullOrEmpty(fromName))
                {
                    fwd.SavedFromPeer = null;
                    fwd.SavedFromMsgId = null;
                    savedPeerId = MyTelegramConsts.AnonymousUserId.ToUserPeer();
                }
            }
            else
            {
                fwd.SavedFromPeer = null;
                fwd.SavedFromMsgId = null;
            }
            if (!string.IsNullOrEmpty(fwd.FromName))
            {
                fwd.FromId = null;
            }
        }

        var senderPeer = new Peer(PeerType.User, _state.RequestInfo.UserId);
        if (_state.ForwardFromLinkedChannel)
        {
            senderPeer = item.ToPeer;
        }
        // A suggested post uses the id allocated when publishing started, so a retried publish cannot create a second post
        // The other messages get their ids when all messages are ready, in the order of the request
        var outMessageId = 0;

        var ownerPeer = _state.ToPeer.PeerType == PeerType.Channel
            ? _state.ToPeer
            : senderPeer;
        var toPeer = _state.ToPeer;
        IInputReplyTo? replyTo = null;
        string message = item.Message;

        var forwardTarget = _state.ForwardTarget;

        if (_state.DropAuthor)
        {
            fwd = null;
            if (isForwardToSavedMessages)
            {
                // Dropping the author turns the forward into a direct message in our own saved dialog
                savedPeerId = _state.RequestInfo.UserId.ToUserPeer();
            }
        }

        var entities = item.Entities;
        var invertMedia = item.InvertMedia;
        var sourceEncryptedData = item.EncryptedData;
        // Only the captions of media are dropped, text messages (including link previews) are kept
        if (_state.DropMediaCaptions && item.Media != null && item.Media is not TMessageMediaWebPage)
        {
            message = string.Empty;
            entities = null;
            invertMedia = false;
            sourceEncryptedData = null;
        }

        Memory<byte>? encryptedMessageData = null;
        Memory<byte>? encryptedInboxMessageData = null;
        if (sourceEncryptedData?.Length > 0)
        {
            // 4:keyId 12:nonce 16:tag messageKey:32 8:salt
            var length = sourceEncryptedData.Value.Length + 72;
            encryptedMessageData = new byte[length];
            var decryptedMessage = _dataEncryptionHelper2.DecryptMessage(item.OwnerPeer.PeerId, sourceEncryptedData.Value);
            var count = _dataEncryptionHelper2.Encrypt(ownerPeer.PeerId, decryptedMessage, encryptedMessageData.Value.Span);
            encryptedMessageData = encryptedMessageData.Value[..count];

            if (toPeer.PeerType != PeerType.Channel)
            {
                encryptedInboxMessageData = new byte[length];
                var count2 =
                    _dataEncryptionHelper2.Encrypt(toPeer.PeerId, decryptedMessage, encryptedInboxMessageData.Value.Span);
                encryptedInboxMessageData = encryptedInboxMessageData.Value[..count2];
            }
        }
        else
        {
            if (!string.IsNullOrEmpty(message))
            {
                var length = message.Length * 4 + 72;
                encryptedMessageData = new byte[length];
                var count = _dataEncryptionHelper2.Encrypt(ownerPeer.PeerId, message, encryptedMessageData.Value.Span);
                encryptedMessageData = encryptedMessageData.Value[..count];

                if (toPeer.PeerType != PeerType.Channel)
                {
                    encryptedInboxMessageData = new byte[length];
                    var count2 =
                        _dataEncryptionHelper2.Encrypt(toPeer.PeerId, message, encryptedInboxMessageData.Value.Span);
                    encryptedInboxMessageData = encryptedInboxMessageData.Value[..count2];
                }
            }
        }

        var media = item.Media;
        // A forwarded dice keeps its value, a dice forwarded without the author is a new roll
        if (_state.DropAuthor && media is TMessageMediaDice { GameOutcome: null } messageMediaDice)
        {
            media = new TMessageMediaDice
            {
                Emoticon = messageMediaDice.Emoticon,
                Value = GetRandomDiceValue(messageMediaDice.Emoticon)
            };
        }

        if (_state.VideoTimestamp.HasValue && media is TMessageMediaDocument { Video: true } messageMediaDocument)
        {
            media = WithVideoTimestamp(messageMediaDocument, _state.VideoTimestamp.Value);
        }


        var messageItem = new MessageItem(
            ownerPeer,
            toPeer,
            senderPeer,
              // A forwarded suggested post is a new offer made by the forwarder, not by the author of the original message
              item.SenderUserId,
            outMessageId,
            message,
            DateTime.UtcNow.ToTimestamp(),
            randomId,
            isOut,
            SendMessageType.Text,
            MessageType.Text,
             // Messages forwarded to a quick reply shortcut are added to the shortcut like messages sent to it
             MessageSubType.ForwardMessage,
            MessageActionType: MessageActionType.None,
            //InputReplyTo: item.InputReplyTo,
            Entities: entities,
            Media: media,
            FwdHeader: fwd,
            Views: item.Views,
            PollId: item.PollId,
            EditHide: _state.ForwardFromLinkedChannel,
            Reply: _state.ForwardFromLinkedChannel ? item.Reply : null,
            IsForwardFromChannelPost: _state.ForwardFromLinkedChannel,
            PostChannelId: postChannelId,
            PostMessageId: postMessageId,
            Post: _state.Post,
            SendAs: sendAs,
            Pinned: _state.ForwardFromLinkedChannel,
            Silent: _state.Silent,
            SavedPeerId: savedPeerId,
            // The copy of a post in the discussion group keeps its signature, the other forwards are signed
            // by the rules of the target channel (the author of the source message is in fwd_from.post_author)
            PostAuthor: _state.ForwardFromLinkedChannel ? item.PostAuthor : _state.PostAuthor,
            InputReplyTo: replyTo,
            EncryptedData: encryptedMessageData,
            InboxMessageEncryptedData: encryptedInboxMessageData,
            TopMsgId: forwardTarget?.TopMsgId,
            // Replaced with a new group id when all messages are ready
            GroupId: item.GroupId,
            InvertMedia: invertMedia,
            NoForwards: _state.NoForwards
        );

        return messageItem;
    }

    /// <summary>
    /// Copies the media, the media of the source message is not changed.
    /// </summary>
    private static TMessageMediaDocument WithVideoTimestamp(TMessageMediaDocument media, int videoTimestamp) =>
        new()
        {
            Nopremium = media.Nopremium,
            Spoiler = media.Spoiler,
            Video = media.Video,
            Round = media.Round,
            Voice = media.Voice,
            Document = media.Document,
            AltDocuments = media.AltDocuments,
            VideoCover = media.VideoCover,
            VideoTimestamp = videoTimestamp,
            TtlSeconds = media.TtlSeconds
        };

    private static int GetRandomDiceValue(string emoticon)
    {
        switch (emoticon)
        {
            case "🎰": // Slot machine: 1-64
                return Random.Shared.Next(1, 65);
            case "⚽":
            case "⚽️":
            case "🏀":
                return Random.Shared.Next(1, 6);
            default: // 1-6
                return Random.Shared.Next(1, 7);
        }
    }
}
