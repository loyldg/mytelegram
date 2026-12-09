namespace MyTelegram.ReadModel.Impl;

public class DialogReadModel : ReadModelBase, IDialogReadModel,
    IAmReadModelFor<DialogAggregate, DialogId, DialogCreatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, SetOutboxTopMessageSuccessEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, InboxMessageReceivedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DraftSavedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, ReadInboxMessage2Event>,
    IAmReadModelFor<DialogAggregate, DialogId, OutboxMessageHasReadEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, ReadChannelInboxMessageEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, ChannelHistoryClearedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, HistoryClearedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, ParticipantHistoryClearedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogPinChangedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, UpdateReadChannelOutboxEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, PinnedOrderChangedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, MentionCreatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, MentionReadEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, ReadInboxMaxIdUpdatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, ReadOutboxMaxIdUpdatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, TopMessageIdUpdatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogDeletedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogMessagesDeletedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, UpdateReadChannelInboxEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogFolderUpdatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogUpdatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DraftClearedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogLastMessageDateUpdatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogPeerNotifySettingsUpdatedEvent>,
    IAmReadModelFor<DialogAggregate, DialogId, DialogPinnedMsgIdUpdatedEvent>
{
    public virtual int ChannelHistoryMinId { get; private set; }
    public virtual DateTime CreationTime { get; private set; }
    public virtual Draft? Draft { get; private set; }
    public virtual string Id { get; private set; } = null!;
    public virtual int MaxSendOutMessageId { get; private set; }
    public virtual PeerNotifySettings? NotifySettings { get; protected set; }
    public virtual long OwnerId { get; private set; }
    public virtual bool Pinned { get; private set; }

    public virtual int PinnedMsgId { get; private set; }
    public virtual int PinnedOrder { get; private set; }

    public virtual int Pts { get; private set; }
    public virtual int ReadInboxMaxId { get; private set; }
    public virtual int ReadOutboxMaxId { get; private set; }

    public virtual long ToPeerId { get; private set; }
    public virtual PeerType ToPeerType { get; private set; }
    public virtual int TopMessage { get; set; }
    public virtual int UnreadCount { get; private set; }
    public virtual long? Version { get; set; }
    public int? TtlPeriod { get; set; }
    public int UnreadMentionsCount { get; private set; }
    public int? FolderId { get; private set; }
    public Peer? DefaultSendAs { get; private set; }

    public long FirstMessageSenderUserId { get; private set; }
    public bool HasOutgoingMessage { get; private set; }
    public int? TopicId { get; private set; }
    public int LastMessageDate { get; private set; }

    public IPeerNotifySettings? PeerNotifySettings { get; private set; }
    public bool Collapsed { get; private set; }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, ChannelHistoryClearedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        ChannelHistoryMinId = domainEvent.AggregateEvent.HistoryMinId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, DialogCreatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;
        OwnerId = domainEvent.AggregateEvent.OwnerId;
        ToPeerType = domainEvent.AggregateEvent.ToPeer.PeerType;
        ToPeerId = domainEvent.AggregateEvent.ToPeer.PeerId;
        ChannelHistoryMinId = domainEvent.AggregateEvent.ChannelHistoryMinId;
        CreationTime = domainEvent.AggregateEvent.CreationTime;
        TopMessage = domainEvent.AggregateEvent.TopMessageId;
        //TopMessageBoxId = domainEvent.AggregateEvent.TopMessageBoxId;
        Pts = 0;
        IsDeleted = false;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, DialogPinChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        Pinned = domainEvent.AggregateEvent.Pinned;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, DraftSavedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;

        Draft = domainEvent.AggregateEvent.Draft;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, HistoryClearedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        ChannelHistoryMinId = domainEvent.AggregateEvent.HistoryMinId;

        //IsDeleted = true;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, InboxMessageReceivedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;
        OwnerId = domainEvent.AggregateEvent.OwnerPeerId;

        TopMessage = domainEvent.AggregateEvent.MessageId;
        //TopMessageBoxId = domainEvent.AggregateEvent.MessageBoxId.Value;
        ToPeerType = domainEvent.AggregateEvent.ToPeer.PeerType;
        ToPeerId = domainEvent.AggregateEvent.ToPeer.PeerId;
        LastMessageDate = domainEvent.AggregateEvent.MessageDate;

        UnreadCount++;
        if (!Version.HasValue)
        {
            CreationTime = DateTime.UtcNow;
            FirstMessageSenderUserId = domainEvent.AggregateEvent.ToPeer.PeerId;
        }

        IsDeleted = false;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, OutboxMessageHasReadEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;

        ReadOutboxMaxId = domainEvent.AggregateEvent.MaxMessageId;
        if (TopMessage < ReadOutboxMaxId)
        {
            TopMessage = ReadOutboxMaxId;
        }

        IsDeleted = false;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, ParticipantHistoryClearedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        ChannelHistoryMinId = domainEvent.AggregateEvent.HistoryMinId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, PinnedOrderChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        PinnedOrder = domainEvent.AggregateEvent.Order;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, ReadChannelInboxMessageEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;
        ReadInboxMaxId = domainEvent.AggregateEvent.MaxId;
        if (TopMessage < ReadInboxMaxId)
        {
            TopMessage = ReadInboxMaxId;
        }

        var unreadCount = TopMessage - domainEvent.AggregateEvent.MaxId;
        if (unreadCount < 0)
        {
            unreadCount = 0;
        }

        UnreadCount = unreadCount;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, ReadInboxMessage2Event> domainEvent,
        CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;

        ReadInboxMaxId = domainEvent.AggregateEvent.MaxMessageId;
        if (TopMessage < ReadInboxMaxId)
        {
            TopMessage = ReadInboxMaxId;
        }

        UnreadCount = domainEvent.AggregateEvent.UnreadCount;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context,
        IDomainEvent<DialogAggregate, DialogId, SetOutboxTopMessageSuccessEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;
        TopMessage = domainEvent.AggregateEvent.MessageId;
        if (!Version.HasValue)
        {
            CreationTime = DateTime.UtcNow;
        }

        if (domainEvent.AggregateEvent.ClearDraft)
        {
            Draft = null;
        }

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, MentionCreatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        UnreadMentionsCount = domainEvent.AggregateEvent.UnreadMentionsCount;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, MentionReadEvent> domainEvent, CancellationToken cancellationToken)
    {
        UnreadMentionsCount = domainEvent.AggregateEvent.UnreadMentionsCount;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, UpdateReadChannelOutboxEvent> domainEvent, CancellationToken cancellationToken)
    {
        Id = DialogId.Create(domainEvent.AggregateEvent.MessageSenderUserId, PeerType.Channel, domainEvent.AggregateEvent.ChannelId).Value;

        ReadOutboxMaxId = domainEvent.AggregateEvent.MaxId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, ReadInboxMaxIdUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent.AggregateEvent.AlreadyRead)
        {
            return Task.CompletedTask;
        }

        ReadInboxMaxId = domainEvent.AggregateEvent.ReadInboxMaxId;
        UnreadCount = domainEvent.AggregateEvent.UnreadCount;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, ReadOutboxMaxIdUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent.AggregateEvent.AlreadyRead)
        {
            return Task.CompletedTask;
        }

        ReadOutboxMaxId = domainEvent.AggregateEvent.ReadOutboxMaxId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, TopMessageIdUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        TopMessage = domainEvent.AggregateEvent.NewTopMessageId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, UpdateReadChannelInboxEvent> domainEvent, CancellationToken cancellationToken)
    {
        if (domainEvent.AggregateEvent.AlreadyRead)
        {
            return Task.CompletedTask;
        }

        ReadInboxMaxId = domainEvent.AggregateEvent.MaxId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DialogFolderUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        FolderId = domainEvent.AggregateEvent.FolderId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DialogUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        Id = domainEvent.AggregateIdentity.Value;
        ToPeerId = domainEvent.AggregateEvent.ToPeer.PeerId;
        ToPeerType = domainEvent.AggregateEvent.ToPeer.PeerType;
        TopMessage = domainEvent.AggregateEvent.TopMessageId;
        OwnerId = domainEvent.AggregateEvent.OwnerUserId;
        if (!Version.HasValue)
        {
            CreationTime = DateTime.UtcNow;
        }

        LastMessageDate = domainEvent.AggregateEvent.MessageDate;
        // A new message shows a deleted dialog again
        IsDeleted = false;
        // Only the dialog of the sender of a private chat message is updated with a user peer
        if (ToPeerType == PeerType.User)
        {
            HasOutgoingMessage = true;
        }

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DraftClearedEvent> domainEvent, CancellationToken cancellationToken)
    {
        Draft = null;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DialogLastMessageDateUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        LastMessageDate = domainEvent.AggregateEvent.LastMessageDate;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DialogPeerNotifySettingsUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        PeerNotifySettings = domainEvent.AggregateEvent.PeerNotifySettings;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DialogPinnedMsgIdUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        PinnedMsgId = domainEvent.AggregateEvent.PinnedMsgId;

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DialogMessagesDeletedEvent> domainEvent, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(Id))
        {
            context.MarkForDeletion();
            return Task.CompletedTask;
        }

        TopMessage = domainEvent.AggregateEvent.NewTopMessageId;
        UnreadCount = Math.Max(0, UnreadCount - domainEvent.AggregateEvent.DeletedUnreadCount);

        return Task.CompletedTask;
    }

    public Task ApplyAsync(IReadModelContext context, IDomainEvent<DialogAggregate, DialogId, DialogDeletedEvent> domainEvent, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(Id))
        {
            context.MarkForDeletion();
            return Task.CompletedTask;
        }

        IsDeleted = true;
        TopMessage = 0;
        UnreadCount = 0;
        UnreadMentionsCount = 0;
        PinnedMsgId = 0;
        Draft = null;

        return Task.CompletedTask;
    }
}
