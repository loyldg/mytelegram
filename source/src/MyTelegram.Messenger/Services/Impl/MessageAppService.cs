using System.Text;

namespace MyTelegram.Messenger.Services.Impl;

public class MessageAppService(
    IQueryProcessor queryProcessor,
    IObjectMapper objectMapper,
    IPeerHelper peerHelper,
    IPhotoAppService photoAppService,
    IChannelAppService channelAppService,
    IUserAppService userAppService,
    IOffsetHelper offsetHelper,
    IIdGenerator idGenerator,
    ICommandBus commandBus,
    IMessageEntityParser messageEntityParser,
    IDataEncryptionHelper dataEncryptionHelper,
    IOptionsMonitor<MyTelegramMessengerServerOptions> options,
    ISlowModeAppService slowModeAppService,
    ISentRandomIdAppService sentRandomIdAppService,
    //IUserConfigAppService userConfigAppService,
    IDataEncryptionHelper2 dataEncryptionHelper2)
    : BaseAppService, IMessageAppService, ITransientDependency
{
    private const string HashtagPattern = "#(\\w+)";
    private static readonly Regex HashtagRegex = new(HashtagPattern, RegexOptions.Compiled);
    private static readonly Regex MentionRegex = new("@(\\w{4,40})", RegexOptions.Compiled);

    // The key is derived from the current key config, a changed config is picked up on the next message
    private static MessageEncryptionKey? _messageEncryptionKey;

    private sealed record MessageEncryptionKey(KeyConfig KeyConfig, byte[] Key);

    public async Task<bool> CanSendAsPeerAsync(long channelId, long userId)
    {
        var channelReadModel = await channelAppService.GetAsync(channelId);
        var canSendAsPeer = false;

        // Channel: signature: true and hasAdminRights: true and canWriteToChat: true
        if (channelReadModel is { Broadcast: true, Signatures: true })
        {
            var channelAdmin = channelReadModel.AdminList.FirstOrDefault(p => p.UserId == userId);
            if (channelReadModel.CreatorId == userId || (channelAdmin?.AdminRights.PostMessages ?? false))
            {
                canSendAsPeer = true;
            }
        }

        //var admin = channelReadModel.AdminList.FirstOrDefault(p => p.UserId == userId);
        //if (admin?.AdminRights.Anonymous ?? false)
        //{
        //    canSendAsPeer = true;
        //}

        if (!canSendAsPeer)
        {
            // Super group with linked channel/Public super group
            if (channelReadModel.MegaGroup && (!string.IsNullOrEmpty(channelReadModel.UserName) ||
                                               channelReadModel.LinkedChatId != null))
            {
                canSendAsPeer = true;
            }
        }

        return canSendAsPeer;
    }

    public async Task<(string? PostAuthor, Peer? SendAs)> GetChannelPostAuthorAsync(
        IChannelReadModel? channelReadModel, long userId, Peer? sendAs)
    {
        if (channelReadModel is not { Broadcast: true })
        {
            return (null, sendAs);
        }

        // Posting as the channel itself is a plain post without a sender
        if (sendAs is { PeerType: PeerType.Channel } && sendAs.PeerId == channelReadModel.ChannelId)
        {
            sendAs = null;
        }

        if (!channelReadModel.Signatures)
        {
            return (null, sendAs);
        }

        string? postAuthor;
        if (sendAs?.PeerType == PeerType.Channel)
        {
            var sendAsChannelReadModel = await channelAppService.GetAsync(sendAs.PeerId);
            postAuthor = sendAsChannelReadModel.Title;
        }
        else
        {
            var userReadModel = await userAppService.GetAsync(userId);
            postAuthor = string.IsNullOrEmpty(userReadModel.LastName)
                ? userReadModel.FirstName
                : $"{userReadModel.FirstName} {userReadModel.LastName}";
        }

        if (sendAs == null && channelReadModel.SignatureProfiles)
        {
            sendAs = userId.ToUserPeer();
        }

        return (postAuthor, sendAs);
    }

    public async Task<bool> IsValidSendAsPeerAsync(long requestUserId, Peer toPeer, Peer? sendAsPeer)
    {
        if (sendAsPeer != null)
        {
            if (toPeer.PeerType != PeerType.Channel)
            {
                return false;
            }

            switch (sendAsPeer.PeerType)
            {
                case PeerType.User:
                case PeerType.Self:
                    if (sendAsPeer.PeerId != requestUserId)
                    {
                        return false;
                    }

                    break;

                case PeerType.Channel:
                    // The creator and admins can send as the chat itself (channels.getSendAs lists it for them)
                    if (sendAsPeer.PeerId == toPeer.PeerId)
                    {
                        var toChannelReadModel = await channelAppService.GetAsync(toPeer.PeerId);
                        if (toChannelReadModel.CreatorId == requestUserId ||
                            toChannelReadModel.AdminList.Any(p => p.UserId == requestUserId))
                        {
                            break;
                        }

                        return false;
                    }

                    var canSendAsPeer = await CanSendAsPeerAsync(toPeer.PeerId, requestUserId);
                    if (!canSendAsPeer)
                    {
                        return false;
                    }

                    var sendAsChannelReadModel = await channelAppService.GetAsync(sendAsPeer.PeerId);

                    // We can only use the public channels created by the current user as SendAsPeer
                    if (sendAsChannelReadModel == null! ||
                        sendAsChannelReadModel.CreatorId != requestUserId ||
                        (string.IsNullOrEmpty(sendAsChannelReadModel.UserName) &&
                         sendAsChannelReadModel.LinkedChatId != toPeer.PeerId &&
                         sendAsChannelReadModel.ChannelId != toPeer.PeerId))
                    {
                        return false;
                    }

                    break;
            }
        }

        return true;
    }

    public async Task CheckSendAsAsync(long requestUserId, Peer toPeer, Peer? sendAsPeer)
    {
        var isValid = await IsValidSendAsPeerAsync(requestUserId, toPeer, sendAsPeer);
        if (!isValid)
        {
            RpcErrors.RpcErrors400.SendAsPeerInvalid.ThrowRpcError();
        }
    }

    public async Task<GetMessageOutput> GetChannelDifferenceAsync(GetDifferenceInput input)
    {
        return await GetMessagesInternalAsync(new GetMessagesQuery(input.OwnerPeerId,
            MessageType.Unknown,
            null,
            input.MessageIds,
            0,
            input.Limit,
            null,
            null,
            input.SelfUserId,
            input.Pts, SortByPtsAscending: true), input.Users, input.Chats);
    }

    public Task<GetMessageOutput> GetDifferenceAsync(GetDifferenceInput input)
    {
        return GetMessagesInternalAsync(new GetMessagesQuery(input.OwnerPeerId,
            MessageType.Unknown,
            null,
            null,
            0,
            input.Limit,
            null,
            null,
            input.SelfUserId,
            input.Pts, SortByPtsAscending: true), input.Users, input.Chats);
    }

    public Task<GetMessageOutput> GetHistoryAsync(GetHistoryInput input)
    {
        return GetMessagesCoreAsync(input);
    }

    public Task<GetMessageOutput> GetMessagesAsync(GetMessagesInput input)
    {
        // Messages are selected by id list, no pagination window is applied.
        return GetMessagesInternalAsync(objectMapper.Map<GetMessagesInput, GetMessagesQuery>(input));
    }

    public Task<GetMessageOutput> GetRepliesAsync(GetRepliesInput input)
    {
        return GetMessagesCoreAsync(input);
    }

    public Task<GetMessageOutput> SearchAsync(SearchInput input)
    {
        return GetMessagesCoreAsync(input);
    }

    public Task<GetMessageOutput> SearchGlobalAsync(SearchGlobalInput input)
    {
        return GetMessagesCoreAsync(input);
    }

    public Task SendMessageAsync(List<SendMessageInput> inputs)
    {
        return SendMessageAsync(inputs, null);
    }

    public async Task SendMessageAsync(List<SendMessageInput> inputs, Func<Task>? beforePublishAsync)
    {
        if (inputs.Count == 0)
        {
            throw new ArgumentException("At least one message is required", nameof(inputs));
        }

        var firstInput = inputs[0];
        // The random ids are checked before anything (ids, pts, stars) is allocated for the messages
        var randomIds = GetClientRandomIds(inputs);
        await sentRandomIdAppService.CheckRandomIdsAsync(firstInput.SenderUserId, randomIds);

        var isSlowModeSendDateReserved = false;
        try
        {
            firstInput = inputs[0];

            List<SendMessageItem> sendMessageItems = [];
            var requestInfo = firstInput.RequestInfo;
            if (requestInfo.RequestId == Guid.Empty)
            {
                requestInfo = requestInfo with { RequestId = Guid.NewGuid() };
            }

            // Slow mode only applies to messages sent by users to supergroups right now
            if (firstInput.ToPeer.PeerType == PeerType.Channel &&
                firstInput.SendMessageType != SendMessageType.MessageService &&
                !firstInput.RequestInfo.IsSubRequest)
            {
                if (await slowModeAppService.CheckSlowModeAsync(firstInput.ToPeer.PeerId,
                        firstInput.SenderUserId, inputs.Count, firstInput.IsSendGroupedMessage))
                {
                    // Reserve the send date right away, so that concurrent requests of the user are rejected by slow mode
                    await slowModeAppService.SaveLastSendDateAsync(firstInput.ToPeer.PeerId, firstInput.SenderUserId,
                        DateTime.UtcNow.ToTimestamp());
                    isSlowModeSendDateReserved = true;
                }
            }

            var context = new SendMessageContext { MessageCount = inputs.Count };
            foreach (var input in inputs)
            {
                var item = await CreateSendMessageItemAsync(input, context);

                sendMessageItems.Add(item);
            }
            if (beforePublishAsync != null)
            {
                await beforePublishAsync();
            }
            var command = new StartSendMessageCommand(TempId.New, requestInfo,
                sendMessageItems,
                isSendGroupedMessages: firstInput.IsSendGroupedMessage,
                clearDraft: firstInput.ClearDraft
            );
            await commandBus.PublishAsync(command);
        }
        catch
        {
            if (isSlowModeSendDateReserved)
            {
                await slowModeAppService.RemoveLastSendDateAsync(firstInput.ToPeer.PeerId, firstInput.SenderUserId);
            }

            await sentRandomIdAppService.ReleaseRandomIdsAsync(firstInput.SenderUserId, randomIds);
            throw;
        }

        await sentRandomIdAppService.SaveRandomIdsAsync(firstInput.SenderUserId, randomIds);
        await OnMessagesSentAsync(firstInput);
    }

    /// <summary>
    /// The random ids of the messages sent by clients, the messages generated by the server are not checked
    /// </summary>
    private static List<long> GetClientRandomIds(List<SendMessageInput> inputs)
    {
        return inputs
            .Where(p => p.SendMessageType != SendMessageType.MessageService && p.RandomId != 0 && !p.RequestInfo.IsSubRequest)
            .Select(p => p.RandomId)
            .ToList();
    }

    /// <summary>
    /// State changes caused by sending messages, they are applied only after the messages were accepted
    /// </summary>
    private async Task OnMessagesSentAsync(SendMessageInput firstInput)
    {
        if (firstInput.ToPeer.PeerType != PeerType.User || firstInput.SenderUserId == firstInput.ToPeer.PeerId)
        {
            return;
        }
    }

    /// <summary>
    /// The messages of one request are sent by the same sender to the same peer,
    /// the checks and queries that only depend on the sender and the peer are done once per request.
    /// </summary>
    private sealed class SendMessageContext
    {
        public int MessageCount { get; init; } = 1;
        public bool IsPeerChecked { get; set; }
        public bool IsChannelLoaded { get; set; }
        public ChannelSendState? ChannelSendState { get; set; }
        public bool IsSendAsResolved { get; set; }
        public Peer? SendAs { get; set; }
    }

    private sealed record ChannelSendState(IChannelReadModel ChannelReadModel, IChannelMemberReadModel? ChannelMemberReadModel);

    /// <summary>
    /// Updates of follow-up operations are pushed to all devices of the user, there is no RPC request to answer.
    /// </summary>
    private static RequestInfo CreateSystemRequestInfo(RequestInfo requestInfo)
    {
        return requestInfo with { ReqMsgId = 0, RequestId = Guid.NewGuid(), AuthKeyId = 0, PermAuthKeyId = 0 };
    }

    public async Task CheckForwardMessagesCanBeSentAsync(RequestInfo requestInfo, Peer toPeer,
        IReadOnlyCollection<ForwardedMessageContent> messages)
    {
        var senderUserId = requestInfo.UserId;
        var input = new SendMessageInput(requestInfo, senderUserId, toPeer, string.Empty, 0);

        var channelSendState = await GetChannelSendStateAsync(input);
        if (channelSendState == null)
        {
            return;
        }

        foreach (var message in messages)
        {
            // Only the emptiness of the text is checked against the banned rights
            var messageInput = input with
            {
                Message = message.HasText ? " " : string.Empty,
                Media = message.Media,
            };
            CheckChannelBannedRights(messageInput, channelSendState);
        }
    }

    public async Task<SearchPostsResult> SearchPostsAsync(long selfUserId, SearchPostsQuery searchPostsQuery)
    {
        var messageReadModels = await queryProcessor.ProcessAsync(searchPostsQuery);
        HashSet<long> userIds = [];
        HashSet<long> channelIds = [];
        AddExtraPeerIds(messageReadModels, userIds, channelIds);
        var userIdList = userIds.ToList();
        var userReadModels = await userAppService.GetListAsync(userIdList);
        var channelReadModels = channelIds.Count == 0
            ? []
            : await channelAppService.GetListAsync(channelIds);
        var channelMemberReadModels = channelReadModels.Count == 0
            ? []
            : await queryProcessor.ProcessAsync(
                new GetChannelMemberListByChannelIdListQuery(selfUserId, channelIds.ToList()));
        var photoReadModels = await photoAppService.GetPhotosAsync(channelReadModels);

        return new SearchPostsResult(messageReadModels, channelReadModels, channelMemberReadModels, photoReadModels, userReadModels);
    }

    /// <summary>
    /// A reply to a message of another chat copies its content, it is restricted like forwarding.
    /// </summary>
    private async Task CheckReplyToOtherChatAsync(SendMessageInput input)
    {
        if (input.SendMessageType == SendMessageType.MessageService ||
            input.InputReplyTo is not TInputReplyToMessage { ReplyToPeerId: not null } inputReplyToMessage)
        {
            return;
        }

        var replyToPeer = peerHelper.GetPeer(inputReplyToMessage.ReplyToPeerId, input.SenderUserId);
        if (replyToPeer.PeerType == input.ToPeer.PeerType && replyToPeer.PeerId == input.ToPeer.PeerId)
        {
            return;
        }

        var ownerPeerId = replyToPeer.PeerType == PeerType.Channel ? replyToPeer.PeerId : input.SenderUserId;
        var repliedMessage = await queryProcessor.ProcessAsync(
            new GetMessageByPeerIdAndMessageIdQuery(ownerPeerId, inputReplyToMessage.ReplyToMsgId));
        // The message of a private chat must belong to the chat with reply_to_peer_id
        if (repliedMessage == null ||
            (replyToPeer.PeerType == PeerType.User && repliedMessage.ToPeerId != replyToPeer.PeerId &&
             repliedMessage.SenderUserId != replyToPeer.PeerId))
        {
            RpcErrors.RpcErrors400.ReplyMessageIdInvalid.ThrowRpcError();
            return;
        }

        // A quote must be a part of the replied message, the text may be stored encrypted
        if (string.IsNullOrEmpty(inputReplyToMessage.QuoteText))
        {
            return;
        }

        var repliedText = string.IsNullOrEmpty(repliedMessage.Message) && repliedMessage.EncryptedData is { Length: > 0 }
            ? dataEncryptionHelper2.DecryptMessage(repliedMessage.OwnerPeerId, repliedMessage.EncryptedData)
            : repliedMessage.Message ?? string.Empty;
        if (!repliedText.Contains(inputReplyToMessage.QuoteText, StringComparison.Ordinal))
        {
            RpcErrors.RpcErrors400.QuoteTextInvalid.ThrowRpcError();
        }
    }

    private async Task<ChannelSendState?> GetChannelSendStateAsync(SendMessageInput input)
    {
        if (input.ToPeer.PeerType != PeerType.Channel)
        {
            return null;
        }

        var channelReadModel = await channelAppService.GetAsync(input.ToPeer.PeerId);
        channelReadModel.ThrowExceptionIfChannelDeleted();
        var channelMemberReadModel =
            await queryProcessor.ProcessAsync(new GetChannelMemberByUserIdQuery(channelReadModel.ChannelId,
                input.SenderUserId));

        return new ChannelSendState(channelReadModel, channelMemberReadModel);
    }

    private static (IChannelReadModel?, bool shouldCreateChannelMember, string? rank, bool removeLinkPreview)
        CheckChannelBannedRights(SendMessageInput input, ChannelSendState? channelSendState)
    {
        if (channelSendState == null)
        {
            return (null, false, null, false);
        }

        var shouldCreateChannelMember = false;
        var removeLinkPreview = false;
        var channelReadModel = channelSendState.ChannelReadModel;
        var channelMemberReadModel = channelSendState.ChannelMemberReadModel;
        var senderAdmin = channelReadModel.AdminList.FirstOrDefault(p => p.UserId == input.SenderUserId);
        // Creator and admins are not affected by default banned rights or member restrictions
        var isAdmin = channelReadModel.CreatorId == input.SenderUserId || senderAdmin != null;
        // Service messages are generated by the server, only the content sent by users is checked against the detailed rights
        var checkContentRights = input.SendMessageType != SendMessageType.MessageService;
        if (channelReadModel.Broadcast)
        {
            if (channelReadModel.CreatorId != input.SenderUserId && (senderAdmin == null || !senderAdmin.AdminRights.PostMessages))
            {
                RpcErrors.RpcErrors403.ChatWriteForbidden.ThrowRpcError();
            }
        }

        if (!isAdmin)
        {
            if (channelMemberReadModel is { Kicked: true })
            {
                RpcErrors.RpcErrors400.ChannelPrivate.ThrowRpcError();
            }

            var bannedDefaultRights = channelReadModel.DefaultBannedRights ?? ChatBannedRights.CreateDefaultBannedRights();
            if (bannedDefaultRights.SendMessages)
            {
                RpcErrors.RpcErrors403.ChatWriteForbidden.ThrowRpcError();
            }

            if (checkContentRights)
            {
                ChannelSendRightsChecker.GetSendError(bannedDefaultRights, input.Message, input.Media, false)?.ThrowRpcError();
                removeLinkPreview = bannedDefaultRights.EmbedLinks;
            }
            else if (ChannelSendRightsChecker.GetRequiredMediaRight(input.Media) != null && bannedDefaultRights.SendMedia)
            {
                RpcErrors.RpcErrors403.ChatSendMediaForbidden.ThrowRpcError();
            }
        }

        // A member who left the channel is treated as a non-member
        var activeChannelMemberReadModel = channelMemberReadModel is { Left: true } ? null : channelMemberReadModel;

        var now = DateTime.UtcNow.ToTimestamp();
        // until_date: 0 means forever, otherwise the restriction expires at until_date
        if (!isAdmin && activeChannelMemberReadModel != null && activeChannelMemberReadModel.BannedRights != 0 &&
            (activeChannelMemberReadModel.UntilDate == 0 || activeChannelMemberReadModel.UntilDate > now))
        {
            var memberBannedRights =
                ChatBannedRights.FromValue(activeChannelMemberReadModel.BannedRights, activeChannelMemberReadModel.UntilDate);
            if (!string.IsNullOrEmpty(input.Message))
            {
                if (memberBannedRights.SendMessages)
                {
                    RpcErrors.RpcErrors400.UserBannedInChannel.ThrowRpcError();
                }
            }

            if (checkContentRights)
            {
                ChannelSendRightsChecker.GetSendError(memberBannedRights, input.Message, input.Media, true)?.ThrowRpcError();
                removeLinkPreview |= memberBannedRights.EmbedLinks;
            }
            else if (ChannelSendRightsChecker.GetRequiredMediaRight(input.Media) != null && memberBannedRights.SendMedia)
            {
                RpcErrors.RpcErrors400.UserBannedInChannel.ThrowRpcError();
            }
        }

        removeLinkPreview &= ChannelSendRightsChecker.IsLinkPreview(input.Media);

        return (channelReadModel, shouldCreateChannelMember, channelMemberReadModel?.Rank, removeLinkPreview);
    }

    private async Task<Peer?> GetDefaultSendAsAsync(SendMessageInput input)
    {
        // An invalid send_as passed by the client is rejected instead of silently sending as the user
        if (input.SendAs != null && input.SendMessageType != SendMessageType.MessageService)
        {
            await CheckSendAsAsync(input.RequestInfo.UserId, input.ToPeer, input.SendAs);
        }

        return await GetDefaultSendAsAsync(input.RequestInfo.UserId, input.SenderUserId, input.ToPeer, input.SendAs);
    }

    public async Task<Peer?> GetDefaultSendAsAsync(long requestUserId, long senderUserId, Peer toPeer, Peer? sendAs)
    {
        // Get the default SendAsPeer, follow the following rules
        // 1.If the client passes sendAs, verify the client's sendAs, if valid, use the value passed by the client
        // 2.If the client does not pass sendAs, query whether the user has set the default sendAsPeer, if set, use the set value
        // 3.If the client does not pass a value, the default SendAsPeer is not set, and in the discussion group, use discussion group as SendAsPeer
        if (sendAs != null)
        {
            if (await IsValidSendAsPeerAsync(requestUserId, toPeer, sendAs))
            {
                return sendAs;
            }
        }
        else if (toPeer.PeerType == PeerType.Channel)
        {
            var channelReadModel = await channelAppService.GetAsync(toPeer.PeerId);

            if (!await CanSendAsPeerAsync(toPeer.PeerId, requestUserId))
            {
                var admin = channelReadModel.AdminList.FirstOrDefault(p => p.UserId == senderUserId);
                if (admin is { AdminRights.Anonymous: true })
                {
                    return channelReadModel.ChannelId.ToChannelPeer();
                }

                return null;
            }
            Peer? sendAsPeer;

            var userConfigReadModel = await queryProcessor.ProcessAsync(
                new GetUserConfigByKeyQuery(requestUserId, $"{requestUserId}_{toPeer.PeerId}_{UserConfigType.SendAsPeer}"));
            if (userConfigReadModel != null)
            {
                if (long.TryParse(userConfigReadModel.Value, out var sendAsPeerId))
                {
                    sendAsPeer = peerHelper.GetPeer(sendAsPeerId);
                    if (await IsValidSendAsPeerAsync(requestUserId, toPeer, sendAsPeer))
                    {
                        return sendAsPeer;
                    }
                }
            }

            if (channelReadModel is { MegaGroup: true, LinkedChatId: not null })
            {
                sendAsPeer = channelReadModel.ChannelId.ToChannelPeer();
                if (await IsValidSendAsPeerAsync(requestUserId, toPeer, sendAsPeer))
                {
                    return sendAsPeer;
                }
            }
        }

        return null;
    }

    private async Task<SendMessageItem> CreateSendMessageItemAsync(SendMessageInput input,
         SendMessageContext context)
    {
        if (!context.IsPeerChecked)
        {
            context.IsPeerChecked = true;
        }

        await CheckReplyToOtherChatAsync(input);

        if (!context.IsChannelLoaded)
        {
            context.ChannelSendState = await GetChannelSendStateAsync(input);
            context.IsChannelLoaded = true;
        }

        var (channelReadModel, shouldCreateChannelMember, rank, removeLinkPreview) = CheckChannelBannedRights(input, context.ChannelSendState);
        if (removeLinkPreview)
        {
            // embed_links is banned: the message is sent without the link preview
            input = input with { Media = null };
        }

        var entities = input.Entities ?? [];
        var (mentionedUserIds, newEntities) = await ParseMessageEntitiesAsync(input.Message, entities, input.ToPeer);
        entities = newEntities;
        if (entities == null || entities.Count == 0)
        {
            entities = null;
        }
        var ownerPeerId = input.ToPeer.PeerType == PeerType.Channel ? input.ToPeer.PeerId : input.SenderUserId;
        var replyToMsgId = input.InputReplyTo.ToReplyToMsgId();
        long? postChannelId = null;
        int? postMessageId = null;
        if (channelReadModel is { MegaGroup: true, LinkedChatId: not null })
        {
            switch (input.InputReplyTo)
            {
                case TInputReplyToMessage inputReplyToMessage1:
                    // A comment belongs to the post of its thread root, also when it replies to another comment
                    postMessageId = await queryProcessor.ProcessAsync(
                        new GetPostMessageIdByMessageIdQuery(channelReadModel.ChannelId,
                            input.TopMsgId ?? inputReplyToMessage1.ReplyToMsgId));
                    if (postMessageId > 0)
                    {
                        postChannelId = channelReadModel.LinkedChatId;
                    }
                    break;
            }
        }



        // Reply to group: ToPeerId=input.ToPeerId,SenderUserId=input.UserId
        // Reply to user:  ToPeerId=Input.UserId,OwnerPeerId=input.ToPeerId,MessageId=replyToMsgId

        // A story reply references a story id, which must not be mapped to the receivers' message ids
        var replyToMsgItems = input.InputReplyTo is TInputReplyToStory
            ? null
            : await queryProcessor.ProcessAsync(new GetReplyToMsgIdListQuery(input.ToPeer, input.SenderUserId,
                replyToMsgId));
        // Private chat topics: the topic ids of TopMsgId in the boxes of the receivers
        List<ReplyToMsgItem>? topMsgItems = null;
        if (channelReadModel == null && input.ToPeer.PeerType == PeerType.User && input.TopMsgId > 0 &&
            input.SendMessageType != SendMessageType.MessageService)
        {
            topMsgItems = (await queryProcessor.ProcessAsync(new GetReplyToMsgIdListQuery(input.ToPeer, input.SenderUserId,
                input.TopMsgId)))?.ToList() ?? [];
        }

        var idType = IdType.MessageId;
        var subType = input.MessageSubType ?? MessageSubType.Normal;
        var messageActionType = input.MessageActionType ?? MessageActionType.None;
        var post = channelReadModel?.Broadcast ?? false;
        var linkedChannelId = channelReadModel?.Broadcast ?? false ? channelReadModel.LinkedChatId : null;
        if (!context.IsSendAsResolved)
        {
            context.SendAs = await GetDefaultSendAsAsync(input);
            context.IsSendAsResolved = true;
        }

        var sendAs = context.SendAs;
        string? postAuthor = null;
        var isPublicPost = channelReadModel is { Broadcast: true, UserName: not null };
        long? monoForumOwnerUserId = channelReadModel?.CreatorId;
        int? views = null;

        if (channelReadModel?.Broadcast ?? false)
        {
            views = 1;
        }
        if (channelReadModel is { Broadcast: true })
        {
            (postAuthor, sendAs) = await GetChannelPostAuthorAsync(channelReadModel, input.RequestInfo.UserId, sendAs);
        }

        // The pts is allocated by SendMessageSaga after all checks passed,
        // a rejected message must not leave a gap in the pts sequence of the owner
        var pts = 0;

        MessageReply? reply = null;
        if (post && linkedChannelId.HasValue)
        {
            reply = new MessageReply(linkedChannelId, 0, 0, null, null);
        }

        var messageId = input.MessageId ?? await idGenerator.NextIdAsync(idType, ownerPeerId);
        // A scheduled message has a single id from the schedule queue of the chat, clients use it in
        // messages.editMessage/deleteScheduledMessages/sendScheduledMessages and updateDeleteScheduledMessages
        int? scheduledMessageId = idType == IdType.ScheduleMessageId ? messageId : null;

        Peer? savedPeerId = null;
        var isMonoForumAdminMessage = false;

        // Messages sent directly to Saved Messages belong to the saved dialog with ourselves
        if (input.ToPeer.PeerType is PeerType.Self or PeerType.User && input.ToPeer.PeerId == input.SenderUserId)
        {
            savedPeerId = input.SenderUserId.ToUserPeer();
        }



        // The date of a scheduled message is its schedule date
        var date = CurrentDate;
        var hashtags = GetHashtags(input.Message);
        // Checklists of broadcast channels and monoforums are rejected by CheckCreateChecklistAsync
        var todoId = await CreateTodoAsync(input);

        byte[]? encryptedData = null;
        byte[]? inboxMessageEncryptedData = null;
        var message = input.Message;

        if (!string.IsNullOrEmpty(message) &&
            options.CurrentValue.EncryptionConfig is { Enabled: true, MessageKeys.Count: > 0 })
        {
            var encryptionKey = GetMessageEncryptionKey(options.CurrentValue.EncryptionConfig.MessageKeys[0]);
            encryptedData = dataEncryptionHelper.Encrypt(encryptionKey.KeyConfig.Id, encryptionKey.Key, ownerPeerId, message);

            if (input.ToPeer.PeerType == PeerType.User /*&& input.ToPeer.PeerId != input.SenderUserId*/)
            {
                var inboxMessage = message;

                inboxMessageEncryptedData =
                    dataEncryptionHelper.Encrypt(encryptionKey.KeyConfig.Id, encryptionKey.Key, input.ToPeer.PeerId, inboxMessage);
            }
        }

        if (sendAs != null && sendAs.PeerType != PeerType.User)
        {
            rank = null;
        }

        var messageItem = new MessageItem(
            input.ToPeer with { PeerId = ownerPeerId /*, AccessHash = 0 */ },
            ToPeer: input.ToPeer,
            SenderPeer: new Peer(PeerType.User, input.SenderUserId),
            SenderUserId: input.SenderUserId,
            messageId,
            message,
            date,
            input.RandomId,
            true,
            input.SendMessageType,
            //(MessageType)input.SendMessageType,
            input.MessageType,
            subType,
            input.InputReplyTo,
            //input.MessageActionData,
            input.MessageAction,
            messageActionType,
            entities,
            input.Media,
            input.GroupId,
            PollId: input.PollId,
            Post: post,
            TopMsgId: input.TopMsgId,
            PostAuthor: postAuthor,
            SendAs: sendAs,
            //FromId: fromId,
            ReplyToMsgItems: replyToMsgItems?.ToList(),
            LinkedChannelId: linkedChannelId,
            Pts: pts,
            Silent: input.Silent,
            ScheduleMessageId: scheduledMessageId,
            Reply: reply,
            InvertMedia: input.InvertMedia,
            PublicPosts: isPublicPost,
            Hashtags: hashtags,
            MentionedUserIds: mentionedUserIds,
            SavedPeerId: savedPeerId,
            Views: views,
            EncryptedData: encryptedData ?? input.EncryptedData,
            InboxMessageEncryptedData: inboxMessageEncryptedData,
            PostChannelId: postChannelId,
            PostMessageId: postMessageId,
            NoForwards: input.NoForwards,
            HasUrl: MessageContentUrlHelper.HasUrl(input.MessageType, input.Media, entities),
            TopMsgItems: topMsgItems

        );

        var sendMessageItem = new SendMessageItem(messageItem, input.ClearDraft, mentionedUserIds);

        return sendMessageItem;
    }

    public async Task<bool> CheckChannelMessageEditRightsAsync(long userId, IMessageReadModel messageReadModel,
        string? newMessage, IMessageMedia? newMedia)
    {
        var channelReadModel = await channelAppService.GetAsync(messageReadModel.ToPeerId);
        channelReadModel.ThrowExceptionIfChannelDeleted();

        var isAuthor = messageReadModel.SenderUserId == userId;
        var isCreator = channelReadModel.CreatorId == userId;
        var admin = channelReadModel.AdminList.FirstOrDefault(p => p.UserId == userId);
        var canEditMessagesOfOthers = isCreator || admin?.AdminRights.EditMessages == true;
        if (channelReadModel.Broadcast)
        {
            if (isAuthor)
            {
                // A former admin keeps no right to change its posts
                if (!isCreator && admin?.AdminRights is not { PostMessages: true } and not { EditMessages: true })
                {
                    RpcErrors.RpcErrors403.ChatAdminRequired.ThrowRpcError();
                }
            }
            else if (!canEditMessagesOfOthers)
            {
                RpcErrors.RpcErrors403.MessageAuthorRequired.ThrowRpcError();
            }

            return canEditMessagesOfOthers;
        }

        var canIgnoreEditTimeLimit = isCreator || admin?.AdminRights.PinMessages == true;

        if (!isAuthor)
        {
            // The edit_messages right only applies to the messages anonymous admins sent as the group
            var isSentAsGroup = messageReadModel.SendAs is { PeerType: PeerType.Channel } sendAs &&
                                sendAs.PeerId == channelReadModel.ChannelId;
            if (!isSentAsGroup || !canEditMessagesOfOthers)
            {
                RpcErrors.RpcErrors403.MessageAuthorRequired.ThrowRpcError();
            }

            return canIgnoreEditTimeLimit;
        }

        var channelMemberReadModel =
            await queryProcessor.ProcessAsync(new GetChannelMemberByUserIdQuery(channelReadModel.ChannelId, userId));
        var isAdmin = isCreator || admin != null;
        // Comments of a discussion group can be written without joining it
        var canWriteWithoutJoining =
                                     channelReadModel is { LinkedChatId: not null, JoinToSend: false };
        if (!isAdmin && !canWriteWithoutJoining && channelMemberReadModel is null or { Left: true } or { Kicked: true })
        {
            RpcErrors.RpcErrors400.ChannelPrivate.ThrowRpcError();
        }

        var input = new SendMessageInput(RequestInfo.Empty with { UserId = userId }, userId,
            channelReadModel.ChannelId.ToChannelPeer(), newMessage ?? string.Empty, 0, Media: newMedia,
            SendMessageType: newMedia == null ? SendMessageType.Text : SendMessageType.Media);
        CheckChannelBannedRights(input, new ChannelSendState(channelReadModel, channelMemberReadModel));

        return canIgnoreEditTimeLimit;
    }

    public byte[]? EncryptMessage(long ownerPeerId, string message)
    {
        if (options.CurrentValue.EncryptionConfig is not { Enabled: true, MessageKeys.Count: > 0 } encryptionConfig)
        {
            return null;
        }

        var encryptionKey = GetMessageEncryptionKey(encryptionConfig.MessageKeys[0]);

        return dataEncryptionHelper.Encrypt(encryptionKey.KeyConfig.Id, encryptionKey.Key, ownerPeerId, message);
    }

    private static MessageEncryptionKey GetMessageEncryptionKey(KeyConfig keyConfig)
    {
        var encryptionKey = _messageEncryptionKey;
        if (encryptionKey == null || !ReferenceEquals(encryptionKey.KeyConfig, keyConfig))
        {
            encryptionKey = new MessageEncryptionKey(keyConfig, Encoding.UTF8.GetBytes(keyConfig.Key));
            _messageEncryptionKey = encryptionKey;
        }

        return encryptionKey;
    }
    private async Task<long?> CreateTodoAsync(SendMessageInput input)
    {
        if (input.InputMedia is TInputMediaTodo)
        {
            return await idGenerator.NextLongIdAsync(IdType.TodoId);
        }

        return null;
    }

    public List<string> GetHashtags(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return [];
        }

        var matches = HashtagRegex.Matches(message);
        var hashtags = new List<string>();
        const int maxHashtags = 10;
        foreach (Match match in matches)
        {
            if (hashtags.Count >= maxHashtags)
            {
                break;
            }

            var hashtag = match.Groups[1].Value.ToLowerInvariant();
            if (!hashtags.Contains(hashtag))
            {
                hashtags.Add(hashtag);
            }
        }

        return hashtags;
    }

    private (List<TMessageEntityMention> mentions, List<string> userNameList) GetMentions(string message)
    {
        var mentions = new List<TMessageEntityMention>();
        var matches = MentionRegex.Matches(message);
        var userNameList = new List<string>();
        foreach (Match match in matches)
        {
            if (match.Success)
            {
                mentions.Add(new TMessageEntityMention
                {
                    Offset = match.Index,
                    Length = match.Length
                });
                userNameList.Add(match.Value[1..]);
            }
        }

        return (mentions, userNameList);
    }

    public async Task<(List<long> mentionedUserIds, TVector<IMessageEntity>? entities)> ParseMessageEntitiesAsync(string? message, TVector<IMessageEntity>? existsEntities, Peer toPeer)
    {
        if (string.IsNullOrEmpty(message))
        {
            return ([], existsEntities);
        }

        var entities = messageEntityParser.Parse(message);
        if (entities is { Count: > 0 })
        {
            existsEntities ??= [];
            existsEntities.AddRange(entities);
        }

        var mentionedUserIds = await ProcessMessageEntityMentionAsync(message, existsEntities, toPeer);

        if (existsEntities?.Count > 0)
        {
            RemoveOverlappedEntities(existsEntities);
            existsEntities = existsEntities.OrderBy(p => p.Offset).ToVector();
        }
        return (mentionedUserIds, existsEntities);
    }

    public async Task<List<long>> ProcessMessageEntitiesAsync(string? message, TVector<IMessageEntity>? existsEntities, Peer toPeer)
    {
        if (string.IsNullOrEmpty(message))
        {
            return [];
        }

        var (mentionedUserIds, entities) = await ParseMessageEntitiesAsync(message, existsEntities, toPeer);

        if (existsEntities != null && entities?.Count > 0)
        {
            existsEntities.AddRange(entities);
            RemoveOverlappedEntities(existsEntities);
            var existsEntities2 = existsEntities.OrderBy(p => p.Offset).ToVector();
            existsEntities.Clear();
            existsEntities2.AddRange(existsEntities2);
        }

        return mentionedUserIds;
    }

    private static void RemoveOverlappedEntities(IList<IMessageEntity>? entities)
    {
        if (entities == null || entities.Count == 0)
        {
            return;
        }

        var urlEntities = new List<TMessageEntityUrl>();

        for (int i = 0; i < entities.Count; i++)
        {
            if (entities[i] is TMessageEntityUrl url)
            {
                urlEntities.Add(url);
            }
        }

        var seen = new HashSet<(int offset, int length, Type type)>();

        for (int i = entities.Count - 1; i >= 0; i--)
        {
            var entity = entities[i];

            int offset = entity.Offset;
            int length = entity.Length;
            int end = offset + length;

            var type = entity.GetType();

            var key = (offset, length, type);
            if (!seen.Add(key))
            {
                entities.RemoveAt(i);
                continue;
            }

            if (entity is not TMessageEntityUrl)
            {
                foreach (var url in urlEntities)
                {
                    int urlStart = url.Offset;
                    int urlEnd = url.Offset + url.Length;

                    if (offset >= urlStart && end <= urlEnd)
                    {
                        entities.RemoveAt(i);
                        break;
                    }
                }
            }
        }
    }

    private async Task<List<long>> ProcessMessageEntityMentionAsync(string message, IList<IMessageEntity>? entities, Peer toPeer)
    {
        var mentionsAndUserNames = GetMentions(message);
        var mentions = mentionsAndUserNames.mentions;
        var mentionedUserNames = mentionsAndUserNames.userNameList;
        var mentionedPeerIds = new List<long>();

        if (entities?.Count > 0)
        {
            foreach (var messageEntity in entities)
            {
                switch (messageEntity)
                {
                    case TInputMessageEntityMentionName inputMessageEntityMentionName:
                        var userPeer = peerHelper.GetPeer(inputMessageEntityMentionName.UserId);
                        mentionedPeerIds.Add(userPeer.PeerId);
                        break;
                    case TMessageEntityMention messageEntityMention:
                        // The entities are passed by clients, an entity out of the message bounds is ignored
                        if (messageEntityMention.Length > 1 &&
                            MessageContentValidator.IsInBounds(messageEntityMention, message.Length))
                        {
                            mentionedUserNames.Add(message.Substring(messageEntityMention.Offset + 1,
                                messageEntityMention.Length - 1));
                        }
                        break;
                    case TMessageEntityMentionName messageEntityMentionName:
                        mentionedPeerIds.Add(messageEntityMentionName.UserId);
                        break;
                }
            }
        }

        if (mentionedUserNames.Count > 0)
        {
            entities ??= [];
            foreach (var messageEntityMention in mentions)
            {
                entities.Add(messageEntityMention);
            }
        }

        if (toPeer.PeerType == PeerType.Channel)
        {
            if (mentionedUserNames.Count > 0)
            {
                var mentionedUserNameReadModels =
                    await queryProcessor.ProcessAsync(new GetUserNameListByNamesQuery(mentionedUserNames.Distinct().ToList(), PeerType.User));
                mentionedPeerIds.AddRange(mentionedUserNameReadModels.Select(p => p.PeerId));
            }

            if (mentionedPeerIds.Count == 0)
            {
                return mentionedPeerIds;
            }

            var memberUserIds =
                await queryProcessor.ProcessAsync(new GetChannelMemberIdListQuery(toPeer.PeerId, mentionedPeerIds.Distinct().ToList()));

            mentionedPeerIds = memberUserIds.ToList();
        }
        else
        {
            mentionedPeerIds = [];
        }

        return mentionedPeerIds;
    }

    private Task<GetMessageOutput> GetMessagesCoreAsync<TRequest>(TRequest input)
        where TRequest : GetPagedListInput
    {
        var query = objectMapper.Map<TRequest, GetMessagesQuery>(input);
        if (input is SearchGlobalInput searchGlobalInput)
        {
            // Message ids of different peers are unrelated, so searchGlobal pages by (offset_rate, offset_id).
            query.Offset = offsetHelper.GetOffsetInfo(0, 0, input.Limit, 0, 0, input.MinDate, input.MaxDate);
            if (searchGlobalInput.OffsetRate > 0)
            {
                query.OffsetRate = searchGlobalInput.OffsetRate;
                query.OffsetRateId = input.OffsetId > 0 ? input.OffsetId : int.MaxValue;
                query.OffsetPeerId = searchGlobalInput.OffsetPeerId;
            }
        }
        else
        {
            query.Offset = offsetHelper.GetOffsetInfo(input);
        }

        return GetMessagesInternalAsync(query);
    }

    private async Task<(int? Count, int? OffsetIdOffset)> GetPaginationCountsAsync(GetMessagesQuery query,
        IReadOnlyCollection<IMessageReadModel> messageList)
    {
        var offset = query.Offset;
        if (offset == null || query.SortByPtsAscending)
        {
            return (null, null);
        }

        if (query.IsSearchGlobal)
        {
            if (query.OffsetRate == 0 && messageList.Count < offset.Limit)
            {
                return (messageList.Count, null);
            }

            return (await queryProcessor.ProcessAsync(new GetMessagesCountQuery(query)), null);
        }

        if (offset.StartsFromTop && messageList.Count < offset.OlderTake)
        {
            // All matched messages are returned
            return (messageList.Count, 0);
        }

        var count = await queryProcessor.ProcessAsync(new GetMessagesCountQuery(query));
        if (messageList.Count == 0)
        {
            return (count, null);
        }

        // offset_id_offset is the position of messages[0] (the newest returned message) in the whole list
        var newestMessageId = messageList.Max(p => p.MessageId);
        var offsetIdOffset = await queryProcessor.ProcessAsync(new GetMessagesCountQuery(query, newestMessageId));

        return (count, offsetIdOffset);
    }

    public Task<GetMessageOutput> GetPeersAsync(long selfUserId, IReadOnlyCollection<long> users,
        IReadOnlyCollection<long> chats)
    {
        var query = new GetMessagesQuery(selfUserId,
            MessageType.Unknown,
            null,
            null,
            0,
            0,
            null,
            null,
            selfUserId,
            0,
            SortByPtsAscending: true);

        return CreateMessageOutputAsync(query, [], users, chats);
    }

    private async Task<GetMessageOutput> GetMessagesInternalAsync(GetMessagesQuery query,
        IReadOnlyCollection<long>? users = null,
        IReadOnlyCollection<long>? chats = null)
    {
        var messageList = await queryProcessor.ProcessAsync(query);

        return await CreateMessageOutputAsync(query, messageList, users, chats);
    }

    private async Task<GetMessageOutput> CreateMessageOutputAsync(GetMessagesQuery query,
        IReadOnlyCollection<IMessageReadModel> messageList,
        IReadOnlyCollection<long>? users,
        IReadOnlyCollection<long>? chats)
    {
        var userIds = users?.ToHashSet() ?? [];
        var channelIds = chats?.ToHashSet() ?? [];
        userIds.Add(query.SelfUserId);

        AddExtraPeerIds(messageList, userIds, channelIds);
        var userIdList = userIds.ToList();

        var userList = await userAppService.GetListAsync(userIdList);

        var channelList = channelIds.Count == 0
            ? []
            : await channelAppService.GetListAsync(channelIds);

        var contactList = await queryProcessor
            .ProcessAsync(new GetContactListQuery(query.SelfUserId, userIdList));

        var photoIds = new List<long>();
        photoIds.AddRange(channelList.Select(p => p.PhotoId ?? 0));
        photoIds.AddRange(userList.Select(p => p.PersonalPhotoId ?? 0));
        photoIds.AddRange(userList.Select(p => p.ProfilePhotoId ?? 0));
        photoIds.AddRange(userList.Select(p => p.FallbackPhotoId ?? 0));
        photoIds.AddRange(contactList.Select(p => p.PhotoId ?? 0));
        photoIds.RemoveAll(p => p == 0);

        var photoList = await photoAppService.GetListAsync(photoIds);

        IReadOnlyCollection<long> joinedChannelIdList = new List<long>();
        if (channelIds.Count > 0)
        {
            joinedChannelIdList = await queryProcessor
                .ProcessAsync(new GetJoinedChannelIdListQuery(query.SelfUserId, [.. channelIds]));
        }

        IReadOnlyCollection<IChannelMemberReadModel> channelMemberList = new List<IChannelMemberReadModel>();
        if (joinedChannelIdList.Count > 0)
        {
            channelMemberList = await queryProcessor
                .ProcessAsync(
                    new GetChannelMemberListByChannelIdListQuery(query.SelfUserId, joinedChannelIdList.ToList()));
        }

        var pts = query.Pts;
        if (pts == 0 && messageList.Count > 0)
        {
            pts = messageList.Max(p => p.Pts);
        }

        var pollIdList = messageList.Where(p => p.PollId.HasValue).Select(p => p.PollId!.Value).ToList();
        IReadOnlyCollection<IPollReadModel>? pollReadModels = null;
        IReadOnlyCollection<IPollAnswerVoterReadModel>? chosenOptions = null;

        if (pollIdList.Count > 0)
        {
            pollReadModels = await queryProcessor.ProcessAsync(new GetPollsQuery(pollIdList));
            chosenOptions = await queryProcessor
                .ProcessAsync(new GetChosenVoteAnswersQuery(pollIdList, query.SelfUserId));
        }

        var (totalCount, offsetIdOffset) = await GetPaginationCountsAsync(query, messageList);
        var limit = query.Offset?.Limit ?? query.Limit;

        return new GetMessageOutput(channelList,
            channelMemberList,
            contactList,
            joinedChannelIdList,
            messageList,
            userList,
            photoList,
            pollReadModels,
            chosenOptions,
            limit == messageList.Count,
            query.IsSearchGlobal,
            pts,
            query.SelfUserId,
            limit,
            query.Offset
        )
        {
            TotalCount = totalCount,
            OffsetIdOffset = offsetIdOffset
        };
    }

    public (HashSet<long> userIds, HashSet<long> channelIds) GetExtraPeerIds(
        IReadOnlyCollection<IMessageReadModel> messageReadModels)
    {
        var userIds = new HashSet<long>();
        var channelIds = new HashSet<long>();
        AddExtraPeerIds(messageReadModels, userIds, channelIds);

        return (userIds, channelIds);
    }

    private void AddExtraPeerIds(IReadOnlyCollection<IMessageReadModel> messageReadModels, HashSet<long> userIds,
        HashSet<long> channelIds)
    {
        void AddPeerIdIfNeeded(Peer? peer)
        {
            switch (peer?.PeerType)
            {
                case PeerType.Channel:
                    channelIds.Add(peer.PeerId);
                    break;

                case PeerType.User:
                case PeerType.Self:
                    userIds.Add(peer.PeerId);
                    break;
            }
        }

        foreach (var messageReadModel in messageReadModels)
        {
            AddPeerIdIfNeeded(messageReadModel.SendAs);
            AddPeerIdIfNeeded(messageReadModel.FwdHeader?.SavedFromPeer);

            var fwd = messageReadModel.FwdHeader;
            AddPeerIdIfNeeded(fwd?.FromId);
            AddPeerIdIfNeeded(fwd?.SavedFromId);
            AddPeerIdIfNeeded(fwd?.SavedFromPeer);
            AddPeerIdIfNeeded(messageReadModel.SendAs);
            var senderPeer = peerHelper.GetPeer(messageReadModel.SenderPeerId);
            AddPeerIdIfNeeded(senderPeer);

            switch (messageReadModel.ToPeerType)
            {
                case PeerType.Channel:
                    channelIds.Add(messageReadModel.ToPeerId);
                    break;

                case PeerType.User:
                    userIds.Add(messageReadModel.ToPeerId);
                    break;
            }

            switch (messageReadModel.MessageAction)
            {
                case TMessageActionChatAddUser messageActionChatAddUser:
                    foreach (var userId in messageActionChatAddUser.Users)
                    {
                        userIds.Add(userId);
                    }

                    break;

                case TMessageActionChatJoinedByLink messageActionChatJoinedByLink:
                    userIds.Add(messageActionChatJoinedByLink.InviterId);
                    break;

                case TMessageActionChatJoinedByRequest:

                    break;

                case TMessageActionChatDeleteUser messageActionChatDeleteUser:
                    userIds.Add(messageActionChatDeleteUser.UserId);
                    break;
            }
        }
    }
}