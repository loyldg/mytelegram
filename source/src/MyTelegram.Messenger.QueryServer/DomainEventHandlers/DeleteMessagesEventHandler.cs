using MyTelegram.Messenger.Services.Caching;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

/// <summary>
/// The update log entry is written before the rpc result is sent: when the entry gets new pts the requesting device
/// is replied with the same pts as the other devices.
/// </summary>
public class DeleteMessagesEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IUpdatesConverterService updatesConverterService, IUpdateLogWriter updateLogWriter,
    IPtsHelper ptsHelper)
    : DomainEventHandlerBase(objectMessageSender, commandBus, idGenerator, updateLogWriter),
        ISubscribeAsynchronousTo<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteSelfMessagesCompletedSagaEvent>,
        ISubscribeAsynchronousTo<DeleteMessagesSaga4, DeleteMessagesSaga4Id,
            DeleteOtherParticipantMessagesCompletedSagaEvent>,
        ISubscribeAsynchronousTo<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteSelfHistoryCompletedSagaEvent>,
        ISubscribeAsynchronousTo<DeleteMessagesSaga4, DeleteMessagesSaga4Id,
            DeleteOtherParticipantHistoryCompletedSagaEvent>,
        ISubscribeAsynchronousTo<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId,
            DeleteChannelMessagesCompletedSagaEvent>,
        ISubscribeAsynchronousTo<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId,
            DeleteChannelHistoryCompletedSagaEvent>,
        ISubscribeAsynchronousTo<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId, DeleteReplyMessagesCompletedSagaEvent>,
        ISubscribeAsynchronousTo<DialogAggregate, DialogId, ChannelHistoryClearedEvent>
{
    public async Task HandleAsync(
        IDomainEvent<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId, DeleteChannelHistoryCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var channelId = aggregateEvent.ChannelId;
        if (aggregateEvent.PtsCount == 0)
        {
            // All messages were already deleted by an earlier request
            IObject emptyResult = aggregateEvent.IsDeleteHistoryForEveryone
                ? CreateEmptyUpdates()
                : new TAffectedHistory
                {
                    Pts = ptsHelper.GetCachedPts(channelId),
                    PtsCount = 0,
                    Offset = 0
                };
            await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo, emptyResult);
            return;
        }

        var updates = updatesConverterService.ToDeleteMessagesUpdates(PeerType.Channel,
            new DeletedBoxItem(channelId, aggregateEvent.Pts, aggregateEvent.PtsCount, aggregateEvent.MessageIds),
            DateTime.UtcNow.ToTimestamp());
        updates = await SavePushUpdatesAsync(channelId, updates, aggregateEvent.Pts,
            aggregateEvent.RequestInfo.AuthKeyId, chats: [channelId]);
        var pts = GetPts(updates, aggregateEvent.Pts);

        // channels.deleteHistory returns the updates, the other methods return messages.affectedHistory
        IObject r = aggregateEvent.IsDeleteHistoryForEveryone
            ? updates
            : new TAffectedHistory
            {
                Pts = pts,
                PtsCount = aggregateEvent.PtsCount,
                // Clients call the method again while the offset is greater than 0
                Offset = aggregateEvent.IsLastPage ? 0 : aggregateEvent.MessageIds.Min()
            };
        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo, r, aggregateEvent.RequestInfo.UserId, pts,
            PeerType.Channel);

        await PushUpdatesToChannelMemberAsync(aggregateEvent.RequestInfo.UserId.ToUserPeer(),
            channelId.ToChannelPeer(),
            updates,
            aggregateEvent.RequestInfo.AuthKeyId,
            pts: pts,
            skipSaveUpdates: true
        );
    }

    public async Task HandleAsync(
        IDomainEvent<DeleteChannelMessagesSaga, DeleteChannelMessagesSagaId, DeleteChannelMessagesCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var channelId = aggregateEvent.ChannelId;
        if (aggregateEvent.PtsCount == 0)
        {
            // All messages were already deleted by an earlier request
            await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo, new TAffectedMessages
            {
                Pts = ptsHelper.GetCachedPts(channelId),
                PtsCount = 0
            });
            return;
        }

        var updates = updatesConverterService.ToDeleteMessagesUpdates(PeerType.Channel,
            new DeletedBoxItem(channelId, aggregateEvent.Pts,
                aggregateEvent.PtsCount, aggregateEvent.MessageIds),
            DateTime.UtcNow.ToTimestamp());

        updates = await SavePushUpdatesAsync(channelId, updates, aggregateEvent.Pts,
            aggregateEvent.RequestInfo.AuthKeyId, chats: new List<long> { channelId });
        var pts = GetPts(updates, aggregateEvent.Pts);

        var r = new TAffectedMessages
        {
            Pts = pts,
            PtsCount = aggregateEvent.PtsCount
        };

        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo, r,
            aggregateEvent.RequestInfo.UserId,
            pts,
            PeerType.Channel
        );

        await PushUpdatesToChannelMemberAsync(aggregateEvent.RequestInfo.UserId.ToUserPeer(),
            channelId.ToChannelPeer(),
            updates,
            aggregateEvent.RequestInfo.AuthKeyId,
            pts: pts,
            skipSaveUpdates: true
        );
    }

    public async Task HandleAsync(
        IDomainEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteOtherParticipantHistoryCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var updates = updatesConverterService.ToDeleteMessagesUpdates(PeerType.User,
            new DeletedBoxItem(aggregateEvent.UserId, aggregateEvent.Pts,
                aggregateEvent.PtsCount, aggregateEvent.MessageIds),
            DateTime.UtcNow.ToTimestamp());

        await PushUpdatesToPeerAsync(aggregateEvent.UserId.ToUserPeer(), updates,
            pts: aggregateEvent.Pts);
    }

    public async Task HandleAsync(
        IDomainEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteOtherParticipantMessagesCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var updates = updatesConverterService.ToDeleteMessagesUpdates(PeerType.User,
            new DeletedBoxItem(aggregateEvent.UserId, aggregateEvent.Pts,
                aggregateEvent.PtsCount, aggregateEvent.MessageIds),
            DateTime.UtcNow.ToTimestamp());

        await PushUpdatesToPeerAsync(aggregateEvent.UserId.ToUserPeer(), updates,
            pts: aggregateEvent.Pts);
    }

    public async Task HandleAsync(
        IDomainEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteSelfHistoryCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var userId = aggregateEvent.RequestInfo.UserId;
        var selfOtherDeviceUpdates = updatesConverterService.ToDeleteMessagesUpdates(PeerType.User,
            new DeletedBoxItem(userId, aggregateEvent.Pts,
                aggregateEvent.PtsCount, aggregateEvent.MessageIds),
            DateTime.UtcNow.ToTimestamp());
        selfOtherDeviceUpdates = await SavePushUpdatesAsync(userId, selfOtherDeviceUpdates, aggregateEvent.Pts,
            aggregateEvent.RequestInfo.AuthKeyId, users: [userId]);
        var pts = GetPts(selfOtherDeviceUpdates, aggregateEvent.Pts);

        IObject r = new TAffectedHistory
        {
            Pts = pts,
            PtsCount = aggregateEvent.PtsCount,
            Offset = aggregateEvent.Offset
        };
        if (aggregateEvent.IsDeletePhoneCallHistory)
        {
            r = new TAffectedFoundMessages
            {
                Pts = pts,
                PtsCount = aggregateEvent.PtsCount,
                Offset = aggregateEvent.Offset,
                Messages = new TVector<int>(aggregateEvent.MessageIds)
            };
        }

        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo, r);

        await PushUpdatesToPeerAsync(userId.ToUserPeer(), selfOtherDeviceUpdates,
            aggregateEvent.RequestInfo.AuthKeyId, pts: pts, skipSaveUpdates: true);
    }

    public async Task HandleAsync(
        IDomainEvent<DeleteMessagesSaga4, DeleteMessagesSaga4Id, DeleteSelfMessagesCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var ownerUserId = aggregateEvent.OwnerUserId ?? aggregateEvent.RequestInfo.UserId;
        var excludeAuthKeyId = ownerUserId == aggregateEvent.RequestInfo.UserId
            ? aggregateEvent.RequestInfo.AuthKeyId
            : (long?)null;
        var selfOtherDeviceUpdates = updatesConverterService.ToDeleteMessagesUpdates(PeerType.User,
            new DeletedBoxItem(ownerUserId, aggregateEvent.Pts,
                aggregateEvent.PtsCount, aggregateEvent.MessageIds),
            DateTime.UtcNow.ToTimestamp());
        selfOtherDeviceUpdates = await SavePushUpdatesAsync(ownerUserId, selfOtherDeviceUpdates, aggregateEvent.Pts,
            excludeAuthKeyId, users: [ownerUserId]);
        var pts = GetPts(selfOtherDeviceUpdates, aggregateEvent.Pts);

        var r = new TAffectedMessages
        {
            Pts = pts,
            PtsCount = aggregateEvent.PtsCount
        };
        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo,
            r,
            ownerUserId, pts);

        await PushUpdatesToPeerAsync(ownerUserId.ToUserPeer(), selfOtherDeviceUpdates,
            excludeAuthKeyId,
            pts: pts,
            skipSaveUpdates: true);
    }

    public Task HandleAsync(
        IDomainEvent<DeleteReplyMessagesSaga, DeleteReplyMessagesSagaId, DeleteReplyMessagesCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        // All replies were already deleted by an earlier request
        if (domainEvent.AggregateEvent.PtsCount == 0)
        {
            return Task.CompletedTask;
        }

        var updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(new TUpdateDeleteChannelMessages
            {
                ChannelId = domainEvent.AggregateEvent.ChannelId,
                Messages = new TVector<int>(domainEvent.AggregateEvent.MessageIds),
                Pts = domainEvent.AggregateEvent.Pts,
                PtsCount = domainEvent.AggregateEvent.PtsCount
            }),
            Users = new TVector<IUser>(),
            Chats = new TVector<IChat>(),
            Date = DateTime.UtcNow.ToTimestamp()
        };

        return PushUpdatesToPeerAsync(domainEvent.AggregateEvent.ChannelId.ToChannelPeer(), updates,
            pts: domainEvent.AggregateEvent.Pts);
    }

    public async Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, ChannelHistoryClearedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var updateChannelAvailableMessages = new TUpdateChannelAvailableMessages
        {
            ChannelId = domainEvent.AggregateEvent.ChannelId,
            AvailableMinId = domainEvent.AggregateEvent.HistoryMinId
        };
        var updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(updateChannelAvailableMessages),
            Users = new TVector<IUser>(),
            Chats = new TVector<IChat>(),
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, updates);

        await PushMessageToPeerAsync(domainEvent.AggregateEvent.RequestInfo.UserId.ToUserPeer(), updates,
            domainEvent.AggregateEvent.RequestInfo.AuthKeyId);
    }

    /// <summary>
    /// The pts of the delete update, moved when the update log entry got new pts.
    /// </summary>
    private static int GetPts(IUpdates updates, int pts)
    {
        IEnumerable<IUpdate> updateList = updates switch
        {
            TUpdateShort updateShort => [updateShort.Update],
            TUpdates tUpdates => tUpdates.Updates,
            _ => []
        };
        foreach (var update in updateList)
        {
            switch (update)
            {
                case TUpdateDeleteMessages deleteMessages:
                    return deleteMessages.Pts;
                case TUpdateDeleteChannelMessages deleteChannelMessages:
                    return deleteChannelMessages.Pts;
            }
        }

        return pts;
    }

    private static TUpdates CreateEmptyUpdates()
    {
        return new TUpdates
        {
            Updates = [],
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };
    }
}
