namespace MyTelegram.Messenger.Converters.ConverterServices;

public class UpdatesConverterService(
    IMessageConverterService messageConverterService,
    IChatConverterService chatConverterService,
    IDraftMessageConverter draftMessageConverter
    ) : IUpdatesConverterService, ITransientDependency
{
    public IUpdates ToChannelMessageUpdates(long selfUserId, SendOutboxMessageCompletedSagaEvent aggregateEvent, bool mentioned = false)
    {
        if (aggregateEvent.IsSendGroupedMessages)
        {
            return CreateSendGroupedChannelMessageUpdates(selfUserId, aggregateEvent);
        }

        var item = aggregateEvent.MessageItems.First();
        var message = messageConverterService
            .ToMessage(
                selfUserId,
                aggregateEvent.MessageItem,
                mentioned: mentioned
            );
        var updateNewChannelMessage =
            new TUpdateNewChannelMessage
            {
                Message = message,
                Pts = item.Pts,
                PtsCount = 1
            };

        return new TUpdates
        {
            Chats = [],
            Date = item.Date,
            Seq = 0,
            Users = [],
            Updates = new TVector<IUpdate>(updateNewChannelMessage)
        };
    }

    private IUpdates CreateSendGroupedChannelMessageUpdates(long selfUserId, SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        // The updates are for the receivers (selfUserId == -1 means the channel members except the sender):
        // updateMessageID and the read position belong to the sender only, an updateReadChannelInbox here
        // would mark the whole history of the receiver as read
        List<IUpdate> updateList = aggregateEvent.MessageItems.Select(item => (IUpdate)new TUpdateNewChannelMessage
        {
            Message = messageConverterService.ToMessage(selfUserId, item),
            Pts = item.Pts,
            PtsCount = 1
        }).ToList();

        return new TUpdates
        {
            Updates = [.. updateList],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Users = []
        };
    }

    public IUpdates ToChannelUpdates(IRequestWithAccessHashKeyId request, IChannelReadModel channelReadModel,
        IPhotoReadModel? photoReadModel)
    {
        var channel = chatConverterService.ToChannel(request, channelReadModel, photoReadModel, null, false);
        if (channel is TChannel layeredChannel)
        {
            layeredChannel.Left = false;
        }

        return new TUpdates
        {
            Chats = new TVector<IChat>(channel),
            Updates = new TVector<IUpdate>(new TUpdateChannel { ChannelId = channelReadModel.ChannelId }),
            Users = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };
    }

    public async Task<IUpdates> ToCreateChannelUpdatesAsync(ChannelCreatedEvent eventData,
        SendOutboxMessageCompletedSagaEvent aggregateEvent, bool createUpdatesForSelf)
    {
        var channelId = eventData.ChannelId;
        var item = aggregateEvent.MessageItem;
        var updateList = ToChannelMessageServiceUpdates(item.MessageId,
            eventData.RandomId,
            item.Pts,
            null,
            item.OwnerPeer with { PeerType = PeerType.Channel },
            new TMessageActionChannelCreate { Title = eventData.Title },
            item.Date,
            0,
            createUpdatesForSelf
            );
        var updateChannel = new TUpdateChannel { ChannelId = eventData.ChannelId };
        updateList.Insert(1, updateChannel);
        //var channel = GetChatConverter().ToChannel(eventData);
        var channel = await chatConverterService.GetChannelAsync(eventData.RequestInfo, channelId, false, false);

        var updates = new TUpdates
        {
            Chats = new TVector<IChat>(channel),
            Date = item.Date,
            Updates = [.. updateList],
            Users = []
        };
        return updates;
    }

    public IUpdates ToDeleteMessagesUpdates(PeerType toPeerType,
        DeletedBoxItem item,
        int date)
    {
        if (toPeerType == PeerType.Channel)
        {
            return new TUpdateShort
            {
                Date = date,
                Update = new TUpdateDeleteChannelMessages
                {
                    ChannelId = item.OwnerPeerId,
                    Messages = [.. item.DeletedMessageIdList],
                    Pts = item.Pts,
                    PtsCount = item.PtsCount
                }
            };
        }

        return new TUpdates
        {
            Updates = new TVector<IUpdate>(new TUpdateDeleteMessages
            {
                Messages = [.. item.DeletedMessageIdList],
                Pts = item.Pts,
                PtsCount = item.PtsCount
            }),
            Chats = [],
            Users = [],
            Date = date,
            Seq = 0
        };
    }

    public virtual IUpdates ToDraftsUpdates(IReadOnlyCollection<IDraftReadModel> draftReadModels)
    {
        var draftUpdates = draftReadModels.Select(p => new TUpdateDraftMessage
        {
            Draft = draftMessageConverter.ToDraftMessage(p),
            Peer = p.Peer.ToPeer(),
            TopMsgId = p.Draft.TopMsgId
        });

        return new TUpdates
        {
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Users = [],
            Updates = [.. draftUpdates]
        };
    }


    public IUpdates ToEditUpdates(long selfUserId, MessageItem messageItem, int pts)
    {
        return ToEditUpdates(
            messageItem,
            pts,
            selfUserId);
    }

    public IUpdates ToInboxForwardMessageUpdates(ReceiveInboxMessageCompletedSagaEvent aggregateEvent)
    {
        // Several messages forwarded by one request are received together
        var item = aggregateEvent.MessageItem;
        return new TUpdates
        {
            Chats = [],
            Date = item.Date,
            Users = [],
            Seq = 0,
            Updates = [.. aggregateEvent.MessageItems.Select(p => (IUpdate)new TUpdateNewMessage
            {
                Message = messageConverterService.ToMessage(0, p),
                Pts = p.Pts,
                PtsCount = 1
            })]
        };
    }
    public IUpdates ToUpdatePinnedMessageServiceUpdates(long selfUserId, SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;

        var update = ToMessageServiceUpdate(selfUserId, item);
        return new TUpdates
        {
            Date = item.Date,
            Users = [],
            Chats = [],
            Seq = 0,
            Updates = new TVector<IUpdate>(update)
        };
    }


    public IUpdates ToUpdatePinnedMessageUpdates(SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        var updateMessageId = new TUpdateMessageID
        {
            Id = item.MessageId,
            RandomId = item.RandomId
        };

        var update = ToMessageServiceUpdate(aggregateEvent.RequestInfo.UserId, item with { SenderPeer = item.SendAs ?? item.SenderPeer });

        return new TUpdates
        {
            Date = item.Date,
            Users = [],
            Chats = [],
            Seq = 0,
            Updates = new TVector<IUpdate>(updateMessageId, update)
        };
    }

    public IUpdates ToUpdatePinnedMessageUpdates(ReceiveInboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;

        var update = ToMessageServiceUpdate(0, item);
        return new TUpdates
        {
            Updates = new TVector<IUpdate>(update),
            Chats = [],
            Date = item.Date,
            Seq = 0,
            Users = []
        };
    }

    private List<IUpdate> ToChannelMessageServiceUpdates(int messageId,
        long randomId,
        int pts,
        Peer? fromPeer,
        Peer toPeer,
        IMessageAction messageAction,
        int date,
        int? replyToMsgId,
        bool createUpdatesForSelf)
    {
        var updateMessageId = new TUpdateMessageID { Id = messageId, RandomId = randomId };
        var updateReadChannelInbox = new TUpdateReadChannelInbox
        {
            ChannelId = toPeer.PeerId,
            MaxId = messageId,
            // FolderId = 0,
            Pts = pts,
            StillUnreadCount = 0
        };
        var isOut = createUpdatesForSelf;
        var message = new TMessageService
        {
            Action = messageAction,
            Date = date,
            FromId = fromPeer.ToPeer(),
            Out = isOut,
            PeerId = toPeer.ToPeer(),
            Id = messageId,
            ReplyTo = ToMessageReplyHeader(replyToMsgId, null)
        };
        var updateNewChannelMessage = new TUpdateNewChannelMessage
        {
            Pts = pts,
            PtsCount = 1,
            Message = message
        };

        return [updateMessageId, updateReadChannelInbox, updateNewChannelMessage];
    }

    private IUpdates ToEditUpdates(
        MessageItem item,
        int pts,
        long selfUserId = 0
    )
    {
        var message = messageConverterService
            .ToMessage(selfUserId, item);

        IUpdate update = item.ToPeer.PeerType switch
        {
            PeerType.Channel => new TUpdateEditChannelMessage
            {
                Pts = pts,
                PtsCount = 1,
                Message = message
            },
            _ => new TUpdateEditMessage
            {
                Pts = pts,
                PtsCount = 1,
                Message = message
            }
        };

        return new TUpdates
        {
            Updates = new TVector<IUpdate>(update),
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };
    }

    private IUpdate ToMessageServiceUpdate(long selfUserId, MessageItem item)
    {
        var m = messageConverterService.ToMessage(selfUserId, item);

        if (item.ToPeer.PeerType == PeerType.Channel)
        {
            if (item.MessageAction is TMessageActionHistoryClear)
            {
                return new TUpdateEditChannelMessage { Message = m, Pts = item.Pts, PtsCount = 1 };
            }

            return new TUpdateNewChannelMessage { Message = m, Pts = item.Pts, PtsCount = 1 };
        }

        IUpdate updateNewMessage = new TUpdateNewMessage { Pts = item.Pts, PtsCount = 1, Message = m };
        if (item.MessageAction is TMessageActionHistoryClear)
        {
            updateNewMessage = new TUpdateEditMessage { Pts = item.Pts, PtsCount = 1, Message = m };
        }

        return updateNewMessage;
    }

    public IMessageReplyHeader? ToMessageReplyHeader(int? replyToMsgId,
        int? topMsgId)
    {
        if (replyToMsgId > 0)
        {
            return new TMessageReplyHeader
            {
                ReplyToMsgId = replyToMsgId.Value,
                ReplyToTopId = topMsgId /*, ForumTopic = topMsgId.HasValue*/
            };
        }

        return null;
    }
}