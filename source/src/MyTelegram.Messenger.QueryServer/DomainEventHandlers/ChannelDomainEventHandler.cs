using MyTelegram.Domain.Aggregates.ChatInvite;
using MyTelegram.Messenger.Services.Caching;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class ChannelDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IQueryProcessor queryProcessor,
    IIdGenerator idGenerator,
    IPhotoAppService photoAppService,
    IChannelAppService channelAppService,
    IChatEventCacheHelper chatEventCacheHelper,
    IChatConverterService chatConverterService,
    IChatInviteExportedConverterService chatInviteExportedConverterService,
    IUserConverterService userConverterService,
    IUpdatesConverterService updatesConverterService,
    IUpdateLogWriter updateLogWriter
)
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, DiscussionGroupUpdatedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelTitleEditedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelAboutEditedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelDefaultBannedRightsEditedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, SlowModeChangedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, PreHistoryHiddenChangedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelAdminRightsEditedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelUserNameChangedEvent>,
        ISubscribeAsynchronousTo<ChannelMemberAggregate, ChannelMemberId, ChannelMemberBannedRightsChangedEvent>,
        ISubscribeAsynchronousTo<ChannelMemberAggregate, ChannelMemberId, ChannelMemberLeftEvent>,
        ISubscribeAsynchronousTo<InviteToChannelSaga, InviteToChannelSagaId, InviteToChannelCompletedSagaEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelNoForwardsChangedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelSignatureChangedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelColorUpdatedEvent>,
        ISubscribeAsynchronousTo<ChatInviteAggregate, ChatInviteId, ChatInviteCreatedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelDeletedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelParticipantsHiddenUpdatedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelJoinRequestUpdatedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelJoinToSendUpdatedEvent>,
        ISubscribeAsynchronousTo<JoinChannelAggregate, JoinChannelId, JoinChannelRequestCreatedEvent>,
        ISubscribeAsynchronousTo<ApproveJoinChannelSaga, ApproveJoinChannelSagaId, ApproveJoinChannelCompletedSagaEvent>,
        ISubscribeAsynchronousTo<ImportChatInviteSaga, ImportChatInviteSagaId, ImportChatInviteCompletedSagaEvent>,
        ISubscribeAsynchronousTo<JoinChannelSaga, JoinChannelSagaId, JoinChannelCompletedSagaEvent>,
        ISubscribeAsynchronousTo<EditExportedChatInviteSaga, EditExportedChatInviteSagaId,
            EditExportedChatInviteCompletedSagaEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelCreatorChangedEvent>,
        ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelCreatorTransferedEvent>
{
    public async Task HandleAsync(
        IDomainEvent<ApproveJoinChannelSaga, ApproveJoinChannelSagaId, ApproveJoinChannelCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var channel = await chatConverterService.GetChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId, false, false);
        var updates = new TUpdates
        {
            Updates = [],
            Users = [],
            Chats = [channel],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, updates);

        // After joining a supergroup, a service message will be sent, so there is no need to notify current joiner.
        // After joining a channel, no service message will be sent, so it is necessary to notify the current joiner.
        if (domainEvent.AggregateEvent.Approved && domainEvent.AggregateEvent.Broadcast)
        {
            var channelForJoinedMember = await chatConverterService.GetChannelAsync(
                domainEvent.AggregateEvent.RequestInfo,
                domainEvent.AggregateEvent.ChannelId, false, false);
            var updatesForJoinedMember = new TUpdates
            {
                Updates =
                [
                    new TUpdateChannel
                    {
                        ChannelId = domainEvent.AggregateEvent.ChannelId
                    }
                ],
                Users = [],
                Chats = [channelForJoinedMember],
                Date = DateTime.UtcNow.ToTimestamp()
            };
            await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.UserId.ToUserPeer(), updatesForJoinedMember);
        }

        await NotifyChannelAdminUpdatePendingJoinRequestsAsync(domainEvent.AggregateEvent.ChannelId);
    }

    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelAboutEditedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
            new TBoolTrue());
    }

    public async Task HandleAsync(
        IDomainEvent<ChannelAggregate, ChannelId, ChannelAdminRightsEditedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId);

        var channel = await chatConverterService.GetChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId,
            false,
            false
        );

        var updates = new TUpdates
        {
            Updates = new TVector<IUpdate>(new TUpdateChannel
            {
                ChannelId = domainEvent.AggregateEvent.ChannelId
            }),
            Chats = new TVector<IChat>(channel),
            Users = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        await PushMessageToPeerAsync(domainEvent.AggregateEvent.UserId.ToUserPeer(), updates);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelColorUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var item = await GetChannelAndPhotoAsync(domainEvent.AggregateEvent.ChannelId);
        await NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.ChannelId,
            0,
            item.Item1,
            item.Item2
        );
    }

    public async Task HandleAsync(
        IDomainEvent<ChannelAggregate, ChannelId, ChannelDefaultBannedRightsEditedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelDeletedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var channelForbidden = new TChannelForbidden
        {
            Id = domainEvent.AggregateEvent.ChannelId,
            Broadcast = domainEvent.AggregateEvent.Broadcast,
            Megagroup = domainEvent.AggregateEvent.Megagroup,
            AccessHash = domainEvent.AggregateEvent.AccessHash,
            Title = domainEvent.AggregateEvent.Title
        };

        var updates = new TUpdates
        {
            Updates = [],
            Users = [],
            Chats = new TVector<IChat>(channelForbidden),
            Date = DateTime.UtcNow.ToTimestamp()
        };

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, updates);
        await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.RequestInfo.UserId.ToUserPeer(), updates);

        var updateChannel = new TUpdateChannel
        {
            ChannelId = domainEvent.AggregateEvent.ChannelId
        };

        var updatesChannel = new TUpdates
        {
            Updates = new TVector<IUpdate>(updateChannel),
            Users = [],
            Chats = new TVector<IChat>(channelForbidden)
        };

        await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.ChannelId.ToChannelPeer(), updatesChannel,
            excludeUserId: domainEvent.AggregateEvent.RequestInfo.UserId);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelNoForwardsChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var requestInfo = domainEvent.AggregateEvent.RequestInfo;
        var (channelReadModel, photoReadModel) = await GetChannelAndPhotoAsync(domainEvent.AggregateEvent.ChannelId);
        // The rpc result carries the channel with the new noforwards flag, the other members get updateChannel
        await NotifyUpdateChannelAsync(requestInfo, domainEvent.AggregateEvent.ChannelId,
            channelReadModel: channelReadModel, channelPhotoReadModel: photoReadModel);

        // The other devices of the owner are excluded from the member broadcast above
        var updatesForOwner = updatesConverterService.ToChannelUpdates(requestInfo, channelReadModel, photoReadModel);
        await PushUpdatesToPeerAsync(requestInfo.UserId.ToUserPeer(), updatesForOwner,
            excludeAuthKeyId: requestInfo.PermAuthKeyId, skipSaveUpdates: true);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelSignatureChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var requestInfo = domainEvent.AggregateEvent.RequestInfo;
        var (channelReadModel, photoReadModel) = await GetChannelAndPhotoAsync(domainEvent.AggregateEvent.ChannelId);
        // The rpc result carries the channel with the new signature flags, the other members get updateChannel
        await NotifyUpdateChannelAsync(requestInfo, domainEvent.AggregateEvent.ChannelId,
            channelReadModel: channelReadModel, channelPhotoReadModel: photoReadModel);

        // The other devices of the requester are excluded from the member broadcast above
        var updatesForRequester = updatesConverterService.ToChannelUpdates(requestInfo, channelReadModel, photoReadModel);
        await PushUpdatesToPeerAsync(requestInfo.UserId.ToUserPeer(), updatesForRequester,
            excludeAuthKeyId: requestInfo.PermAuthKeyId, skipSaveUpdates: true);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelTitleEditedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo with { ReqMsgId = 0 },
            domainEvent.AggregateEvent.ChannelId);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelUserNameChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var requestInfo = domainEvent.AggregateEvent.RequestInfo;
        await SendRpcMessageToClientAsync(requestInfo, new TBoolTrue());

        // Members refresh the channel (public link, username) through updateChannel
        var channelId = domainEvent.AggregateEvent.ChannelId;
        var channelReadModel = await channelAppService.GetAsync(channelId);
        // The channel object carries per-user fields (creator, admin_rights), so creator and admins
        // get their own copy; a generic copy would drop their rights on the client
        var adminUserIds = channelReadModel.AdminList.Select(p => p.UserId)
            .Append(channelReadModel.CreatorId)
            .Distinct()
            .ToList();
        foreach (var adminUserId in adminUserIds)
        {
            var channelForAdmin = await chatConverterService.GetChannelAsync(
                RequestInfo.Empty with { UserId = adminUserId }, channelId, false, false);
            await PushUpdatesToPeerAsync(adminUserId.ToUserPeer(), CreateUpdateChannelUpdates(channelId, channelForAdmin));
        }

        var channel = await chatConverterService.GetChannelAsync(RequestInfo.Empty, channelId, false, false);
        await PushUpdatesToPeerAsync(channelId.ToChannelPeer(), CreateUpdateChannelUpdates(channelId, channel),
            excludeUserIds: adminUserIds);
    }

    private static TUpdates CreateUpdateChannelUpdates(long channelId, IChat channel)
    {
        return new TUpdates
        {
            Updates = [new TUpdateChannel { ChannelId = channelId }],
            Users = [],
            Chats = [channel],
            Date = DateTime.UtcNow.ToTimestamp()
        };
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, DiscussionGroupUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
            new TBoolTrue());

        // linked_chat_id of the channel, the new and the old discussion group changed
        await PushUpdateChannelToMembersAsync(domainEvent.AggregateEvent.BroadcastChannelId);
        if (domainEvent.AggregateEvent.GroupChannelId.HasValue)
        {
            await PushUpdateChannelToMembersAsync(domainEvent.AggregateEvent.GroupChannelId.Value);
        }

        if (domainEvent.AggregateEvent.OldGroupChannelId.HasValue &&
            domainEvent.AggregateEvent.OldGroupChannelId != domainEvent.AggregateEvent.GroupChannelId)
        {
            await PushUpdateChannelToMembersAsync(domainEvent.AggregateEvent.OldGroupChannelId.Value);
        }
    }

    private async Task PushUpdateChannelToMembersAsync(long channelId, long? excludeAuthKeyId = null)
    {
        var updates = new TUpdates
        {
            Updates = [new TUpdateChannel { ChannelId = channelId }],
            Users = [],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp(),
            Seq = 0
        };

        // Clients fetch the changed channel after updateChannel
        await PushUpdatesToPeerAsync(channelId.ToChannelPeer(), updates, excludeAuthKeyId);
    }

    public async Task HandleAsync(
        IDomainEvent<ChannelAggregate, ChannelId, PreHistoryHiddenChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, SlowModeChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId);
    }

    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelCreatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        chatEventCacheHelper.Add(domainEvent.AggregateEvent);
        return Task.CompletedTask;
    }
    
    public Task HandleAsync(
        IDomainEvent<ChannelAggregate, ChannelId, ChannelParticipantsHiddenUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.ChannelId);
    }

    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelJoinRequestUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.ChannelId);
    }

    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelJoinToSendUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return NotifyUpdateChannelAsync(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.ChannelId);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelCreatorChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var channel = await chatConverterService.GetChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId, false, false);
        var updates = new TUpdates
        {
            Updates =
            [
                new TUpdateChannel
                {
                    ChannelId = domainEvent.AggregateEvent.ChannelId
                }
            ],
            Users = [],
            Chats = [channel],
            Date = DateTime.UtcNow.ToTimestamp()
        };

        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, updates);
        var channelForNewCreator = await chatConverterService.GetChannelAsync(
            RequestInfo.Empty with { UserId = domainEvent.AggregateEvent.NewCreatorId },
            domainEvent.AggregateEvent.ChannelId, false, false);
        var updatesForNewCreator = new TUpdates
        {
            Updates =
            [
                new TUpdateChannel
                {
                    ChannelId = domainEvent.AggregateEvent.ChannelId
                }
            ],
            Users = [],
            Chats = [channelForNewCreator],
            Date = DateTime.UtcNow.ToTimestamp()
        };
        await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.NewCreatorId.ToUserPeer(), updatesForNewCreator);
    }

    public async Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelCreatorTransferedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var newCreatorId = domainEvent.AggregateEvent.NewCreatorId;
        var channelForNewCreator = await chatConverterService.GetChannelAsync(
            RequestInfo.Empty with { UserId = newCreatorId },
            domainEvent.AggregateEvent.ChannelId, false, false);
        var updatesForNewCreator = new TUpdates
        {
            Updates =
            [
                new TUpdateChannel
                {
                    ChannelId = domainEvent.AggregateEvent.ChannelId
                }
            ],
            Users = [],
            Chats = [channelForNewCreator],
            Date = DateTime.UtcNow.ToTimestamp()
        };
        await PushUpdatesToPeerAsync(newCreatorId.ToUserPeer(), updatesForNewCreator);
    }

    public async Task HandleAsync(
        IDomainEvent<ChannelMemberAggregate, ChannelMemberId, ChannelMemberBannedRightsChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var channel = await chatConverterService.GetChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId, false, false);
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, new TUpdates
        {
            Chats = [channel],
            Users = [],
            Updates = [],
            Date = DateTime.UtcNow.ToTimestamp()
        });

        var channelForMember = await chatConverterService.GetChannelAsync(
            RequestInfo.Empty with { UserId = domainEvent.AggregateEvent.MemberUserId },
            domainEvent.AggregateEvent.ChannelId,
            false,
            false);
        if (channelForMember is TChannel layeredChannel)
        {
            layeredChannel.BannedRights = domainEvent.AggregateEvent.BannedRights.ToChatBannedRights();
            layeredChannel.AdminRights = null;
        }

        await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.MemberUserId.ToUserPeer(), new TUpdates
        {
            Chats = [channelForMember],
            Users = [],
            Updates = [new TUpdateChannel { ChannelId = domainEvent.AggregateEvent.ChannelId }],
            Date = DateTime.UtcNow.ToTimestamp()
        });
    }

    public async Task HandleAsync(
        IDomainEvent<ChannelMemberAggregate, ChannelMemberId, ChannelMemberLeftEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var channel = await chatConverterService.GetChannelAsync(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.ChannelId,
            false,
            true
        );

        var updates = new TUpdates
        {
            Updates =
            [
                new TUpdateChannel
                {
                    ChannelId = domainEvent.AggregateEvent.ChannelId
                }
            ],
            Users = [],
            Chats = [channel]
        };
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, updates);
        await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.RequestInfo.UserId.ToUserPeer(), updates,
            domainEvent.AggregateEvent.RequestInfo.PermAuthKeyId);
    }

    public Task HandleAsync(IDomainEvent<ChatInviteAggregate, ChatInviteId, ChatInviteCreatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var exportedChatInvite = chatInviteExportedConverterService
            .ToExportedChatInvite(domainEvent.AggregateEvent);
        return SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, exportedChatInvite);
    }

    public async Task HandleAsync(IDomainEvent<ChatInviteAggregate, ChatInviteId, ChatInviteImportedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        if (domainEvent.AggregateEvent.ChatInviteRequestState == ChatInviteRequestState.WaitingForApproval)
        {
            var rpcError = new TRpcError
            {
                ErrorCode = RpcErrors.RpcErrors400.InviteRequestSent.ErrorCode,
                ErrorMessage = RpcErrors.RpcErrors400.InviteRequestSent.Message
            };

            await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, rpcError);
        }
    }

    public Task HandleAsync(
        IDomainEvent<EditExportedChatInviteSaga, EditExportedChatInviteSagaId, EditExportedChatInviteCompletedSagaEvent>
            domainEvent, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent.ChatInviteEditedEvent;
        var requestInfo = domainEvent.AggregateEvent.ChatInviteEditedEvent.RequestInfo;
        if (aggregateEvent is { Permanent: true, Revoked: true })
        {
            var invite = chatInviteExportedConverterService
                .ToExportedChatInvite(domainEvent.AggregateEvent.ChatInviteEditedEvent,
                    domainEvent.AggregateEvent.ChatInviteEditedEvent.Hash);
            var newInvite = chatInviteExportedConverterService
                .ToExportedChatInvite(domainEvent.AggregateEvent.ChatInviteEditedEvent,
                    domainEvent.AggregateEvent.ChatInviteEditedEvent.NewHash!);
            newInvite.Revoked = false;

            var exportedChatInvite = new TExportedChatInviteReplaced
            {
                Invite = invite,
                NewInvite = newInvite,
                Users = []
            };

            return SendRpcMessageToClientAsync(requestInfo, exportedChatInvite);
        }
        else
        {
            var invite = chatInviteExportedConverterService
                .ToExportedChatInvite(aggregateEvent, aggregateEvent.Hash);

            var exportedChatInvite = new TExportedChatInvite
            {
                Invite = invite,
                Users = []
            };

            return SendRpcMessageToClientAsync(requestInfo, exportedChatInvite);
        }
    }

    public async Task HandleAsync(
        IDomainEvent<ImportChatInviteSaga, ImportChatInviteSagaId, ImportChatInviteCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        if (domainEvent.AggregateEvent.Broadcast)
        {
            var channel = await chatConverterService.GetChannelAsync(domainEvent.AggregateEvent.RequestInfo,
                domainEvent.AggregateEvent.ChannelId, false, false);
            var updates = new TUpdates
            {
                Updates = [],
                Users = [],
                Chats = [channel],
                Date = DateTime.UtcNow.ToTimestamp()
            };
            var result = new TChatInviteJoinResultOk
            {
                Updates = updates
            };

            await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, result);
        }
    }

    public async Task HandleAsync(
        IDomainEvent<InviteToChannelSaga, InviteToChannelSagaId, InviteToChannelCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        // When domainEvent.AggregateEvent.Broadcast==false, a service message will be sent
        if (domainEvent.AggregateEvent.Broadcast || domainEvent.AggregateEvent.HasLink)
        {
            var item = await GetChannelAndPhotoAsync(domainEvent.AggregateEvent.ChannelId);

            if (domainEvent.AggregateEvent.Broadcast)
            {
                var channel = chatConverterService.ToChannel(domainEvent.AggregateEvent.RequestInfo,
                    item.Item1,
                    item.Item2,
                    null,
                    false
                );
                var date = DateTime.UtcNow.ToTimestamp();
                var invitedUsers = new TInvitedUsers
                {
                    Updates = new TUpdates
                    {
                        Updates = [],
                        Users = [],
                        Chats = [channel],
                        Date = date
                    },
                    MissingInvitees = []
                };
                await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, invitedUsers);
            }

            var inviteToChannelDefaultPts = 1;
            foreach (var userId in domainEvent.AggregateEvent.MemberUserIds)
            {
                await NotifyUpdateChannelAsync(
                    domainEvent.AggregateEvent.RequestInfo with { ReqMsgId = 0 },
                    domainEvent.AggregateEvent.ChannelId,
                    userId,
                    item.Item1,
                    item.Item2,
                    inviteToChannelDefaultPts
                );
            }
        }
    }

    public async Task HandleAsync(
        IDomainEvent<JoinChannelAggregate, JoinChannelId, JoinChannelRequestCreatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo,
            RpcErrors.RpcErrors400.InviteRequestSent.ToRpcError());
        var channelId = domainEvent.AggregateEvent.ChannelId;
        await NotifyChannelAdminUpdatePendingJoinRequestsAsync(channelId);
    }

    public async Task HandleAsync(
        IDomainEvent<JoinChannelSaga, JoinChannelSagaId, JoinChannelCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        if (domainEvent.AggregateEvent.Broadcast)
        {
            var channel = await chatConverterService.GetChannelAsync(domainEvent.AggregateEvent.RequestInfo,
                domainEvent.AggregateEvent.ChannelId, false, false);
            var updates = new TUpdates
            {
                Updates =
                [
                    new TUpdateChannel
                    {
                        ChannelId = domainEvent.AggregateEvent.ChannelId
                    }
                ],
                Users = [],
                Chats = [channel],
                Date = DateTime.UtcNow.ToTimestamp()
            };

            // channels.joinChannel returns messages.ChatInviteJoinResult in the latest layer;
            // a bare Updates object fails to parse on the client and the join button stays visible
            var joinResult = new TChatInviteJoinResultOk
            {
                Updates = updates
            };

            await SendRpcMessageToClientAsync(domainEvent.AggregateEvent.RequestInfo, joinResult);
            await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.RequestInfo.UserId.ToUserPeer(), updates,
                excludeAuthKeyId: domainEvent.AggregateEvent.RequestInfo.PermAuthKeyId);
        }
    }

    private async Task<(IChannelReadModel, IPhotoReadModel?)> GetChannelAndPhotoAsync(long channelId)
    {
        var channelReadModel = await channelAppService.GetAsync(channelId);
        var photoReadModel = channelReadModel.PhotoId.HasValue
            ? await photoAppService.GetAsync(channelReadModel.PhotoId.Value)
            : null;

        return (channelReadModel, photoReadModel);
    }

    private async Task NotifyUpdateChannelAsync(RequestInfo requestInfo,
        long channelId,
        long memberUserId = 0,
        IChannelReadModel? channelReadModel = null,
        IPhotoReadModel? channelPhotoReadModel = null,
        int pts = 0
    )
    {
        if (channelReadModel == null)
        {
            var item = await GetChannelAndPhotoAsync(channelId);
            channelReadModel = item.Item1;
            channelPhotoReadModel = item.Item2;
        }

        var updates = updatesConverterService.ToChannelUpdates(requestInfo, channelReadModel, channelPhotoReadModel);
        var updatesForMember = updatesConverterService.ToChannelUpdates(
            RequestInfo.Empty with { UserId = memberUserId }, channelReadModel, channelPhotoReadModel);

        await SendRpcMessageToClientAsync(requestInfo, updates);
        if (memberUserId != 0)
        {
            await PushUpdatesToPeerAsync(new Peer(PeerType.Channel, channelId),
                updatesForMember,
                onlySendToUserId: memberUserId,
                pts: pts);
        }
        else
        {
            await PushUpdatesToPeerAsync(new Peer(PeerType.Channel, channelId),
                updatesForMember,
                excludeUserId: requestInfo.UserId
            );
        }
    }

    private async Task NotifyChannelAdminUpdatePendingJoinRequestsAsync(long channelId)
    {
        var pendingRequestsCount =
            await queryProcessor.ProcessAsync(new GetPendingRequestsCountQuery(channelId));
        var recentRequesters =
            await queryProcessor.ProcessAsync(
                new GetRecentRequestUserIdListQuery(channelId, 5));
        var channelReadModel = await channelAppService.GetAsync(channelId);
        var updatePendingJoinRequests = new TUpdatePendingJoinRequests
        {
            Peer = channelId.ToChannelPeer().ToPeer(),
            RecentRequesters = [.. recentRequesters],
            RequestsPending = pendingRequestsCount
        };
        var users = await userConverterService.GetUserListAsync(RequestInfo.Empty, [.. recentRequesters]);

        var updates = new TUpdates
        {
            Updates = [updatePendingJoinRequests],
            Users = [.. users],
            Chats = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };
        foreach (var chatAdmin in channelReadModel.AdminList)
        {
            if (chatAdmin.AdminRights.InviteUsers)
            {
                await PushUpdatesToPeerAsync(chatAdmin.UserId.ToUserPeer(), updates);
            }
        }
    }
}