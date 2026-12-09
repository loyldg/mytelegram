using MyTelegram.Messenger.Services.Caching;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class ReadHistoryDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IPtsHelper ptsHelper,
    IChannelAppService channelAppService,
    IReadHistoryConverterService readHistoryConverterService,
    IUpdateLogWriter updateLogWriter
    )
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<DialogAggregate, DialogId, UpdateReadChannelInboxEvent>,
        ISubscribeAsynchronousTo<DialogAggregate, DialogId, UpdateReadChannelOutboxEvent>,
        ISubscribeAsynchronousTo<ReadHistorySaga, ReadHistorySagaId, UpdateInboxMaxIdCompletedSagaEvent>,
        ISubscribeAsynchronousTo<ReadHistorySaga, ReadHistorySagaId, UpdateOutboxMaxIdCompletedSagaEvent>
{
    public async Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, UpdateReadChannelInboxEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var requestInfo = aggregateEvent.RequestInfo;
        if (aggregateEvent.AlreadyRead)
        {
            await SendRpcMessageToClientAsync(requestInfo, new TBoolFalse(), requestInfo.UserId);
            return;
        }

        await SendRpcMessageToClientAsync(requestInfo, new TBoolTrue(), requestInfo.UserId);

        var channelReadModel = await channelAppService.GetAsync(aggregateEvent.ChannelId, false);
        var updates = new TUpdateShort
        {
            Update = new TUpdateReadChannelInbox
            {
                ChannelId = aggregateEvent.ChannelId,
                MaxId = aggregateEvent.MaxId,
                Pts = channelReadModel?.Pts ?? 0,
                StillUnreadCount = Math.Max(0, (channelReadModel?.TopMessageId ?? 0) - aggregateEvent.MaxId)
            },
            Date = DateTime.UtcNow.ToTimestamp()
        };

        await PushUpdatesToPeerAsync(requestInfo.UserId.ToUserPeer(), updates, excludeAuthKeyId: requestInfo.AuthKeyId);
    }

    public async Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, UpdateReadChannelOutboxEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var updates = new TUpdateShort
        {
            Update = new TUpdateReadChannelOutbox
            {
                ChannelId = aggregateEvent.ChannelId,
                MaxId = aggregateEvent.MaxId
            },
            Date = DateTime.UtcNow.ToTimestamp()
        };

        await PushUpdatesToPeerAsync(aggregateEvent.MessageSenderUserId.ToUserPeer(), updates);
    }

    public async Task HandleAsync(
        IDomainEvent<ReadHistorySaga, ReadHistorySagaId, UpdateInboxMaxIdCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var ownerUserId = domainEvent.AggregateEvent.OwnerUserId ?? domainEvent.AggregateEvent.RequestInfo.UserId;
        if (domainEvent.AggregateEvent.AlreadyRead)
        {
            await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
                new TAffectedMessages { Pts = ptsHelper.GetCachedPts(ownerUserId), PtsCount = 0 },
                ownerUserId);
            return;
        }

        var toPeerId = domainEvent.AggregateEvent.ToPeerId ?? ownerUserId;
        var updateReadHistoryInbox = new TUpdateReadHistoryInbox
        {
            Peer = toPeerId.ToUserPeer().ToPeer(),
            MaxId = domainEvent.AggregateEvent.MaxId,
            Pts = domainEvent.AggregateEvent.Pts,
            PtsCount = 1
        };
        var selfOtherDevicesUpdates = new TUpdates
        {
            Updates = new TVector<IUpdate>(updateReadHistoryInbox),
            Users = new TVector<IUser>(),
            Chats = new TVector<IChat>(),
            Date = DateTime.UtcNow.ToTimestamp()
        };
        var savedUpdates = await SavePushUpdatesAsync(
            ownerUserId,
            selfOtherDevicesUpdates,
            domainEvent.AggregateEvent.Pts,
            users: [ownerUserId]);
        var finalPts = updateReadHistoryInbox.Pts;
        var affectedMessages = new TAffectedMessages { Pts = finalPts, PtsCount = 1 };

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
            affectedMessages,
            ownerUserId);

        await PushUpdatesToPeerAsync(ownerUserId.ToUserPeer(),
            savedUpdates,
            ownerUserId == domainEvent.AggregateEvent.RequestInfo.UserId
                ? domainEvent.AggregateEvent.RequestInfo.AuthKeyId
                : null,
            pts: finalPts,
            skipSaveUpdates: true
        );
    }

    public async Task HandleAsync(
        IDomainEvent<ReadHistorySaga, ReadHistorySagaId, UpdateOutboxMaxIdCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var readHistoryUpdates =
            readHistoryConverterService.ToReadHistoryUpdates(domainEvent.AggregateEvent);

        var toPeer = new Peer(PeerType.User, domainEvent.AggregateEvent.UserId);
        await PushUpdatesToPeerAsync(
            toPeer,
            readHistoryUpdates,
            pts: domainEvent.AggregateEvent.Pts
        );
    }
}