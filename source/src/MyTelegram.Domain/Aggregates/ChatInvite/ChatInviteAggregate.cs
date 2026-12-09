namespace MyTelegram.Domain.Aggregates.ChatInvite;

[EnableAutoGeneration]
public class
    ChatInviteAggregate : MyInMemorySnapshotAggregateRoot<ChatInviteAggregate, ChatInviteId, ChatInviteSnapshot>
{
    private readonly ChatInviteState _state = new();

    public ChatInviteAggregate(ChatInviteId id) : base(id, SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);
    }

    public void RevokeChatInvite()
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new ChatInviteReovkedEvent(_state.ChannelId, _state.AdminId, _state.InviteId));
    }

    public void ExportChatInvite(RequestInfo requestInfo, long channelId, long inviteId, string hash, long adminId, string? title,
        bool requestNeeded, int? startDate, int? expireDate, int? usageLimit, bool permanent, int date, bool isBroadcast)
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new ChatInviteExportedEvent(requestInfo, channelId, inviteId, hash, adminId, title, requestNeeded, startDate, expireDate, usageLimit, permanent, date, isBroadcast));
    }

    public void CreateChatInvite(RequestInfo requestInfo, long channelId, long inviteId, string hash, long adminId, string? title,
        bool requestNeeded, int? startDate, int? expireDate, int? usageLimit, bool permanent, int date, bool isBroadcast)
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new ChatInviteCreatedEvent(requestInfo, channelId, inviteId, hash, adminId, title, requestNeeded, startDate,
            expireDate, usageLimit, permanent, date, isBroadcast));
    }

    public void EditChatInvite(RequestInfo requestInfo, long inviteId, string hash, string? newHash, long adminId,
        string? title, bool requestNeeded, int? startDate, int? expireDate, int? usageLimit, bool permanent, bool revoked)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var oldTitle = _state.Title;
        var oldRequestNeeded = _state.RequestNeeded;
        var oldStartDate = _state.StartDate;
        var oldExpireDate = _state.ExpireDate;
        var oldUsageLimit = _state.UsageLimit;
        var oldRevoked = _state.Revoked;
        Emit(new ChatInviteEditedEvent(requestInfo, _state.ChannelId, inviteId, hash, newHash, adminId, title, requestNeeded,
            _state.Date,
            startDate, expireDate, usageLimit, permanent, revoked, _state.Requested, _state.Usage, _state.IsBroadcast,
            oldTitle, oldRequestNeeded, oldStartDate, oldExpireDate, oldUsageLimit, oldRevoked));
    }

    public void ImportChatInvite(RequestInfo requestInfo, ChatInviteRequestState chatInviteRequestState, int date,
        ChatInviteImportType importType = ChatInviteImportType.Normal, int? subscriptionUntilDate = null,
        int topMessageId = 0, int channelHistoryMinId = 0)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        
        var requested = _state.Requested;
        var usage = _state.Usage;
        if (chatInviteRequestState == ChatInviteRequestState.WaitingForApproval)
        {
            requested ??= 0;
            requested++;
        }
        else
        {
            usage ??= 0;
            usage++;
        }


        Emit(new ChatInviteImportedEvent(requestInfo,
            _state.ChannelId,
            _state.AdminId,
            _state.InviteId,
            chatInviteRequestState,
            requested,
            usage,
            _state.Hash,
            date,
            _state.IsBroadcast,
            importType,
            topMessageId,
            channelHistoryMinId));
    }

    public void DeleteExportedInvite(RequestInfo requestInfo)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new ChatInviteDeletedEvent(requestInfo, _state.ChannelId, _state.InviteId));
    }

    //public void HideChatJoinRequest(RequestInfo requestInfo, long userId, bool approved)
    //{
    //    Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
    //}

    protected override Task<ChatInviteSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new ChatInviteSnapshot(
            _state.ChannelId,
            _state.InviteId,
            _state.Hash,
            _state.AdminId,
            _state.Title,
            _state.RequestNeeded,
            _state.Date,
            _state.StartDate,
            _state.ExpireDate,
            _state.UsageLimit,
            _state.Permanent,
            _state.Revoked,
            _state.Usage,
            _state.Requested,
            _state.IsBroadcast
        ));
    }

    protected override Task LoadSnapshotAsync(ChatInviteSnapshot snapshot, ISnapshotMetadata metadata,
        CancellationToken cancellationToken)
    {
        _state.LoadSnapshot(snapshot);
        return Task.CompletedTask;
    }
}