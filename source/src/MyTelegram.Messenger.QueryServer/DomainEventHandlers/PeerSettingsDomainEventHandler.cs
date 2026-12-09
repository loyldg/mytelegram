using MyTelegram.Domain.Aggregates.PeerSetting;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class PeerSettingsDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IPeerHelper peerHelper,
    IPeerSettingsAppService peerSettingsAppService,
    IUserConverterService userConverterService,
    IUpdateLogWriter updateLogWriter)
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<PeerSettingsAggregate, PeerSettingsId, PeerSettingsBarHiddenEvent>,
        ISubscribeAsynchronousTo<DialogAggregate, DialogId, DialogFirstOutgoingMessageSentEvent>
{
    /// <summary>
    /// The first reply in a private chat removes report_spam from the action bar, clients do not clear it by themselves
    /// </summary>
    public async Task HandleAsync(
        IDomainEvent<DialogAggregate, DialogId, DialogFirstOutgoingMessageSentEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var peer = aggregateEvent.ToPeer;
        if (peer.PeerType != PeerType.User)
        {
            return;
        }

        var settings = await peerSettingsAppService.BuildPeerSettingsForUpdateAsync(
            aggregateEvent.OwnerPeerId,
            peer,
            hasOutgoingMessage: true);

        var users = new TVector<IUser>();
        if (settings.BusinessBotId.HasValue)
        {
            var request = RequestInfo.Empty with { UserId = aggregateEvent.OwnerPeerId };
            users.Add(await userConverterService.GetUserAsync(request, settings.BusinessBotId.Value, false, false));
        }

        var updates = new TUpdates
        {
            Updates =
            [
                new TUpdatePeerSettings
                {
                    Peer = peer.ToPeer(),
                    Settings = settings
                }
            ],
            Users = users,
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };

        await PushUpdatesToPeerAsync(aggregateEvent.OwnerPeerId.ToUserPeer(), updates);
    }

    public async Task HandleAsync(
        IDomainEvent<PeerSettingsAggregate, PeerSettingsId, PeerSettingsBarHiddenEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var peer = peerHelper.GetPeer(aggregateEvent.PeerId);
        var settings = await peerSettingsAppService.BuildPeerSettingsForUpdateAsync(
            aggregateEvent.OwnerPeerId,
            peer,
            aggregateEvent.RequestInfo.Layer);

        var users = new TVector<IUser>();
        if (settings.BusinessBotId.HasValue)
        {
            var botUser = await userConverterService.GetUserAsync(aggregateEvent.RequestInfo, settings.BusinessBotId.Value, false, false);
            users.Add(botUser);
        }

        var updates = new TUpdates
        {
            Updates =
            [
                new TUpdatePeerSettings
                {
                    Peer = peer.ToPeer(),
                    Settings = settings
                }
            ],
            Users = users,
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };

        await PushUpdatesToPeerAsync(
            aggregateEvent.OwnerPeerId.ToUserPeer(),
            updates,
            excludeAuthKeyId: aggregateEvent.RequestInfo.PermAuthKeyId);
    }
}
