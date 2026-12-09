using MyTelegram.Domain.Aggregates.AppCode;
using MyTelegram.Domain.Aggregates.PeerNotifySetting;
using MyTelegram.Messenger.Extensions;
using MyTelegram.Messenger.Services.Impl;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public partial class OtherDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IEventBus eventBus,
    IQueryProcessor queryProcessor,
    IUserAppService userAppService,
    IUpdatesConverterService updatesConverterService,
    IUserConverterService userConverterService,
    ILayeredService<IAuthorizationConverter> layeredAuthorizationService,
    ICacheManager<GlobalPrivacySettingsCacheItem> cacheManager,
    IAggregateStore aggregateStore,
    ILogger<OtherDomainEventHandler> logger, IUpdateLogWriter updateLogWriter)
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<SignInSaga, SignInSagaId, SignInSuccessSagaEvent>,
        ISubscribeAsynchronousTo<SignInSaga, SignInSagaId, SignUpRequiredSagaEvent>,
        ISubscribeAsynchronousTo<AppCodeAggregate, AppCodeId, CheckSignInCodeCompletedEvent>,
        ISubscribeAsynchronousTo<ClearHistorySaga, ClearHistorySagaId, ClearSingleUserHistoryCompletedSagaEvent>,
        ISubscribeAsynchronousTo<PeerNotifySettingsAggregate, PeerNotifySettingsId, PeerNotifySettingsUpdatedEvent>,
        ISubscribeAsynchronousTo<PeerNotifySettingsAggregate, PeerNotifySettingsId, PeerNotifySettingsUpdatedEvent2>,
        ISubscribeAsynchronousTo<UserAggregate, UserId, UserGlobalPrivacySettingsChangedEvent>,
        ISubscribeAsynchronousTo<PinForwardedChannelMessageSaga, PinForwardedChannelMessageSagaId,
            PinChannelMessagePtsIncrementedSagaEvent>
{
    private readonly IObjectMessageSender _objectMessageSender = objectMessageSender;
    private readonly ICommandBus _commandBus = commandBus;

    public async Task HandleAsync(IDomainEvent<AppCodeAggregate, AppCodeId, CheckSignInCodeCompletedEvent> domainEvent, CancellationToken cancellationToken)
    {
        // SignInSaga cannot reply to the client, a wrong code is answered here
        if (!domainEvent.AggregateEvent.IsCodeValid)
        {
            logger.InvalidPhoneCode(domainEvent.AggregateEvent.RequestInfo.UserId, domainEvent.AggregateEvent.RequestInfo.AuthKeyId, domainEvent.AggregateEvent.RequestInfo.ReqMsgId);
            await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
                RpcErrors.RpcErrors400.PhoneCodeInvalid.ToRpcError());
        }
    }

    public async Task HandleAsync(
        IDomainEvent<ClearHistorySaga, ClearHistorySagaId, ClearSingleUserHistoryCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var ownerPeerId = aggregateEvent.DeletedBoxItem.OwnerPeerId;
        var date = DateTime.UtcNow.ToTimestamp();
        var updates = updatesConverterService
            .ToDeleteMessagesUpdates(aggregateEvent.ToPeerType,
                aggregateEvent.DeletedBoxItem,
                date);
        // Write to the update log before replying so any reallocated PTS is reflected in the RPC result.
        updates = await SavePushUpdatesAsync(ownerPeerId, updates, aggregateEvent.DeletedBoxItem.Pts,
            users: [ownerPeerId]);
        var finalPts = UpdateLogEntryFactory.GetMaxPts(ownerPeerId, updates) ?? aggregateEvent.DeletedBoxItem.Pts;

        if (aggregateEvent.IsSelf)
        {
            var r = new TAffectedHistory
            {
                Pts = finalPts,
                PtsCount = aggregateEvent.DeletedBoxItem.PtsCount,
                Offset = aggregateEvent.NextMaxId
            };
            await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo, r);
        }

        await PushUpdatesToPeerAsync(
            new Peer(PeerType.User, ownerPeerId),
            updates,
            excludeAuthKeyId: aggregateEvent.IsSelf ? aggregateEvent.RequestInfo.PermAuthKeyId : null,
            pts: finalPts,
            skipSaveUpdates: true);
    }

    public async Task HandleAsync(IDomainEvent<SignInSaga, SignInSagaId, SignInSuccessSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await HandleLoginSuccessAsync(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.TempAuthKeyId,
            domainEvent.AggregateEvent.PermAuthKeyId, domainEvent.AggregateEvent.UserId);
    }

    private async Task HandleLoginSuccessAsync(RequestInfo requestInfo, long tempAuthKeyId, long permAuthKeyId, long userId)
    {
        //var tempAuthKeyId = domainEvent.AggregateEvent.TempAuthKeyId;
        //var userId = domainEvent.AggregateEvent.UserId;

        try
        {
            await eventBus.PublishAsync(new UserSignInSuccessEvent(
                requestInfo.ReqMsgId,
                tempAuthKeyId,
                permAuthKeyId,
                userId,
                 PasswordState.None));
            await NotifyNewAuthorizationAsync(requestInfo.PermAuthKeyId, userId, requestInfo.DeviceType);

            var user = await userConverterService.GetUserAsync(requestInfo, userId);
            var r = layeredAuthorizationService.GetConverter(requestInfo.Layer)
                .CreateAuthorization(user);
            await _objectMessageSender.SendRpcMessageToClientAsync(requestInfo,
                r,
                requestInfo.AuthKeyId,
                requestInfo.PermAuthKeyId,
                userId);
        }
        catch (Exception ex)
        {
            logger.HandleLoginSuccessFailed(ex, userId, permAuthKeyId);
            // Do not leave the client waiting for a response that never comes
            await SendRpcMessageToClientAsync(requestInfo, RpcErrors.RpcErrors500.AuthRestart.ToRpcError());
        }
    }

    public Task HandleAsync(IDomainEvent<SignInSaga, SignInSagaId, SignUpRequiredSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
            layeredAuthorizationService.GetConverter(domainEvent.AggregateEvent.RequestInfo.Layer)
                .CreateSignUpAuthorization());
    }
    public Task HandleAsync(IDomainEvent<PeerNotifySettingsAggregate, PeerNotifySettingsId, PeerNotifySettingsUpdatedEvent> domainEvent, CancellationToken cancellationToken)
    {
        var r = new TBoolTrue();

        return SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, r);
    }

    public Task HandleAsync(IDomainEvent<PeerNotifySettingsAggregate, PeerNotifySettingsId, PeerNotifySettingsUpdatedEvent2> domainEvent, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        INotifyPeer notifyPeer = aggregateEvent.PeerNotifyType switch
        {
            PeerNotifyType.Broadcasts => new TNotifyBroadcasts(),
            PeerNotifyType.Chats => new TNotifyChats(),
            PeerNotifyType.Users => new TNotifyUsers(),
            PeerNotifyType.ForumTopic => new TNotifyForumTopic
            {
                Peer = aggregateEvent.ToPeerId.ToPeer().ToPeer(),
            },
            PeerNotifyType.Community => new TNotifyCommunity
            {
                CommunityId = aggregateEvent.ToPeerId
            },
            _ => new TNotifyPeer
            {
                Peer = aggregateEvent.ToPeerId.ToPeer().ToPeer()
            }
        };

        var updates = new TUpdates
        {
            Updates =
            [
                new TUpdateNotifySettings
                {
                    Peer = notifyPeer,
                    NotifySettings = aggregateEvent.PeerNotifySettings
                }
            ],
            Chats = [],
            Users = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        return PushUpdatesToPeerAsync(
            aggregateEvent.OwnerUserId.ToUserPeer(),
            updates,
            excludeAuthKeyId: GetExcludeAuthKeyId(aggregateEvent.RequestInfo));
    }

    public Task HandleAsync(IDomainEvent<UserAggregate, UserId, UserGlobalPrivacySettingsChangedEvent> domainEvent, CancellationToken cancellationToken)
    {
        return cacheManager.SetAsync(
            GlobalPrivacySettingsCacheItem.GetCacheKey(domainEvent.AggregateEvent.RequestInfo.UserId),
            new GlobalPrivacySettingsCacheItem(domainEvent.AggregateEvent.GlobalPrivacySettings.ArchiveAndMuteNewNoncontactPeers,
                domainEvent.AggregateEvent.GlobalPrivacySettings.KeepArchivedUnmuted,
                domainEvent.AggregateEvent.GlobalPrivacySettings.KeepArchivedFolders,
                domainEvent.AggregateEvent.GlobalPrivacySettings.HideReadMarks,
                domainEvent.AggregateEvent.GlobalPrivacySettings.NewNoncontactPeersRequirePremium
                )
        );
    }

    public Task HandleAsync(IDomainEvent<PinForwardedChannelMessageSaga, PinForwardedChannelMessageSagaId, PinChannelMessagePtsIncrementedSagaEvent> domainEvent, CancellationToken cancellationToken)
    {
        var updateShort = new TUpdateShort
        {
            Update = new TUpdatePinnedChannelMessages
            {
                ChannelId = domainEvent.AggregateEvent.ChannelId,
                Messages = [domainEvent.AggregateEvent.MessageId],
                Pinned = true,
                Pts = domainEvent.AggregateEvent.Pts,
                PtsCount = 1
            },
            Date = DateTime.UtcNow.ToTimestamp(),
        };

        return PushMessageToPeerAsync(domainEvent.AggregateEvent.ChannelId.ToChannelPeer(), updateShort);
    }

    private async Task NotifyNewAuthorizationAsync(long permAuthKeyId, long userId, DeviceType deviceType)
    {
        var deviceReadModel =
            await queryProcessor.ProcessAsync(new GetDeviceByAuthKeyIdQuery(permAuthKeyId));
        var minDate = DateTime.UtcNow.AddMinutes(-5).ToTimestamp();
        if (deviceReadModel != null && deviceReadModel.DateCreated > minDate)
        {
            var userReadModel = await userAppService.GetAsync(userId);
            var date = DateTimeOffset.FromUnixTimeSeconds(deviceReadModel.DateCreated).DateTime;
            var now = DateTime.UtcNow.ToTimestamp();
            var updateNewAuthorization = new TUpdateNewAuthorization
            {
                Unconfirmed = true,
                Hash = deviceReadModel.Hash,
                Date = deviceReadModel.DateCreated,
                Device = $"{deviceReadModel.LangPack}, {deviceReadModel.AppVersion}, {deviceReadModel.DeviceModel}, {deviceReadModel.SystemVersion}",
                Location = "-"
            };

            var message = $$"""
                            New login. Dear {{userReadModel.FirstName}} {{userReadModel.LastName}}, we detected a login into your account from a new device on {{date:d}} at {{date:HH:mm:ss}} UTC.
                            
                            Device: {{deviceReadModel.LangPack}}, {{deviceReadModel.AppName}}, {{deviceReadModel.DeviceModel}}, {{deviceType}}, {{deviceReadModel.SystemVersion}}
                            Location: -
                            
                            If this wasn't you, you can terminate that session in Settings > Devices (or Privacy & Security > Active Sessions).
                            
                            If you think that somebody logged in to your account against your will, you can enable Two-Step Verification in Privacy and Security settings."
                            """;
            var entities = new List<IMessageEntity>();
            var bold1 = message.CreateMessageEntityBold("New login.");
            var bold2 = message.CreateMessageEntityBold("Settings > Devices");
            var bold3 = message.CreateMessageEntityBold("Privacy & Security > Active Sessions");
            var bold4 = message.CreateMessageEntityBold("Two-Step Verification");

            void AddEntity(IMessageEntity? messageEntity)
            {
                if (messageEntity != null)
                {
                    entities.Add(messageEntity);
                }
            }

            AddEntity(bold1);
            AddEntity(bold2);
            AddEntity(bold3);
            AddEntity(bold4);

            var updateServiceNotification = new TUpdateServiceNotification
            {
                InboxDate = now,
                Type = "NewAuthorization",
                Message = message,
                Media = new TMessageMediaEmpty(),
                Entities = [.. entities]
            };

            var updates = new TUpdates
            {
                Updates = [updateNewAuthorization, updateServiceNotification],
                Chats = [],
                Users = [],
                Date = now,
            };
            await PushUpdatesToPeerAsync(userId.ToUserPeer(), updates, excludeAuthKeyId: permAuthKeyId);
        }
    }
}
