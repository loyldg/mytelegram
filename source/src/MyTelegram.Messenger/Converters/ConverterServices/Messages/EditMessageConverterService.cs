namespace MyTelegram.Messenger.Converters.ConverterServices.Messages;

internal sealed class EditMessageConverterService(IMessageConverterService messageConverterService)
    : IEditMessageConverterService, ITransientDependency
{
    public IUpdates ToEditMessageUpdates(InboxMessageEditCompletedSagaEvent data)
    {
        return ToEditMessageUpdates(0, data.NewMessageItem);
    }

    private IUpdates ToEditMessageUpdates(long selfUserId, MessageItem item)
    {
        var message = messageConverterService.ToMessage(selfUserId, item);
        IUpdate update;
        if (item.ToPeer.PeerType == PeerType.Channel)
        {
            update = new TUpdateEditChannelMessage
            {
                Pts = item.Pts,
                PtsCount = 1,
                Message = messageConverterService.ToMessage(selfUserId, item)
            };
        }
        else
        {
            update = new TUpdateEditMessage
            {
                Message = message,
                Pts = item.Pts,
                PtsCount = 1
            };
        }
        return new TUpdates
        {
            Updates = new TVector<IUpdate>(update),
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };
    }

    public IUpdates ToEditMessageUpdates(long selfUserId, OutboxMessageEditCompletedSagaEvent data)
    {
        return ToEditMessageUpdatesCore(selfUserId, data);
    }

    private IUpdates ToEditMessageUpdatesCore(long selfUserId, OutboxMessageEditCompletedSagaEvent data)
    {
        IUpdate update = data.NewMessageItem.ToPeer.PeerType switch
        {
            PeerType.Channel => new TUpdateEditChannelMessage
            {
                Pts = data.NewMessageItem.Pts,
                PtsCount = 1,
                Message = messageConverterService.ToMessage(selfUserId, data.NewMessageItem)
            },
            _ => new TUpdateEditMessage
            {
                Message = messageConverterService.ToMessage(data.NewMessageItem.SenderPeer.PeerId, data.NewMessageItem),
                Pts = data.NewMessageItem.Pts,
                PtsCount = 1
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

    public IUpdates ToEditQuickReplyMessageUpdates(OutboxMessageEditCompletedSagaEvent data)
    {
        var updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(new TUpdateQuickReplyMessage
            {
                Message = messageConverterService.ToMessage(data.NewMessageItem.OwnerPeer.PeerId, data.NewMessageItem)
            }),
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        return updates;
    }
}