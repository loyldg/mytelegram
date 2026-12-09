using MyTelegram.Messenger.QueryServer.Services;
using MyTelegram.Messenger.Services.Caching;
using MyTelegram.Messenger.Services.Impl;
using MyTelegram.Messenger.Services.Interfaces;
using MyTelegram.Schema.Payments;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public partial class MessageDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IChatEventCacheHelper chatEventCacheHelper,
    ILogger<MessageDomainEventHandler> logger,
    IQueryProcessor queryProcessor,
    IUpdatesConverterService updatesConverterService,
    IMessageConverterService messageConverterService,
    IUserConverterService userConverterService,
    IChatConverterService chatConverterService,
    IChannelAppService channelAppService,
    IPollAppService pollAppService,
    ISendMessageConverterService sendMessageConverterService,
    IEditMessageConverterService editMessageConverterService,
    IInviteToChannelConverterService inviteToChannelConverterService,
    IJoinChannelConverterService joinChannelConverterService,
    IPhotoAppService photoAppService,
    IUpdateLogWriter updateLogWriter
    )
    : DomainEventHandlerBase(objectMessageSender,
            commandBus,
            idGenerator,
            updateLogWriter),
        ISubscribeAsynchronousTo<EditMessageSaga, EditMessageSagaId, OutboxMessageEditCompletedSagaEvent>,
        ISubscribeAsynchronousTo<EditMessageSaga, EditMessageSagaId, InboxMessageEditCompletedSagaEvent>,
        ISubscribeAsynchronousTo<MessageAggregate, MessageId, ChannelMessagePinnedEvent>,
        ISubscribeAsynchronousTo<MessageAggregate, MessageId, MessageReplyUpdatedEvent>,
        ISubscribeAsynchronousTo<SendMessageSaga, SendMessageSagaId, SendOutboxMessageCompletedSagaEvent>,
        ISubscribeAsynchronousTo<SendMessageSaga, SendMessageSagaId, ReceiveInboxMessageCompletedSagaEvent>
{
    public async Task HandleAsync(
        IDomainEvent<EditMessageSaga, EditMessageSagaId, InboxMessageEditCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var toPeer = domainEvent.AggregateEvent.NewMessageItem.OwnerPeer;
        var updates = editMessageConverterService.ToEditMessageUpdates(domainEvent.AggregateEvent);

        await PushUpdatesToPeerAsync(toPeer,
            updates,
            pts: domainEvent.AggregateEvent.NewMessageItem.Pts,
            updatesType: UpdatesType.Updates
        );
    }

    public async Task HandleAsync(
        IDomainEvent<EditMessageSaga, EditMessageSagaId, OutboxMessageEditCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var item = aggregateEvent.NewMessageItem;

        if (item.ToPeer.PeerType == PeerType.Channel)
        {
            await HandleEditChannelMessageAsync(aggregateEvent);
            return;
        }

        var ownerUserId = item.OwnerPeer.PeerId;
        var updates = editMessageConverterService.ToEditMessageUpdates(ownerUserId, aggregateEvent);

        // Written to the update log of the owner before the reply, so the requesting device gets the same pts and seq
        // as the other devices
        var savedUpdates = await SavePushUpdatesAsync(ownerUserId, updates, item.Pts, users: [ownerUserId]);
        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo,
            savedUpdates,
            item.SenderPeer.PeerId,
            item.Pts,
            item.ToPeer.PeerType
        );
        await PushUpdatesToPeerAsync(ownerUserId.ToUserPeer(),
            savedUpdates,
            ownerUserId == aggregateEvent.RequestInfo.UserId ? aggregateEvent.RequestInfo.PermAuthKeyId : null,
            pts: item.Pts,
            skipSaveUpdates: true);
    }
    private async Task HandleEditChannelMessageAsync(OutboxMessageEditCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.NewMessageItem;
        var requestInfo = aggregateEvent.RequestInfo;
        var channelPeer = item.ToPeer;
        // Background edits (rank changes, the discussion group copies of channel posts) have no request to reply to
        var hasRequest = requestInfo.ReqMsgId != 0 && !requestInfo.IsSubRequest && requestInfo.UserId > 0;
        var editorUserId = hasRequest ? requestInfo.UserId : 0;

        var channelReadModel = await channelAppService.GetAsync(channelPeer.PeerId);
        var photoReadModel = await photoAppService.GetAsync(channelReadModel?.PhotoId);
        var memberRequestInfo = RequestInfo.Empty with { UserId = -1 };
        var memberUpdates = editMessageConverterService.ToEditMessageUpdates(-1, aggregateEvent);
        SetChannelInfo(memberRequestInfo, memberUpdates, channelReadModel, photoReadModel);
        memberUpdates = await SavePushUpdatesAsync(channelPeer.PeerId, memberUpdates, item.Pts,
            chats: [channelPeer.PeerId], messageId: item.MessageId);
        var finalPts = UpdateLogEntryFactory.GetMaxPts(channelPeer.PeerId, memberUpdates) ?? item.Pts;
        var ptsDelta = finalPts - item.Pts;

        if (hasRequest)
        {
            // The author and the admins who can edit the message see its paid media
            var selfUpdates = editMessageConverterService.ToEditMessageUpdates(editorUserId, aggregateEvent);
            if (ptsDelta != 0)
            {
                UpdateLogEntryFactory.ShiftUpdatesPts(selfUpdates, ptsDelta);
            }
            SetChannelInfo(requestInfo, selfUpdates, channelReadModel, photoReadModel);
            if (!item.Post && item.SenderUserId > 0 && selfUpdates is TUpdates selfTUpdates)
            {
                selfTUpdates.Users.Add(await userConverterService.GetUserAsync(requestInfo, item.SenderUserId));
            }

            await SendRpcMessageToClientAsync(requestInfo, selfUpdates, editorUserId, finalPts, PeerType.Channel);
            await PushUpdatesToPeerAsync(editorUserId.ToUserPeer(), selfUpdates, requestInfo.PermAuthKeyId,
                pts: finalPts, skipSaveUpdates: true);
        }

        List<long> buyerUserIds = [];

        var excludeUserIds = editorUserId > 0 ? buyerUserIds.Append(editorUserId).ToList() : buyerUserIds;
        if (channelReadModel != null)
        {
            excludeUserIds = [.. excludeUserIds];
        }

        await PushUpdatesToPeerAsync(channelPeer, memberUpdates, pts: finalPts, skipSaveUpdates: true,
            excludeUserIds: excludeUserIds.Count > 0 ? excludeUserIds : null);

        if (buyerUserIds.Count == 0)
        {
            return;
        }

        var unlockedUpdates = editMessageConverterService.ToEditMessageUpdates(-1, aggregateEvent);
        if (ptsDelta != 0)
        {
            UpdateLogEntryFactory.ShiftUpdatesPts(unlockedUpdates, ptsDelta);
        }
        SetChannelInfo(memberRequestInfo, unlockedUpdates, channelReadModel, photoReadModel);
        foreach (var buyerUserId in buyerUserIds)
        {
            await PushUpdatesToPeerAsync(buyerUserId.ToUserPeer(), unlockedUpdates, pts: finalPts,
                skipSaveUpdates: true);
        }
    }

    public Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, ChannelMessagePinnedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public async Task HandleAsync(IDomainEvent<MessageAggregate, MessageId, MessageReplyUpdatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var messageReadModel = await queryProcessor.ProcessAsync(new GetMessageByIdQuery(MessageId
                .Create(domainEvent.AggregateEvent.OwnerChannelId, domainEvent.AggregateEvent.MessageId).Value),
            cancellationToken);

        if (messageReadModel != null)
        {
            //var message = messageLayeredService.Converter.ToMessage(messageReadModel, null, null, 0);

            var message = messageConverterService.ToMessage(messageReadModel.SenderUserId, messageReadModel);
            if (message is TMessage tMessage)
            {
                tMessage.EditDate = DateTime.UtcNow.ToTimestamp();
                tMessage.EditHide = true;
            }

            var update = new TUpdateEditChannelMessage
            {
                Message = message,
                Pts = domainEvent.AggregateEvent.Pts,
                PtsCount = 1
            };
            var updates = new TUpdates
            {
                Updates = new TVector<IUpdate>(update),
                Users = [],
                Chats = [],
                Date = DateTime.UtcNow.ToTimestamp()
            };

            await PushUpdatesToPeerAsync(domainEvent.AggregateEvent.OwnerChannelId.ToChannelPeer(), updates);
        }
    }

    private Task<TUser> GetUserAsync(IRequestWithAccessHashKeyId request, long userId/*, long selfUserId*/)
    {
        return userConverterService.GetUserAsync(request, userId);
        //var userReadModel = await userAppService.GetAsync(userId);
        //var photos = await photoAppService.GetPhotosAsync(userReadModel);
        //var privacyList = await privacyAppService.GetPrivacyListAsync(userId);
        //return userLayeredService.Converter.ToUser(selfUserId, userReadModel!, photos, privacies: privacyList);
    }

    private async Task HandleCreateChannelAsync(SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        if (chatEventCacheHelper.TryRemoveChannelCreatedEvent(item.ToPeer.PeerId,
                out var eventData))
        {
            var channelId = eventData.ChannelId;
            //var updates = updatesLayeredService.GetConverter(aggregateEvent.RequestInfo.Layer)
            //    .ToCreateChannelUpdates(eventData, aggregateEvent);
            var updates = await updatesConverterService.ToCreateChannelUpdatesAsync(eventData, aggregateEvent, true);
            var updatesForSelfOtherDevices = await updatesConverterService.ToCreateChannelUpdatesAsync(eventData, aggregateEvent, true);
            IObject rpcData = updates;

            if (item.MessageSubType == MessageSubType.AutoCreateChannelFromChat)
            {
                var invitedUsers = new TInvitedUsers
                {
                    Updates = updates,
                    MissingInvitees = []
                };

                rpcData = invitedUsers;
            }

            await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo,
                rpcData,
                item.SenderPeer.PeerId
            );

            await PushUpdatesToChannelSingleMemberAsync(channelId, item.SenderPeer,
                updatesForSelfOtherDevices,
                aggregateEvent.RequestInfo.AuthKeyId,
                pts: item.Pts
            );
        }
        else
        {
            logger.CachedChannelInfoNotFound(item.ToPeer.PeerId);
        }
    }

    private async Task HandleForwardMessageAsync(ReceiveInboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;

        var updates = updatesConverterService.ToInboxForwardMessageUpdates(aggregateEvent);
        var fromIds = aggregateEvent.MessageItems.Select(p => p.FwdHeader?.FromId).OfType<Peer>().Distinct();
        foreach (var fromId in fromIds)
        {
            switch (fromId.PeerType)
            {
                case PeerType.Channel:
                    if (updates is TUpdates tUpdates)
                    {
                        var channel = await chatConverterService.GetChannelAsync(RequestInfo.Empty, fromId.PeerId, true, null);
                        tUpdates.Chats.Add(channel);
                    }
                    break;
                case PeerType.User:
                    if (updates is TUpdates tUpdates2)
                    {
                        var user = await userConverterService.GetUserAsync(RequestInfo.Empty, fromId.PeerId, false, false);
                        tUpdates2.Users.Add(user);
                    }
                    break;
            }
        }

        await PushUpdatesToPeerAsync(item.OwnerPeer,
            updates,
            pts: item.Pts);
    }

    private async Task HandleInviteToChannelAsync(SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        var invitedUsers = inviteToChannelConverterService.ToInvitedUsers(aggregateEvent);
        invitedUsers.MissingInvitees = [];
        var invitedUserIds = new List<long>();
        if (item.MessageAction is TMessageActionChatAddUser messageActionChatAddUser)
        {
            invitedUserIds = messageActionChatAddUser.Users.ToList();
            invitedUserIds.Add(item.SenderUserId);
        }

        await UpdateChannelAndUserAsync(aggregateEvent.RequestInfo, invitedUsers.Updates, item.ToPeer.PeerId, invitedUserIds, layer: aggregateEvent.RequestInfo.Layer);
        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo,
            invitedUsers,
            item.SenderPeer.PeerId);
        var updatesForSelfOtherDevices = inviteToChannelConverterService.ToInviteToChannelUpdates(aggregateEvent);
        await UpdateChannelAndUserAsync(aggregateEvent.RequestInfo, updatesForSelfOtherDevices, item.ToPeer.PeerId, invitedUserIds, layer: aggregateEvent.RequestInfo.Layer);

        await PushUpdatesToPeerAsync(item.SenderPeer, updatesForSelfOtherDevices,
            excludeAuthKeyId: aggregateEvent.RequestInfo.PermAuthKeyId, skipSaveUpdates: true);


        var updatesForChannelMember = inviteToChannelConverterService.ToInviteToChannelUpdates(aggregateEvent);
        await UpdateChannelAndUserAsync(RequestInfo.Empty with { UserId = -1 }, updatesForChannelMember, item.ToPeer.PeerId, invitedUserIds);

        foreach (var userId in invitedUserIds)
        {
            if (userId == aggregateEvent.RequestInfo.UserId)
            {
                continue;
            }

            await PushUpdatesToChannelSingleMemberAsync(item.ToPeer.PeerId, userId.ToUserPeer(),
                updatesForChannelMember);
        }
        if (item.Post)
        {
            return;
        }
        await PushMessageToPeerAsync(item.ToPeer, updatesForChannelMember, excludeUserId: aggregateEvent.RequestInfo.UserId);
    }

    private async Task HandleReceiveMessageAsync(ReceiveInboxMessageCompletedSagaEvent aggregateEvent)
    {
        var updates = sendMessageConverterService.ToUpdates(aggregateEvent);
        if (updates is TUpdates tUpdates)
        {
            var userIds = new List<long>
            {
                aggregateEvent.MessageItem.SenderUserId
            };

            var users = await userConverterService.GetUserListAsync(RequestInfo.Empty with
            {
                UserId = aggregateEvent.MessageItem.OwnerPeer.PeerId
            }, userIds, true, false);
            tUpdates.Users.AddRange(users);
        }
        var item = aggregateEvent.MessageItems.Last();
        await PushUpdatesToPeerAsync(item.OwnerPeer,
            updates,
            pts: item.Pts,
            senderUserId: item.SenderPeer.PeerId
        );
    }

    private Task HandleReceiveMessageCompletedAsync(ReceiveInboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        return item.MessageSubType switch
        {
            MessageSubType.UpdatePinnedMessage => HandleUpdatePinnedMessageAsync(aggregateEvent),
            MessageSubType.ForwardMessage => HandleForwardMessageAsync(aggregateEvent),
            _ => HandleReceiveMessageAsync(aggregateEvent)
        };
    }

    private async Task HandleSendMessageAsync(SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var diff = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - aggregateEvent.RequestInfo.Date;
        //Console.WriteLine($"Reply rpc result:{aggregateEvent.RequestInfo}");
        logger.OutboxMessageSent(diff, aggregateEvent.RequestInfo.UserId, aggregateEvent.MessageItem.ToPeer.PeerId, aggregateEvent.RequestInfo.ReqMsgId, aggregateEvent.RequestInfo.InvokeAfterMsgId);

        var item = aggregateEvent.MessageItem;
        if (item.ToPeer.PeerType == PeerType.Channel)
        {
            await HandleSendMessageToChannelAsync(aggregateEvent);
            return;
        }


        var selfUpdates = sendMessageConverterService.ToUpdates(aggregateEvent);
        var selfOtherDeviceUpdates = sendMessageConverterService.ToSelfOtherDeviceUpdates(aggregateEvent);

        var updatesType = UpdatesType.Updates;
        if (item.MessageSubType == MessageSubType.Normal ||
            item.MessageSubType == MessageSubType.ForwardMessage)
        {
            updatesType = UpdatesType.NewMessages;
        }

        // Save the full selfOtherDeviceUpdates snapshot before replying so that:
        // 1. ReqMsgId == 0 / PhoneCall does not overwrite the log with a snapshot-less TUpdateShortSentMessage or push twice;
        // 2. Any reallocated pts or allocated seq is reflected in the RPC result returned to the requesting device.
        selfOtherDeviceUpdates = await SavePushUpdatesAsync(
            item.SenderPeer.PeerId,
            selfOtherDeviceUpdates,
            item.Pts,
            users: [item.SenderPeer.PeerId, item.ToPeer.PeerId],
            updatesType: updatesType
        );
        var finalPts = UpdateLogEntryFactory.SyncPtsAndSeq(selfUpdates, selfOtherDeviceUpdates, item.SenderPeer.PeerId, item.Pts);

        // when reqMsgId==0?
        // forward message/bot message
        if (aggregateEvent.RequestInfo.ReqMsgId == 0)
        {
            await PushUpdatesToPeerAsync(item.SenderPeer,
                selfOtherDeviceUpdates,
                pts: finalPts,
                updatesType: updatesType,
                skipSaveUpdates: true
            );
        }
        else
        {
            await ReplyRpcResultToSenderAsync(aggregateEvent.RequestInfo,
                item.SenderPeer,
                selfUpdates,
                item.SenderPeer.PeerId,
                finalPts
            );

            long? excludeAuthKeyId = item.SenderPeer.PeerId == aggregateEvent.RequestInfo.UserId
                ? aggregateEvent.RequestInfo.AuthKeyId
                : null;

            await PushUpdatesToPeerAsync(item.SenderPeer,
                selfOtherDeviceUpdates,
                excludeAuthKeyId,
                pts: finalPts,
                updatesType: updatesType,
                skipSaveUpdates: true
            );
        }
    }
    private void SetChannelInfo(
        //long selfUserId, 
        IRequestWithAccessHashKeyId request,
        IUpdates updates,
        IChannelReadModel? channelReadModel,
        IPhotoReadModel? photoReadModel)
    {
        if (channelReadModel == null)
        {
            return;
        }

        if (updates is TUpdates tUpdates)
        {
            if (tUpdates.Chats.All(p => p.Id != channelReadModel.ChannelId))
            {
                var channel =
                    chatConverterService.ToChannel(request, channelReadModel, photoReadModel, null, false);
                tUpdates.Chats.Add(channel);
            }
        }
    }

    /// <summary>
    /// Adds the users and channels of the forward headers of all messages except the last one, which is added by the caller.
    /// </summary>
    private async Task AddOtherForwardedFromPeersAsync(SendOutboxMessageCompletedSagaEvent aggregateEvent,
        IUpdates[] senderUpdatesList, IUpdates channelMemberUpdates)
    {
        var memberRequestInfo = RequestInfo.Empty with { UserId = -1 };
        var lastFromId = aggregateEvent.MessageItem.FwdHeader?.FromId;
        var fromIds = aggregateEvent.MessageItems
            .Select(p => p.FwdHeader?.FromId)
            .OfType<Peer>()
            .Distinct()
            .Where(p => p != lastFromId)
            .ToList();
        foreach (var fromId in fromIds)
        {
            switch (fromId.PeerType)
            {
                case PeerType.User:
                    // The forwarded user is added to the updates of the sender like the user of the last message
                    var user = await userConverterService.GetUserAsync(aggregateEvent.RequestInfo, fromId.PeerId, false, false);
                    foreach (var updates in senderUpdatesList)
                    {
                        if (updates is TUpdates tUpdates && tUpdates.Users.All(p => p.Id != fromId.PeerId))
                        {
                            tUpdates.Users.Add(user);
                        }
                    }
                    break;
                case PeerType.Channel:
                    var channelReadModel = await channelAppService.GetAsync(fromId.PeerId);
                    var photoReadModel = await photoAppService.GetAsync(channelReadModel?.PhotoId);
                    foreach (var updates in senderUpdatesList)
                    {
                        SetChannelInfo(aggregateEvent.RequestInfo, updates, channelReadModel, photoReadModel);
                    }

                    SetChannelInfo(memberRequestInfo, channelMemberUpdates, channelReadModel, photoReadModel);
                    break;
            }
        }
    }

    private async Task<IUpdate?> GetUpdatePollAsync(MessageItem item)
    {
        if (item.MessageActionType == MessageActionType.PollAnswerAdded ||
            item.MessageActionType == MessageActionType.PollAnswerRemoved)
        {
            if (item.InputReplyTo is TInputReplyToMessage inputReplyToMessage)
            {
                return await pollAppService.GetUpdateMessagePollAsync(item.OwnerPeer.PeerId, item.ToPeer.PeerId,
                    inputReplyToMessage.ReplyToMsgId);
            }
        }

        return null;
    }

    private void AddUpdatePollMessageToUpdates(IUpdates updates, IUpdate? updateMessagePoll)
    {
        if (updateMessagePoll == null)
        {
            return;
        }

        if (updates is TUpdates tUpdates)
        {
            tUpdates.Updates.Insert(0, updateMessagePoll);
        }
    }

    private async Task HandleSendMessageToChannelAsync(SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        var selfUpdates = sendMessageConverterService.ToUpdates(aggregateEvent);
        var selfOtherDeviceUpdates = sendMessageConverterService.ToSelfOtherDeviceUpdates(aggregateEvent);

        //var channelUpdates = updatesConverterService.ToChannelMessageUpdates(aggregateEvent.RequestInfo.UserId, aggregateEvent, aggregateEvent.RequestInfo.Layer);
        var channelAdminUpdates = updatesConverterService.ToChannelMessageUpdates(-1, aggregateEvent);
        var channelMemberUpdates = updatesConverterService.ToChannelMessageUpdates(-1, aggregateEvent);
        var channelReadModel = await channelAppService.GetAsync(item.ToPeer.PeerId);
        IChannelReadModel? sendAsReadModel = null;
        IChannelReadModel? forwardFromChannelReadModel = null;
        IChannelReadModel? communityChannelReadModel = null;

        IPhotoReadModel? sendAsPhotoReadModel = null;
        IPhotoReadModel? forwardFromChannelPhotoReadModel = null;
        IPhotoReadModel? communityChannelPhotoReadModel = null;

        if (item.SendAs?.PeerType == PeerType.Channel)
        {
            sendAsReadModel = await channelAppService.GetAsync(item.SendAs.PeerId);
            sendAsPhotoReadModel = await photoAppService.GetAsync(sendAsReadModel?.PhotoId);
        }

        if (item.FwdHeader?.FromId?.PeerType == PeerType.Channel)
        {
            forwardFromChannelReadModel = await channelAppService.GetAsync(item.FwdHeader.FromId.PeerId);
            forwardFromChannelPhotoReadModel = await photoAppService.GetAsync(forwardFromChannelReadModel.PhotoId);
        }

        if (item.MessageAction is TMessageActionChangeCommunity { CommunityId: > 0 } messageActionChangeCommunity)
        {
            communityChannelReadModel =
                await channelAppService.GetAsync(messageActionChangeCommunity.CommunityId.Value, false);
            communityChannelPhotoReadModel = await photoAppService.GetAsync(communityChannelReadModel?.PhotoId);
        }

        var photoReadModel = await photoAppService.GetAsync(channelReadModel.PhotoId);

        SetChannelInfo(aggregateEvent.RequestInfo, selfUpdates, channelReadModel, photoReadModel);
        SetChannelInfo(aggregateEvent.RequestInfo, selfUpdates, sendAsReadModel, sendAsPhotoReadModel);
        SetChannelInfo(aggregateEvent.RequestInfo, selfUpdates, forwardFromChannelReadModel, forwardFromChannelPhotoReadModel);
        SetChannelInfo(aggregateEvent.RequestInfo, selfUpdates, communityChannelReadModel, communityChannelPhotoReadModel);

        SetChannelInfo(aggregateEvent.RequestInfo, selfOtherDeviceUpdates, channelReadModel, photoReadModel);
        SetChannelInfo(aggregateEvent.RequestInfo, selfOtherDeviceUpdates, sendAsReadModel, sendAsPhotoReadModel);
        SetChannelInfo(aggregateEvent.RequestInfo, selfOtherDeviceUpdates, forwardFromChannelReadModel, forwardFromChannelPhotoReadModel);
        SetChannelInfo(aggregateEvent.RequestInfo, selfOtherDeviceUpdates, communityChannelReadModel, communityChannelPhotoReadModel);

        SetChannelInfo(RequestInfo.Empty with { UserId = -1 }, channelMemberUpdates, channelReadModel, photoReadModel);
        SetChannelInfo(RequestInfo.Empty with { UserId = -1 }, channelMemberUpdates, sendAsReadModel, sendAsPhotoReadModel);
        SetChannelInfo(RequestInfo.Empty with { UserId = -1 }, channelMemberUpdates, forwardFromChannelReadModel, forwardFromChannelPhotoReadModel);

        SetChannelInfo(RequestInfo.Empty with { UserId = -1 }, channelMemberUpdates, communityChannelReadModel, communityChannelPhotoReadModel);

        var updateMessagePoll = await GetUpdatePollAsync(item);
        AddUpdatePollMessageToUpdates(selfUpdates, updateMessagePoll);
        AddUpdatePollMessageToUpdates(channelMemberUpdates, updateMessagePoll);
        AddUpdatePollMessageToUpdates(selfOtherDeviceUpdates, updateMessagePoll);
        AddUpdatePollMessageToUpdates(channelAdminUpdates, updateMessagePoll);

        TUser? user = null;
        if (item.FwdHeader?.FromId?.PeerType == PeerType.User)
        {
            var userId = item.FwdHeader.FromId.PeerId;
            user = await userConverterService.GetUserAsync(aggregateEvent.RequestInfo, userId, false, false);

            if (selfUpdates is TUpdates tUpdates)
            {
                tUpdates.Users.Add(user);
            }

            if (selfOtherDeviceUpdates is TUpdates tUpdates2)
            {
                tUpdates2.Users.Add(user);
            }

            if (channelAdminUpdates is TUpdates tUpdates3)
            {
                tUpdates3.Users.Add(user);
            }
        }

        if (aggregateEvent.MessageItems.Count > 1)
        {
            // Several messages forwarded by one request may come from different peers
            await AddOtherForwardedFromPeersAsync(aggregateEvent,
                [selfUpdates, selfOtherDeviceUpdates, channelAdminUpdates], channelMemberUpdates);
        }

        var updatesType = UpdatesType.Updates;
        if (item.MessageSubType == MessageSubType.Normal || item.MessageSubType == MessageSubType.ForwardMessage)
        {
            updatesType = UpdatesType.NewMessages;
        }

        channelMemberUpdates = await SavePushUpdatesAsync(item.ToPeer.PeerId,
            channelMemberUpdates,
            item.Pts,
            excludeUserId: aggregateEvent.RequestInfo.UserId,
            messageId: item.MessageId
        );
        var finalPts = UpdateLogEntryFactory.GetMaxPts(item.ToPeer.PeerId, channelMemberUpdates) ?? item.Pts;
        var ptsDelta = finalPts - item.Pts;
        if (ptsDelta != 0)
        {
            UpdateLogEntryFactory.ShiftUpdatesPts(selfUpdates, ptsDelta);
            UpdateLogEntryFactory.ShiftUpdatesPts(selfOtherDeviceUpdates, ptsDelta);
            UpdateLogEntryFactory.ShiftUpdatesPts(channelAdminUpdates, ptsDelta);
        }

        if (aggregateEvent.RequestInfo.ReqMsgId == 0 || aggregateEvent.RequestInfo.IsSubRequest /*|| item.MessageSubType == MessageSubType.ForwardMessage*/)
        {
            await PushUpdatesToPeerAsync(new Peer(PeerType.User, aggregateEvent.RequestInfo.UserId),
                selfOtherDeviceUpdates,
                pts: finalPts,
                updatesType: updatesType
            );
        }
        else
        {
            // Save any user-level seq updates (e.g. TUpdateDeleteScheduledMessages) before replying
            selfOtherDeviceUpdates = await SavePushUpdatesAsync(
                item.SenderUserId,
                selfOtherDeviceUpdates,
                finalPts,
                users: [item.SenderUserId],
                updatesType: updatesType
            );
            UpdateLogEntryFactory.SyncPtsAndSeq(selfUpdates, selfOtherDeviceUpdates, item.SenderUserId, finalPts);

            await ReplyRpcResultToSenderAsync(aggregateEvent.RequestInfo,
                item.SenderUserId.ToUserPeer(),
                selfUpdates,
                aggregateEvent.RequestInfo.UserId,
                finalPts
            );
            await PushUpdatesToPeerAsync(item.SenderUserId.ToUserPeer(),
                selfOtherDeviceUpdates,
                aggregateEvent.RequestInfo.PermAuthKeyId,
                pts: finalPts,
                updatesType: updatesType,
                skipSaveUpdates: true
            );
        }

        // notify mentioned users
        if (aggregateEvent.MentionedUserIds?.Count > 0)
        {
            foreach (var mentionedUserId in aggregateEvent.MentionedUserIds)
            {
                var mentionedUpdates = updatesConverterService.ToChannelMessageUpdates(mentionedUserId, aggregateEvent, true);
                if (ptsDelta != 0)
                {
                    UpdateLogEntryFactory.ShiftUpdatesPts(mentionedUpdates, ptsDelta);
                }
                AddUpdatePollMessageToUpdates(mentionedUpdates, updateMessagePoll);
                SetChannelInfo(RequestInfo.Empty with { UserId = mentionedUserId }, mentionedUpdates, channelReadModel, photoReadModel);
                SetChannelInfo(RequestInfo.Empty with { UserId = mentionedUserId }, mentionedUpdates, sendAsReadModel, sendAsPhotoReadModel);
                SetChannelInfo(RequestInfo.Empty with { UserId = mentionedUserId }, mentionedUpdates, forwardFromChannelReadModel, forwardFromChannelPhotoReadModel);

                if (user != null)
                {
                    if (mentionedUpdates is TUpdates tUpdates)
                    {
                        tUpdates.Users.Add(user);
                    }
                }

                await PushUpdatesToPeerAsync(mentionedUserId.ToUserPeer(), mentionedUpdates, skipSaveUpdates: true);
            }
        }

        var adminUserIds = channelReadModel.AdminList
            .Select(p => p.UserId)
            .Distinct()
            .ToList();

        var notifiedAdminUserIds = new List<long>();
        foreach (var adminUserId in adminUserIds)
        {
            if (adminUserId == aggregateEvent.RequestInfo.UserId)
            {
                continue;
            }

            if (aggregateEvent.MentionedUserIds?.Contains(adminUserId) ?? false)
            {
                continue;
            }

            notifiedAdminUserIds.Add(adminUserId);
            SetChannelInfo(RequestInfo.Empty with { UserId = adminUserId }, channelAdminUpdates, channelReadModel, photoReadModel);
            await PushUpdatesToPeerAsync(adminUserId.ToUserPeer(),
                channelAdminUpdates,
                onlySendToUserId: adminUserId,
                pts: finalPts,
                updatesType: updatesType,
                skipSaveUpdates: true
            );
        }

        // Only send member left message to group admins
        if (aggregateEvent.MessageItem.MessageActionType == MessageActionType.ChatDeleteUser)
        {
            return;
        }

        List<long>? excludeMemberUserIds = aggregateEvent.MentionedUserIds;
        if (notifiedAdminUserIds.Count > 0)
        {
            excludeMemberUserIds = excludeMemberUserIds == null
                ? notifiedAdminUserIds
                : [.. excludeMemberUserIds, .. notifiedAdminUserIds];
        }

        await PushUpdatesToPeerAsync(item.ToPeer,
                channelMemberUpdates,
                excludeUserId: aggregateEvent.RequestInfo.UserId,
                pts: finalPts,
                updatesType: updatesType,
                skipSaveUpdates: true,
                excludeUserIds: excludeMemberUserIds
            );
    }

    private Task HandleSendOutboxMessageCompletedAsync(SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        return item.MessageSubType switch
        {
            //MessageSubType.CreateChat => HandleCreateChatAsync(aggregateEvent),
            MessageSubType.CreateChannel => HandleCreateChannelAsync(aggregateEvent),
            MessageSubType.AutoCreateChannelFromChat => HandleCreateChannelAsync(aggregateEvent),
            MessageSubType.InviteToChannel => HandleInviteToChannelAsync(aggregateEvent),
            MessageSubType.UpdatePinnedMessage => HandleUpdatePinnedMessageAsync(aggregateEvent),
            MessageSubType.ChatJoinByChatInvite => HandleJoinChannelAsync(aggregateEvent),
            MessageSubType.ChatJoinBySelf => HandleJoinChannelAsync(aggregateEvent),
            //MessageSubType.ChatJoinByRequest => HandleJoinChannelAsync(aggregateEvent),
            _ => HandleSendMessageAsync(aggregateEvent)
        };
    }

    private async Task HandleUpdatePinnedMessageAsync(ReceiveInboxMessageCompletedSagaEvent aggregateEvent)
    {
        var updates = updatesConverterService.ToUpdatePinnedMessageUpdates(aggregateEvent);
        var item = aggregateEvent.MessageItem;
        await PushUpdatesToPeerAsync(item.OwnerPeer,
            updates,
            pts: item.Pts);
    }

    private async Task HandleUpdatePinnedMessageAsync(SendOutboxMessageCompletedSagaEvent aggregateEvent)
    {
        var item = aggregateEvent.MessageItem;
        var updates = updatesConverterService.ToUpdatePinnedMessageUpdates(aggregateEvent);

        await PushUpdatesToPeerAsync(item.SenderPeer,
            updates,
            pts: item.Pts);

        if (item.ToPeer.PeerType == PeerType.Channel)
        {
            var channelUpdates = updatesConverterService.ToUpdatePinnedMessageServiceUpdates(0, aggregateEvent);
            if (channelUpdates is TUpdates tUpdates)
            {
                var user = await GetUserAsync(aggregateEvent.RequestInfo, aggregateEvent.RequestInfo.UserId);
                tUpdates.Users.Add(user);
            }

            await PushUpdatesToPeerAsync(item.ToPeer,
                channelUpdates,
                aggregateEvent.RequestInfo.AuthKeyId,
                pts: item.Pts
            );
        }
    }

    public Task HandleAsync(
        IDomainEvent<SendMessageSaga, SendMessageSagaId, ReceiveInboxMessageCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return HandleReceiveMessageCompletedAsync(domainEvent.AggregateEvent);
    }

    public Task HandleAsync(
        IDomainEvent<SendMessageSaga, SendMessageSagaId, SendOutboxMessageCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return HandleSendOutboxMessageCompletedAsync(domainEvent.AggregateEvent);
    }

    private async Task UpdateChannelAndUserAsync(RequestInfo requestInfo /*long selfUserId*/, IUpdates updates, long channelId, List<long>? userIds, int layer = 0)
    {
        if (updates is TUpdates tUpdates)
        {
            if (tUpdates.Chats.Count == 0)
            {
                var channel = await chatConverterService.GetChannelAsync(requestInfo, channelId, false, false);
                tUpdates.Chats = [channel];
            }

            if (userIds?.Count > 0)
            {
                var users = await userConverterService.GetUserListAsync(requestInfo, userIds);
                foreach (var layeredUser in users)
                {
                    tUpdates.Users.Add(layeredUser);
                }
            }
        }
    }
}