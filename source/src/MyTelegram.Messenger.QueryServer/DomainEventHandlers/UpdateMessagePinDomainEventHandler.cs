using MyTelegram.Messenger.Services.Impl;
using MyTelegram.Messenger.Services.Interfaces;
using MyTelegram.Services.Extensions;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class UpdateMessagePinDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IUpdateLogWriter updateLogWriter) : DomainEventHandlerBase(objectMessageSender, commandBus,
        idGenerator, updateLogWriter),
    ISubscribeAsynchronousTo<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, UpdateMessagePinnedCompletedSagaEvent>,
    ISubscribeAsynchronousTo<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId,
        UpdateParticipantMessagePinnedCompletedSagaEvent>,
    ISubscribeAsynchronousTo<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllMessagesCompletedSagaEvent>,
    ISubscribeAsynchronousTo<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllParticipantMessagesCompletedSagaEvent>
{
    public async Task HandleAsync(
        IDomainEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllMessagesCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var updates = CreateUpdates(domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount,
            domainEvent.AggregateEvent.MessageIds, domainEvent.AggregateEvent.ToPeer, false);

        var ownerUserId = domainEvent.AggregateEvent.OwnerUserId ?? domainEvent.AggregateEvent.RequestInfo.UserId;
        var toPeer = domainEvent.AggregateEvent.ToPeer;
        if (toPeer.PeerType == PeerType.User)
        {
            toPeer = toPeer with { PeerId = ownerUserId };
        }

        updates = await SavePushUpdatesAsync(toPeer.PeerId, updates, domainEvent.AggregateEvent.Pts);
        var finalPts = UpdateLogEntryFactory.GetMaxPts(toPeer.PeerId, updates) ?? domainEvent.AggregateEvent.Pts;
        var r = new TAffectedHistory
        {
            Pts = finalPts,
            PtsCount = domainEvent.AggregateEvent.PtsCount,
            Offset = domainEvent.AggregateEvent.Offset
        };
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, r, pts: r.Pts);

        await PushUpdatesToPeerAsync(toPeer, updates,
            ownerUserId == domainEvent.AggregateEvent.RequestInfo.UserId
                ? domainEvent.AggregateEvent.RequestInfo.PermAuthKeyId
                : null,
            pts: finalPts, skipSaveUpdates: true);
    }

    public Task HandleAsync(
        IDomainEvent<UnpinAllMessagesSaga, UnpinAllMessagesSagaId, UnpinAllParticipantMessagesCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var updates = CreateUpdates(domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount,
            domainEvent.AggregateEvent.MessageIds,
            domainEvent.AggregateEvent.ToPeer,
            false
        );

        return PushUpdatesToPeerAsync(domainEvent.AggregateEvent.OwnerPeerId.ToUserPeer(), updates,
            pts: domainEvent.AggregateEvent.Pts);
    }

    public async Task HandleAsync(
        IDomainEvent<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId, UpdateMessagePinnedCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var update = CreateUpdate(domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount,
            domainEvent.AggregateEvent.MessageIds,
            domainEvent.AggregateEvent.ToPeer,
            domainEvent.AggregateEvent.Pinned
        );
        IUpdates updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(update),
            Chats = new TVector<IChat>(),
            Users = new TVector<IUser>(),
            Date = DateTime.UtcNow.ToTimestamp()
        };

        var ownerUserId = domainEvent.AggregateEvent.OwnerUserId ?? domainEvent.AggregateEvent.RequestInfo.UserId;
        var toPeer = domainEvent.AggregateEvent.ToPeer;
        if (toPeer.PeerType == PeerType.User)
        {
            toPeer = toPeer with { PeerId = ownerUserId };
        }

        updates = await SavePushUpdatesAsync(toPeer.PeerId, updates, domainEvent.AggregateEvent.Pts);
        var finalPts = UpdateLogEntryFactory.GetMaxPts(toPeer.PeerId, updates) ?? domainEvent.AggregateEvent.Pts;
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, updates, pts: finalPts);

        await PushUpdatesToPeerAsync(toPeer, updates,
            ownerUserId == domainEvent.AggregateEvent.RequestInfo.UserId
                ? domainEvent.AggregateEvent.RequestInfo.PermAuthKeyId
                : null,
            pts: finalPts,
            skipSaveUpdates: true);
    }

    public Task HandleAsync(
        IDomainEvent<UpdateMessagePinnedSaga, UpdateMessagePinnedSagaId,
            UpdateParticipantMessagePinnedCompletedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        var updates = CreateUpdates(domainEvent.AggregateEvent.Pts, domainEvent.AggregateEvent.PtsCount,
            domainEvent.AggregateEvent.MessageIds, domainEvent.AggregateEvent.ToPeer,
            domainEvent.AggregateEvent.Pinned
        );
        return PushUpdatesToPeerAsync(domainEvent.AggregateEvent.OwnerPeerId.ToUserPeer(), updates,
            pts: domainEvent.AggregateEvent.Pts);
    }

    private IUpdate CreateUpdate(int pts, int ptsCount, List<int> messageIds, Peer toPeer, bool pinned)
    {
        IUpdate update;
        if (toPeer.PeerType == PeerType.Channel)
        {
            update = new TUpdatePinnedChannelMessages
            {
                Pinned = pinned,
                Pts = pts,
                PtsCount = ptsCount,
                Messages = new TVector<int>(messageIds),
                ChannelId = toPeer.PeerId
            };
        }
        else
        {
            update = new TUpdatePinnedMessages
            {
                Pinned = pinned,
                Pts = pts,
                PtsCount = ptsCount,
                Messages = new TVector<int>(messageIds),
                Peer = toPeer.ToPeer()
            };
        }

        return update;
    }

    private IUpdates CreateUpdates(int pts, int ptsCount, List<int> messageIds, Peer toPeer, bool pinned)
    {
        var update = CreateUpdate(pts, ptsCount, messageIds, toPeer, pinned);
        var updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(update),
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        return updates;
    }
}