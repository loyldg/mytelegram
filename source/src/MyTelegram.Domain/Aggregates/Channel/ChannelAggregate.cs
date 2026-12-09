namespace MyTelegram.Domain.Aggregates.Channel;

[EnableAutoGeneration]
public partial class ChannelAggregate : MyInMemorySnapshotAggregateRoot<ChannelAggregate, ChannelId, ChannelSnapshot>
{
    private static readonly int[] AllowedSlowModeSeconds = [0, 10, 30, 60, 300, 900, 3600];
    private readonly ChannelState _state = new();

    public ChannelAggregate(ChannelId id) : base(id,
        SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);
    }

    public void TransferCreator(long newCreatorId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var adminList = _state.ChatAdmins.Values.Where(p => p.UserId != _state.CreatorId && p.UserId != newCreatorId).ToList();
        adminList.Add(new ChatAdmin(newCreatorId, true, newCreatorId, ChatAdminRights.GetCreatorRights(), string.Empty));

        Emit(new ChannelCreatorTransferedEvent(_state.ChannelId, newCreatorId, adminList));
    }
    public void RemoveChannelAdmin(long adminUserId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var channelId = _state.ChannelId;
        var adminList = _state.ChatAdmins.Values.Where(p => p.UserId != adminUserId).ToList();

        Emit(new ChannelAdminRemovedEvent(channelId, adminUserId, adminList));
    }

    public void UpdateChannelTopMessageId(int topMessageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new ChannelTopMessageIdUpdatedEvent(_state.ChannelId, topMessageId));
    }

    public void EditCreator(RequestInfo requestInfo, long newCreatorId, bool isNewOwnerChannelMember,
        bool shouldCreatePermanentChatInvite)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.CreatorId != requestInfo.UserId)
        {
            RpcErrors.RpcErrors400.ChatAdminRequired.ThrowRpcError();
        }

        var adminList = _state.ChatAdmins.Values.ToList();
        adminList.RemoveAll(p => p.UserId == requestInfo.UserId);
        adminList.Add(new ChatAdmin(newCreatorId, true, newCreatorId, ChatAdminRights.GetCreatorRights(), string.Empty));
        adminList.Add(new ChatAdmin(newCreatorId, true, requestInfo.UserId, new ChatAdminRights
        {
            PostMessages = true,
            EditMessages = true,
            DeleteMessages = true,
            BanUsers = true,
            Other = true
        }, string.Empty));

        Emit(new ChannelCreatorChangedEvent(requestInfo,
            _state.ChannelId,
            newCreatorId,
            adminList,
            isNewOwnerChannelMember,
            _state.Broadcast,
            _state.TopMessageId,
            shouldCreatePermanentChatInvite));
    }

    public void ToggleJoinToSend(RequestInfo requestInfo, bool enabled)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.ChangeInfo);
        Emit(new ChannelJoinToSendUpdatedEvent(requestInfo, _state.ChannelId, enabled));
    }
    public void ToggleJoinRequest(RequestInfo requestInfo, bool enabled)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.ChangeInfo);
        Emit(new ChannelJoinRequestUpdatedEvent(requestInfo, _state.ChannelId, enabled));
    }
    public void ToggleParticipantsHidden(RequestInfo requestInfo, bool enabled)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.ChangeInfo);
        Emit(new ChannelParticipantsHiddenUpdatedEvent(requestInfo, _state.ChannelId, enabled));
    }

    public void UpdateParticipantCount(int updatedCount)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var newParticipantCount = _state.ParticipantCount + updatedCount;
        Emit(new ChannelParticipantCountChangedEvent(_state.ChannelId, newParticipantCount));
    }

    public void DeleteChannel(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);

        if (_state.CreatorId != requestInfo.UserId)
        {
            RpcErrors.RpcErrors400.ChatAdminRequired.ThrowRpcError();
        }

        var megagroup = !_state.Broadcast;
        Emit(new ChannelDeletedEvent(requestInfo, _state.ChannelId, _state.Broadcast, megagroup, _state.AccessHash, _state.Title));
    }

    public void CheckChannelState(
        RequestInfo requestInfo,
        long senderPeerId,
        int messageId,
        int date,
        MessageSubType messageSubType)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);

        if (_state.IsDeleted)
        {
            RpcErrors.RpcErrors400.ChannelPrivate.ThrowRpcError();
        }

        var admin = _state.GetAdmin(senderPeerId);
        var isCreator = _state.CreatorId == senderPeerId;
        // Sending as the channel itself is only allowed for (anonymous) admins
        var isAdmin = isCreator || admin != null || senderPeerId == _state.ChannelId;

        if (messageSubType != MessageSubType.InviteToChannel)
        {
            if (_state.Broadcast)
            {
                if (!isCreator && (admin == null || !admin.AdminRights.PostMessages))
                {
                    RpcErrors.RpcErrors403.ChatWriteForbidden.ThrowRpcError();
                }
            }
            else if (!isAdmin && _state.GetDefaultBannedRights().SendMessages)
            {
                // Admins are not affected by default banned rights
                RpcErrors.RpcErrors403.ChatWriteForbidden.ThrowRpcError();
            }
        }

        // Slow mode is checked per user before sending (see SlowModeAppService)

        int views = _state.Broadcast ? 1 : 0;
        Emit(new CheckChannelStateCompletedEvent(
            requestInfo,
            senderPeerId,
            messageId,
            date,
            _state.Broadcast,
            views,
            _state.LinkedChannelId));
    }

    public void CreateChannel(RequestInfo requestInfo,
        long channelId,
        long creatorId,
        bool broadcast,
        bool megaGroup,
        string title,
        string? about,
        long accessHash,
        int date,
        long randomId,
        IMessageAction messageAction,
        long? photoId,
        bool autoCreateFromChat = false,
        List<long>? memberUserIds = null
        )
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new ChannelCreatedEvent(requestInfo,
            channelId,
            creatorId,
            broadcast,
            megaGroup,
            title,
            about,
            accessHash,
            date,
            randomId,
            messageAction,
            photoId,
            autoCreateFromChat,
            memberUserIds ?? []
        ));
    }

    public void EditChannelAbout(RequestInfo requestInfo,
        long selfUserId,
        string? about)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.ChangeInfo);
        //CheckBannedRights(requestInfo, _state.GetDefaultBannedRights().ChangeInfo);

        if (about?.Length > MyTelegramConsts.ChatAboutMaxLength)
        {
            RpcErrors.RpcErrors400.ChatAboutTooLong.ThrowRpcError();
        }

        string? oldAbout = _state.About;
        Emit(new ChannelAboutEditedEvent(requestInfo, _state.ChannelId, oldAbout, about));
    }

    public void EditChannelAdmin(RequestInfo requestInfo,
        long promotedBy,
        bool canEdit,
        long userId,
        bool isChannelMember,
        ChatAdminRights adminRights,
        string rank,
        int date,
        bool shouldCreatePermanentChatInvite
    )
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.AddAdmins);

        // The rights of the creator can not be changed, the creator can only change his own rank/anonymous flag
        if (userId == _state.CreatorId)
        {
            if (requestInfo.UserId != _state.CreatorId)
            {
                RpcErrors.RpcErrors400.UserCreator.ThrowRpcError();
            }

            var creatorRights = ChatAdminRights.GetCreatorRights();
            creatorRights.Anonymous = adminRights.Anonymous;
            adminRights = creatorRights;
        }

        // flags value==0 means no rights(should remove member from admin list)
        var removeAdminFromList = adminRights.GetFlags().ToInt32() == 0;
        var isNewAdmin = !_state.ChatAdmins.ContainsKey(userId);

        // Only check the admin count limit when adding a new admin
        if (isNewAdmin && !removeAdminFromList && _state.ChatAdmins.Count >= MyTelegramConsts.ChannelAdminMaxCount)
        {
            RpcErrors.RpcErrors400.AdminsTooMuch.ThrowRpcError();
        }

        // A non-creator admin can only edit admins promoted by himself
        if (!isNewAdmin && requestInfo.UserId != _state.CreatorId &&
            _state.GetAdmin(userId)?.PromotedBy != requestInfo.UserId)
        {
            RpcErrors.RpcErrors400.UserAdminInvalid.ThrowRpcError();
        }
        var isBroadcast = _state.Broadcast;
        var oldAdmin = _state.GetAdmin(userId);
        var isCreator = userId == _state.CreatorId;

        Emit(new ChannelAdminRightsEditedEvent(requestInfo,
            _state.ChannelId,
            promotedBy,
            canEdit,
            userId,
            isChannelMember,
            isNewAdmin,
            adminRights,
            rank,
            removeAdminFromList,
            date,
            isBroadcast,
            shouldCreatePermanentChatInvite,
            oldAdmin,
            isCreator
        ));
    }

    public void EditChannelDefaultBannedRights(RequestInfo requestInfo,
        ChatBannedRights defaultBannedRights,
        long selfUserId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.BanUsers);
        if (_state.Broadcast)
        {
            RpcErrors.RpcErrors400.MegagroupRequired.ThrowRpcError();
        }

        var oldDefaultBannedRights = _state.DefaultBannedRights;
        Emit(new ChannelDefaultBannedRightsEditedEvent(requestInfo, oldDefaultBannedRights, defaultBannedRights, _state.ChannelId));
    }

    public void EditChannelPhoto(RequestInfo requestInfo,
        long? photoId,
        IMessageAction messageAction,
        long randomId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.ChangeInfo);
        var oldPhotoId = _state.PhotoId;
        Emit(new ChannelPhotoEditedEvent(requestInfo,
            _state.ChannelId,
            _state.Broadcast,
            oldPhotoId,
            photoId,
            messageAction,
            _state.LinkedChannelId,
            randomId
            ));
    }

    public void EditChannelTitle(RequestInfo requestInfo,
        string title,
        IMessageAction messageAction,
        long randomId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.ChangeInfo);
        var oldTitle = _state.Title;
        Emit(new ChannelTitleEditedEvent(requestInfo,
            _state.ChannelId,
            _state.Broadcast,
            oldTitle,
            title,
            _state.LinkedChannelId,
            messageAction,
            randomId
            ));
    }

    public void IncrementParticipantCount()
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var newParticipantCount = _state.ParticipantCount + 1;
        Emit(new IncrementParticipantCountEvent(_state.ChannelId, newParticipantCount));
    }

    public void ReadChannelLatestNonBotOutboxMessage(
        RequestInfo requestInfo,
        string sourceCommandId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new ReadChannelLatestNoneBotOutboxMessageEvent(
            requestInfo,
            _state.LatestNonBotSenderPeerId,
            _state.LatestNonBotSenderMessageId,
            sourceCommandId));
    }

    public void SetDiscussionGroup(RequestInfo requestInfo,
        long broadcastChannelId,
        long? groupChannelId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, r => r.ChangeInfo);
        if (!_state.Broadcast)
        {
            RpcErrors.RpcErrors400.BroadcastIdInvalid.ThrowRpcError();
        }

        if (_state.LinkedChannelId == groupChannelId)
        {
            RpcErrors.RpcErrors400.LinkNotModified.ThrowRpcError();
        }

        var oldGroupChannelId = _state.LinkedChannelId;
        Emit(new DiscussionGroupUpdatedEvent(requestInfo, broadcastChannelId, groupChannelId, oldGroupChannelId));
    }

    [DoNotInheritRequestCommand]
    public void SetLinkedChannelId(RequestInfo requestInfo, long? linkedChannelId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (linkedChannelId.HasValue && !_state.Broadcast)
        {
            // Linking a supergroup as the discussion group of a channel
            CheckAdminRights(requestInfo, r => r.ChangeInfo);
            if (_state.LinkedChannelId.HasValue && _state.LinkedChannelId != linkedChannelId)
            {
                RpcErrors.RpcErrors400.MegagroupIdInvalid.ThrowRpcError();
            }

            if (_state.PreHistoryHidden)
            {
                RpcErrors.RpcErrors400.MegagroupPrehistoryHidden.ThrowRpcError();
            }
        }

        var oldLinkedChannelId = _state.LinkedChannelId;
        Emit(new LinkedChannelChangedEvent(requestInfo, _state.ChannelId, linkedChannelId, oldLinkedChannelId));
    }

    public void SetPinnedMsgId(int pinnedMsgId,
        bool pinned)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new NewMsgIdPinnedEvent(pinnedMsgId, pinned));
    }

    public void SetChannelPts(long senderPeerId,
        int pts,
        int messageId,
        int date)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new SetChannelPtsEvent(senderPeerId, pts, messageId, date));
    }

    public void ToggleChannelNoForwards(RequestInfo requestInfo, bool enabled)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        // Only the owner can toggle the content protection of a channel
        CheckAdminRights(requestInfo, _ => false);
        if (_state.NoForwards == enabled)
        {
            RpcErrors.RpcErrors400.ChatNotModified.ThrowRpcError();
        }

        Emit(new ChannelNoForwardsChangedEvent(requestInfo, _state.ChannelId, enabled));
    }

    public void TogglePreHistoryHidden(RequestInfo requestInfo,
        bool hidden,
        long selfUserId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(selfUserId, r => r.ChangeInfo, RpcErrors.RpcErrors400.ChatAdminRequired);
        // The history of a discussion group must stay visible to commenters
        if (hidden && !_state.Broadcast && _state.LinkedChannelId.HasValue)
        {
            RpcErrors.RpcErrors400.ChatLinkExists.ThrowRpcError();
        }

        Emit(new PreHistoryHiddenChangedEvent(requestInfo, _state.ChannelId, hidden));
    }

    public void ToggleSignature(RequestInfo requestInfo, bool signatureEnabled, bool profilesEnabled)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, rights => rights.ChangeInfo);
        // Signatures only exist in broadcast channels
        if (!_state.Broadcast)
        {
            RpcErrors.RpcErrors400.ChannelInvalid.ThrowRpcError();
        }

        // Author profiles are a part of the signatures and can not be enabled without them
        profilesEnabled &= signatureEnabled;
        var profilesEnabledChanged = _state.SignatureProfilesEnabled != profilesEnabled;
        var signatureEnabledChanged = _state.SignatureEnabled != signatureEnabled;
        if (!profilesEnabledChanged && !signatureEnabledChanged)
        {
            RpcErrors.RpcErrors400.ChatNotModified.ThrowRpcError();
        }

        Emit(new ChannelSignatureChangedEvent(requestInfo, _state.ChannelId, signatureEnabled, profilesEnabled, signatureEnabledChanged, profilesEnabledChanged));
    }

    public void ToggleSlowMode(RequestInfo requestInfo,
        int seconds,
        long selfUserId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        // Slow mode requires the ban users admin right
        CheckAdminRights(selfUserId, r => r.BanUsers, RpcErrors.RpcErrors400.ChatAdminRequired);
        if (_state.Broadcast)
        {
            RpcErrors.RpcErrors400.MegagroupRequired.ThrowRpcError();
        }

        if (!AllowedSlowModeSeconds.Contains(seconds))
        {
            RpcErrors.RpcErrors400.SecondsInvalid.ThrowRpcError();
        }

        var oldSeconds = _state.SlowModeSeconds;
        Emit(new SlowModeChangedEvent(requestInfo, _state.ChannelId, seconds, oldSeconds));
    }

    public void UpdateChannelColor(RequestInfo requestInfo, PeerColor color, long? backgroundEmojiId, bool forProfile)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        CheckAdminRights(requestInfo, rights => rights.ChangeInfo);
        var oldColor = forProfile ? _state.ProfileColor : _state.Color;
        Emit(new ChannelColorUpdatedEvent(requestInfo, _state.ChannelId, color, backgroundEmojiId, forProfile, oldColor));
    }

    public void UpdateChannelUserName(RequestInfo requestInfo,
            string userName)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        string? oldUserName = _state.UserName;
        Emit(new ChannelUserNameChangedEvent(requestInfo,
            _state.ChannelId,
            userName,
            oldUserName));
    }

    protected override Task<ChannelSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new ChannelSnapshot(_state.Broadcast,
            _state.ChannelId,
            _state.AccessHash,
            _state.Title,
            _state.CreatorId,
            _state.PhotoId,
            _state.PreHistoryHidden,
            _state.MaxMessageId,
            _state.LatestNonBotSenderPeerId,
            _state.LatestNonBotSenderMessageId,
            _state.DefaultBannedRights,
            _state.SlowModeSeconds,
            _state.LastSendDate,
            _state.ChatAdmins.Select(p => p.Value).ToList(),
            _state.PinnedMsgId,
            _state.Photo,
            _state.LinkedChannelId,
            _state.UserName,
            _state.NoForwards,
            _state.IsFirstChatInviteCreated,
            _state.RequestsPending,
            _state.RecentRequesters?.ToList() ?? [],
            _state.SignatureEnabled,
            _state.ParticipantCount,
            _state.Color,
            _state.HasLink,
            _state.IsDeleted,
            _state.TopMessageId,
            _state.ParticipantsHidden,
            _state.JoinRequest,
            _state.About
            
        ));
    }
    protected override Task LoadSnapshotAsync(ChannelSnapshot snapshot,
        ISnapshotMetadata metadata,
        CancellationToken cancellationToken)
    {
        _state.LoadFromSnapshot(snapshot);
        return Task.CompletedTask;
    }
    private void CheckAdminRights(RequestInfo requestInfo, Func<ChatAdminRights, bool> rightsToCheck,
        RpcError? rpcError = null /*string errorMessage = RpcErrorMessages.ChatAdminRequired*/)
    {
        CheckAdminRights(requestInfo.UserId, rightsToCheck, rpcError);
    }

    private void CheckAdminRights(long userId, Func<ChatAdminRights, bool> rightsToCheck,
        RpcError? rpcError = null /*string errorMessage = RpcErrorMessages.ChatAdminRequired*/)
    {
        if (_state.IsDeleted)
        {
            RpcErrors.RpcErrors400.ChannelPrivate.ThrowRpcError();
        }

        if (_state.CreatorId != userId)
        {
            var admin = _state.GetAdmin(userId);

            if (admin == null)
            {
                (rpcError ?? RpcErrors.RpcErrors400.ChatAdminRequired).ThrowRpcError();
            }

            if (admin!.UserId != _state.CreatorId)
            {
                var rights = rightsToCheck(admin.AdminRights);
                if (!rights)
                {
                    (rpcError ?? RpcErrors.RpcErrors400.ChatAdminRequired).ThrowRpcError();
                }
            }
        }
    }

    private void CheckBannedRights(RequestInfo requestInfo, bool bannedRights, RpcError? rpcError = null)
    {
        if (_state.IsDeleted)
        {
            RpcErrors.RpcErrors400.ChannelPrivate.ThrowRpcError();
        }

        CheckBannedRights(requestInfo.UserId, bannedRights, rpcError);
    }

    private void CheckBannedRights(long userId, bool bannedRights,
        RpcError? rpcError = null /*string errorMessage = RpcErrorMessages.ChatAdminRequired*/)
    {
        if (_state.CreatorId != userId)
        {
            if (bannedRights)
            {
                (rpcError ?? RpcErrors.RpcErrors400.ChatAdminRequired).ThrowRpcError();
            }
        }
    }
}