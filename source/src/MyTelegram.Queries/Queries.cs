namespace MyTelegram.Queries;

public record GetPagedListQuery(int Skip, int Limit);

public record GetAllDraftQuery(long OwnerPeerId) : IQuery<IReadOnlyCollection<IDraftReadModel>>;

public record GetAllUserNameQuery(
    int Skip,
    int Limit) : IQuery<IReadOnlyCollection<IUserNameReadModel>>;

//public record GetBotByBotUserIdQuery(long BotUserId) : IQuery<IBotReadModel?>;

public record GetBotsByChannelIdQuery(long ChannelId) : IQuery<IReadOnlyCollection<long>>;

public record GetChannelByChannelIdListQuery(IList<long> ChannelIdList)
    : IQuery<IReadOnlyCollection<IChannelReadModel>>;

public record GetChannelByIdQuery(long ChannelId) : IQuery<IChannelReadModel?>;

public record GetChannelFullByIdQuery(long ChannelId) : IQuery<IChannelFullReadModel?>;

public record GetChannelIdListByMemberUserIdQuery(long MemberUserId) : IQuery<IReadOnlyCollection<long>>;

public record GetChannelIdListByUserIdQuery(long UserId) : IQuery<IReadOnlyCollection<long>>;

public record GetChannelMemberByUserIdQuery(
    long ChannelId,
    long UserId) : IQuery<IChannelMemberReadModel?>;

public record GetChannelMemberListByChannelIdListQuery(
    long MemberUserId,
    List<long> ChannelIdList) : IQuery<IReadOnlyCollection<IChannelMemberReadModel>>;

public record GetChannelMembersByChannelIdQuery(
    long ChannelId,
    List<long> MemberUserIdList,
    //bool? Kicked,
    int Offset,
    int Limit,
    bool OnlyAdmin = false,
    bool OnlyBots = false,
    bool OnlyKicked = false,
    bool OnlyBanned = false,
    string? Keyword = null
    )
    : IQuery<IReadOnlyCollection<IChannelMemberReadModel>>;

public record GetChannelPushUpdatesBySeqNoQuery(
    List<long> ChannelIdList,
    long SeqNo,
    int Limit) : IQuery<IReadOnlyCollection<IPushUpdatesReadModel>>;
public record GetChatInvitesQuery(
    bool Revoked,
    long PeerId,
    long AdminId,
    int? OffsetDate,
    string OffsetLink,
    int Limit)
    : IQuery<IReadOnlyCollection<IChatInviteReadModel>>;

public record GetChosenVoteAnswersQuery(List<long> PollIds, long VoterPeerId)
    : IQuery<IReadOnlyCollection<IPollAnswerVoterReadModel>>;

public record GetContactListQuery(long SelfUserId, List<long> TargetUserIdList)
    : IQuery<IReadOnlyCollection<IContactReadModel>>;

public record GetContactListBySelfIdAndTargetUserIdQuery(long SelfUserId, long TargetUserId)
    : IQuery<IReadOnlyCollection<IContactReadModel>>;

public record GetContactQuery(
    long SelfUserId,
    long TargetUserId) : IQuery<IContactReadModel?>;

public record GetContactsByUserIdQuery(long UserId) : IQuery<IReadOnlyCollection<IContactReadModel>>;

public record GetContactUserIdListQuery(long SelfUserId) : IQuery<IReadOnlyCollection<long>>;

public record GetContactUserIdListByTargetUserIdListQuery(long SelfUserId, List<long> TargetUserIdList)
    : IQuery<IReadOnlyCollection<long>>;

public record GetContactsByPhonesQuery(long SelfUserId, List<string> Phones)
    : IQuery<IReadOnlyCollection<IContactReadModel>>;

//public record GetDeviceByAuthKeyIdQuery(long AuthKeyId) : IQuery<IDeviceReadModel?>;

//public record GetDeviceByHashQuery(long UserId, long Hash) : IQuery<IDeviceReadModel?>;

//public record GetDeviceByUserIdQuery(long UserId) : IQuery<IReadOnlyCollection<IDeviceReadModel>>;

public record GetDialogByIdQuery(string Id) : IQuery<IDialogReadModel?>;

public record GetDialogFilterByIdQuery(long OwnerUserId, int FolderId) : IQuery<IDialogFilterReadModel?>;
public record GetDialogFiltersQuery(long OwnerUserId) : IQuery<IReadOnlyCollection<IDialogFilterReadModel>>;

public record GetDialogsQuery(
    long OwnerId,
    bool? Pinned,
    int? OffsetDate,
    OffsetInfo Offset,
    int Limit,
    List<long>? PeerIdList,
    int? FolderId
)
    : IQuery<IReadOnlyCollection<IDialogReadModel>>;

public record GetDialogsByFolderIdQuery(long OwnerUserId, int FolderId) : IQuery<IReadOnlyCollection<Peer>>;

public record GetDiscussionMessageQuery(
    bool GetDiscussionMessageFromPostChannel,
    long SavedFromPeerId,
    int SavedFromMessageId) : IQuery<IMessageReadModel?>;

public record GetJoinedChannelIdListQuery(
    long MemberUserId,
    List<long> ChannelIdList) : IQuery<IReadOnlyCollection<long>>;

public record GetAllJoinedChannelIdListQuery(long SelfUserId) : IQuery<IReadOnlyCollection<long>>;

public record GetKickedChannelMembersQuery(
    long ChannelId,
    int Offset,
    int Limit) : IQuery<IReadOnlyCollection<IChannelMemberReadModel>>;

public record GetLatestAppCodeQuery(
    string PhoneNumber,
    string PhoneCodeHash) : IQuery<IAppCodeReadModel?>;

public record GetLinkedChannelIdQuery(long ChannelId) : IQuery<long?>;

public record GetSendAsQuery(long SelfUserId) : IQuery<IReadOnlyCollection<IChannelReadModel>>;

public record GetSendAsPeerIdQuery(long CreatorUserId, long LinkedChannelId) : IQuery<long?>;

public record GetMegaGroupByUserIdQuery(long UserId) : IQuery<IReadOnlyCollection<IChannelReadModel>>;

public record GetMessageByIdQuery(string Id) : IQuery<IMessageReadModel?>;

public record GetMessageByPeerIdAndMessageIdQuery(long OwnerPeerId, int MessageId) : IQuery<IMessageReadModel?>;

public record GetMessageIdListQuery(
    long OwnerPeerId,
    long ToPeerId,
    int MaxMessageId,
    int Limit)
    : IQuery<List<int>>;

//public record GetMessageReactionListQuery(
//    long SelfUserId,
//    long ToPeerId,
//    int MessageId,
//    long? ReactionId,
//    int? Offset,
//    int Limit)
//    : IQuery<IReadOnlyCollection<IUserReactionReadModel>>;

public record GetMessagesByIdListQuery(IList<string> MessageIdList) : IQuery<IReadOnlyCollection<IMessageReadModel>>;

public record GetMessagesByMessageIdListQuery(List<int> MessageIdList) : IQuery<IReadOnlyCollection<IMessageReadModel>>;

public record GetMessagesByUserIdQuery(
    long OwnerPeerId,
    long ToPeerId) : IQuery<IReadOnlyCollection<IMessageReadModel>>;


public record GetMessagesQuery(
    long OwnerPeerId,
    MessageType MessageType,
    string? Q,
    List<int>? MessageIdList,
    int ChannelHistoryMinId,
    int Limit,
    OffsetInfo? Offset,
    Peer? Peer,
    long SelfUserId,
    int Pts,
    int ReplyToMsgId = 0,
    List<long>? JoinedChannelIdList = null,
    MessageActionType? MessageActionType = null,
    bool BroadcastsOnly = false,
    bool GroupsOnly = false,
    bool UsersOnly = false,
    int? TopMsgId = null,
    List<long>? Tokens = null,
    bool SortByPtsAscending = false,
    MessageSearchFilterType SearchFilter = MessageSearchFilterType.None,
    long FromPeerId = 0,
    bool HasFolderFilter = false,
    List<long>? FolderUserPeerIds = null,
    List<long>? ExcludedFolderUserPeerIds = null,
    bool MediaOnly = false)
    : IQuery<IReadOnlyCollection<IMessageReadModel>>
{
    public bool IsSearchGlobal { get; set; }
    public OffsetInfo? Offset { get; set; } = Offset;

    /// <summary>
    /// messages.searchGlobal cursor: the date (next_rate) of the last returned message
    /// </summary>
    public int OffsetRate { get; set; }

    /// <summary>
    /// messages.searchGlobal cursor: the id of the last returned message, used to break ties of <see cref="OffsetRate"/>
    /// </summary>
    public int OffsetRateId { get; set; }

    /// <summary>
    /// messages.searchGlobal cursor: the peer id of the last returned message, used to break ties of <see cref="OffsetRate"/>
    /// </summary>
    public long OffsetPeerId { get; set; }
}

/// <summary>
/// Counts the messages matching <paramref name="Query"/> (including min_id/max_id/min_date/max_date bounds), ignoring the pagination window.
/// When <paramref name="GreaterThanMessageId"/> is greater than 0, only messages with a greater id are counted.
/// </summary>
public record GetMessagesCountQuery(GetMessagesQuery Query, int GreaterThanMessageId = 0) : IQuery<int>;
public record GetMessageViewsQuery(
    long ChannelId,
    List<int> MessageIdList) : IQuery<IReadOnlyCollection<MessageView>>;

public record GetPeerNotifySettingsByIdQuery(string Id) : IQuery<IPeerNotifySettingsReadModel>;

public record GetPollAnswerVotersQuery(long PollId, long VoterPeerId)
    : IQuery<IReadOnlyCollection<IPollAnswerVoterReadModel>>;

public record GetPollVotesQuery(long PollId, string? Option, int Skip, int Limit)
    : IQuery<IReadOnlyCollection<IPollAnswerVoterReadModel>>;

public record GetPollIdByMessageIdQuery(long PeerId, int MessageId, long? OwnerPeerId = null) : IQuery<long?>;

public record GetPollQuery(/*long ToPeerId,*/ long PollId) : IQuery<IPollReadModel?>;

public record GetPollsQuery(List<long> PollIds) : IQuery<IReadOnlyCollection<IPollReadModel>>;
public record GetReadHistoryMessageQuery(
    long OwnerPeerId,
    int MessageId,
    long ToPeerId) : IQuery<IMessageReadModel?>;

public record GetReadingHistoryQuery(
    long TargetPeerId,
    long MessageId) : IQuery<IReadOnlyCollection<long>>;

public record GetRepliesQuery(
    long ChannelId,
    IList<int> MessageIds) : IQuery<IReadOnlyCollection<IReplyReadModel>>;

public record GetReplyQuery(
    long ChannelId,
    int SavedFromMsgId) : IQuery<IReplyReadModel?>;

public record GetRpcResultByIdQuery(string Id) : IQuery<IRpcResultReadModel?>;
public record GetRpcResultListQuery(int ExpirationDate, int Limit) : IQuery<IReadOnlyCollection<RpcResultSimpleItem>>;

public record RpcResultSimpleItem(long UserId, long ReqMsgId);

public record GetUserByIdQuery(long UserId) : IQuery<IUserReadModel?>;

public record GetUserByPhoneNumberQuery(string PhoneNumber) : IQuery<IUserReadModel?>;

public record GetUserNameByIdQuery(string UserName) : IQuery<IUserNameReadModel?>;

public record GetUserNameByNameQuery(string Name) : IQuery<IUserNameReadModel?>;

public record GetUsersByUserIdListQuery(List<long> UserIdList) : IQuery<IReadOnlyCollection<IUserReadModel>>;

public record MessageView
{
    public int MessageId { get; set; }
    public int Views { get; set; }
}

public record SearchContactQuery(
    long SelfUserId,
    string Keyword) : IQuery<IReadOnlyCollection<IContactReadModel>>;

public record SearchUserByKeywordQuery(
    string Keyword,
    int Limit) : IQuery<IReadOnlyCollection<IUserReadModel>>;

public record SearchUserNameQuery(string Keyword) : IQuery<IReadOnlyCollection<IUserNameReadModel>>;

public record GetMessageIdListByUserIdQuery(long ChannelId, long SenderUserId, int Limit)
    : IQuery<IReadOnlyCollection<int>>;

public record GetMessageIdListByChannelIdQuery(long ChannelId, int Limit, int MaxId = 0) : IQuery<IReadOnlyCollection<int>>;

public record GetForumMessagesQuery(long ChannelId, List<int> MessageIds)
    : IQuery<IReadOnlyCollection<IMessageReadModel>>;

public record GetMessageReadParticipantsQuery(long SelfUserId, long TargetPeerId, long MessageId)
    : IQuery<IReadOnlyCollection<IReadingHistoryReadModel>>;

public record GetPeerSettingsQuery(long SelfUserId, long PeerId) : IQuery<IPeerSettingsReadModel?>;

public record GetPhotosByUserIdQuery(long UserId, IList<long> PhotoIds) : IQuery<IReadOnlyCollection<IPhotoReadModel>>;

public record GetUserProfilePhotosQuery(long UserId, int Offset, int Limit) : IQuery<IReadOnlyCollection<IPhotoReadModel>>;

public record GetUsersByPhoneNumberListQuery(List<string> PhoneNumbers) : IQuery<IReadOnlyCollection<IUserReadModel>>;

public record GetMaxMessageByChatIdQuery(long SelfUserId, long ChatId) : IQuery<int>;
public record GetMinMessageIdQuery(long SelfUserId) : IQuery<int>;
public record GetMaxMessageIdByPeerIdQuery(long PeerId) : IQuery<int>;

public record GetChatAdminListByChannelIdQuery(long PeerId, int Skip, int Limit)
    : IQuery<IReadOnlyCollection<IChatAdminReadModel>>;

public record GetChatAdminListQuery(int Skip, int Limit) : IQuery<IReadOnlyCollection<IChatAdminReadModel>>;

public record GetAdminLogListQuery(long ChannelId, List<AdminLogEventAction> ActionTypes, int Skip, int Limit) : IQuery<
    IReadOnlyCollection<IChannelAdminLogEventReadModel>>;

public record AdminWithInvites(long AdminId, int InvitesCount, int RevokedInvitesCount);

public record GetAdminInvitesQuery(long ChannelId) : IQuery<IReadOnlyCollection<AdminWithInvites>>;

public record GetChatInviteQuery(long PeerId, string Link) : IQuery<IChatInviteReadModel?>;

public record GetChatInviteByLinkQuery(string Link) : IQuery<IChatInviteReadModel?>;

public record GetRevokedChatInvitesQuery(long PeerId, long AdminId) : IQuery<IReadOnlyCollection<IChatInviteReadModel>>;

//public record GetChatInviteImportersQuery(
//    long PeerId,
//    ChatInviteRequestState? ChatInviteRequestState,
//    int? InviteId,
//    int OffsetDate,
//    long OffsetUserId,
//    string? Q,
//    int Limit) : IQuery<IReadOnlyCollection<IChatInviteImporterReadModel>>;

public record GetUserNameListByNamesQuery(List<string> UserNames, PeerType? PeerType = null)
    : IQuery<IReadOnlyCollection<IUserNameReadModel>>;

public record GetUnreadMentionedMessageIdListQuery(
    long OwnerUserId,
    long ToPeerId,
    OffsetInfo? Offset,
    int Skip,
    int Limit) : GetPagedListQuery(Skip, Limit), IQuery<IReadOnlyCollection<int>>;

public record GetRpcResultQuery(long UserId, long ReqMsgId) : IQuery<IRpcResultReadModel?>;

public record GetUpdatesQuery(
    long SelfUserId,
    long PeerId,
    int MinPts,
    int Date,
    int Limit) : IQuery<IReadOnlyCollection<IUpdatesReadModel>>;

public record GetChannelUpdatesByGlobalSeqNoQuery(List<long> ChannelIdList, long MinGlobalSeqNo, int Limit)
    : IQuery<IReadOnlyCollection<IUpdatesReadModel>>;

public record GetUpdatesByGlobalSeqNoQuery(long UserId, long MinGlobalSeqNo)
    : IQuery<IReadOnlyCollection<IUpdatesReadModel>>;

public record GetReplyToMsgIdListQuery(Peer ToPeer, long SelfUserId, int? ReplyToMsgId)
    : IQuery<IReadOnlyCollection<ReplyToMsgItem>?>;

public record GetPermanentChatInviteQuery(long ChannelId, long AdminUserId) : IQuery<IChatInviteReadModel?>;

public record GetChannelMaxMessageIdQuery(long ChannelId) : IQuery<int>;

public record GetMaxUserIdQuery : IQuery<long>;

public record GetUnreadCountQuery(long OwnerUserId, long ToPeerId, int MaxMessageId) : IQuery<int>;

/// <summary>
/// The latest incoming message of the owner's private dialog in (MinMessageId, MaxMessageId].
/// </summary>
public record GetLatestIncomingMessageQuery(long OwnerUserId, long ToPeerId, int MinMessageId, int MaxMessageId) : IQuery<IMessageReadModel?>;

/// <summary>
/// The sender user ids of the latest channel messages in (MinMessageId, MaxMessageId], at most Limit messages.
/// </summary>
public record GetChannelMessageSenderUserIdsQuery(long ChannelId, int MinMessageId, int MaxMessageId, int Limit) : IQuery<IReadOnlyCollection<long>>;

public record GetGlobalPrivacySettingsQuery(long UserId) : IQuery<GlobalPrivacySettings?>;

public record GetGlobalPrivacySettingsListQuery(List<long> UserIds)
    : IQuery<IReadOnlyDictionary<long, GlobalPrivacySettings?>>;

public record GetOutboxReadDateQuery(long UserId, int MessageId, Peer ToPeer) : IQuery<int>;

public record GetChatAdminQuery(long PeerId, long AdminId) : IQuery<IChatAdminReadModel?>;

public record GetChatInviteImporterQuery(long PeerId, long UserId) : IQuery<IChatInviteImporterReadModel?>;

public record GetChatInviteImporterListForApprovalQuery(long PeerId, long InviteId)
    : IQuery<IReadOnlyCollection<IChatInviteImporterReadModel>>;

public record GetAdminedPublicChannelIdsQuery(long UserId) : IQuery<IReadOnlyCollection<long>>;

public record GetAdminedPublicChannelsQuery(long UserId) : IQuery<IReadOnlyCollection<IChannelReadModel>>;

public record GetFirstInboxMessageIdByMessageIdListQuery(long UserId, long ChannelId, List<int> MessageIds) : IQuery<int?>;

public record GetCommentsMessageIdListQuery(long ChannelId, List<int> MessageIds) : IQuery<IReadOnlyCollection<int>>;

public record GetTopMessageIdQuery(long OwnerPeerId, long ToPeerId, List<int> MessageIds) : IQuery<int>;

public record GetTopMessageQuery(long OwnerPeerId, List<int> MessageIds) : IQuery<IMessageReadModel?>;

//public record GetSenderTopMessageIdQuery(long SenderUserId,)
public record GetMessageItemListToBeDeletedQuery(long OwnerPeerId, List<int> MessageIds, bool Revoke)
    : IQuery<IReadOnlyCollection<MessageItemToBeDeleted>>;

public record GetMessageItemListToBeDeletedQuery2(long OwnerPeerId, long ToPeerId, int MaxId, int Limit, bool Revoke,
    int? MinDate = null, int? MaxDate = null)
    : IQuery<IReadOnlyCollection<MessageItemToBeDeleted>>;

public record GetPhoneCallHistoryToBeDeletedQuery(long UserId, int Limit, bool Revoke)
    : IQuery<IReadOnlyCollection<MessageItemToBeDeleted>>;

public record GetPinnedMessageListQuery(
    long RequestUserId,
    Peer ToPeer,
    bool IncludeOtherParticipantMessages,
    int Limit) : IQuery<IReadOnlyCollection<SimpleMessageItem>>;

public record GetSimpleMessageListQuery(
    long OwnerPeerId,
    Peer ToPeer,
    List<int>? MessageIds,
    bool? Pinned,
    bool IncludeOtherParticipantMessages,
    int Limit,
    int? TopMsgId = null,
    long? SavedPeerId = null,
    bool? OtherParticipantPinned = null) : IQuery<IReadOnlyCollection<SimpleMessageItem>>;

public record GetPushDevicesQuery(long UserId) : IQuery<IReadOnlyCollection<IPushDeviceReadModel>>;

public record GetChannelMemberListQuery(long ChannelId) : IQuery<IReadOnlyCollection<long>>;

public record GetChannelTopMessageIdQuery(long ChannelId) : IQuery<int?>;

public record GetLastReceivedMessageDateQuery(long OwnerUserId, long SenderUserId, int LatestReceiveMessageDate)
    : IQuery<int?>;

public record GetChannelUserNameByChannelIdQuery(long ChannelId) : IQuery<string?>;

public record GetAutoDeleteMessagesQuery(int MinDate, int Skip, int Limit) : IQuery<IReadOnlyCollection<AutoDeleteMessageItem>>;
public record GetCommonChatCountQuery(long SelfUserId, long TargetUserId) : IQuery<int>;
public record GetCommonChatChannelIdsQuery(long SelfUserId, long TargetUserId, long MaxId, int Limit) : IQuery<IReadOnlyCollection<long>>;

public record GetUserProfilePhotoIdQuery(long UserId) : IQuery<long?>;
public record GetTotalContactCountQuery : IQuery<int>;
public record GetAllContactsQuery(int Skip, int Limit) : IQuery<IReadOnlyCollection<IContactReadModel>>;
public record GetAllLanguagesQuery : IQuery<IReadOnlyCollection<ILanguageReadModel>>;
public record GetAllLanguageTextsQuery : IQuery<IReadOnlyCollection<ILanguageTextReadModel>>;
public record GetChatsToSendQuery(long UserId) : IQuery<IReadOnlyCollection<long>>;
public record GetMessageSenderUserIdListQuery(long ChannelId, List<int> MessageIds) : IQuery<IReadOnlyCollection<long>>;
public record GetPendingRequestsCountQuery(long ChannelId) : IQuery<int>;
public record GetRecentRequestUserIdListQuery(long ChannelId, int Limit) : IQuery<IReadOnlyCollection<long>>;
public record GetChatInviteImportersQuery(long ChannelId,
    ChatInviteRequestState? ChatInviteRequestState,
    long? InviteId,
    int? OffsetDate,
    long? OffsetUserId,
    string? Q,
    int Limit) : IQuery<IReadOnlyCollection<IJoinChannelRequestReadModel>>;

public record GetLeftChannelCountQuery(long UserId) : IQuery<int>;
public record GetLeftChannelIdsQuery(long UserId, List<long>? ChannelIds = null, int OffsetChannelId = 0, int Skip = 0, int Limit = 500) : IQuery<IReadOnlyCollection<long>>;
public record GetBotMembersByChannelIdQuery(long ChannelId) : IQuery<IReadOnlyCollection<IChannelMemberReadModel>>;
public record GetJoinRequestQuery(long ChannelId, long UserId) : IQuery<IJoinChannelRequestReadModel?>;
public record GetPhotoListQuery(long UserId, List<long> PhotoIds) : IQuery<IReadOnlyCollection<IPhotoReadModel>>;
public record GetChatlistInvitesCountQuery(long UserId, int FolderId) : IQuery<int>;
public record GetShareableFolderCountQuery(long UserId) : IQuery<int>;
public record GetMaxFolderIdQuery(long UserId) : IQuery<int>;
public record GetAllDialogFiltersQuery(int Skip, int Limit) : IQuery<IReadOnlyCollection<IDialogFilterReadModel>>;
public record GetImportedDialogFolderQuery(long UserId, string Slug) : IQuery<IDialogFilterReadModel?>;
public record SearchPostsQuery(string Hashtag, string? Query, List<long>? Tokens, int OffsetRate, long OffsetPeerId, int OffsetId, int Limit) : IQuery<IReadOnlyCollection<IMessageReadModel>>;
public record GetPostsCountQuery(string? Hashtag, string? Query = null, List<long>? Tokens = null) : IQuery<int>;

public record GetDeviceByUserIdQuery(long UserId) : IQuery<IReadOnlyCollection<IDeviceReadModel>>;
public record GetDeviceByAuthKeyIdQuery(long AuthKeyId) : IQuery<IDeviceReadModel?>;
public record GetDeviceByHashQuery(long UserId, long Hash) : IQuery<IDeviceReadModel?>;
public record GetDocumentByIdQuery(long Id) : IQuery<IDocumentReadModel?>;

public record GetDocumentIdByMd5Query(string Md5) : IQuery<long?>;

public record GetDocumentsByIdListQuery(List<long> Ids) : IQuery<IReadOnlyCollection<IDocumentReadModel>>;

public record GetDocumentsByIdsQuery(IList<long> Ids) : IQuery<IReadOnlyCollection<IDocumentReadModel>>;

public record GetPhotoByIdQuery(long PhotoId) : IQuery<IPhotoReadModel?>;

public record GetPhotosByPhotoIdLisQuery(IList<long> PhotoIds) : IQuery<IReadOnlyCollection<IPhotoReadModel>>;
public record GetUserConfigByKeyQuery(long UserId, string Key) : IQuery<IUserConfigReadModel?>;
public record GetChannelMemberIdListQuery(long ChannelId, List<long> MemberUserIds) : IQuery<IReadOnlyCollection<long>>;
public record GetUserProfilePhotoCountQuery(long UserId) : IQuery<int>;
public record GetMessageByBatchIdQuery(Guid BatchId, long ExcludePeerId) : IQuery<IMessageReadModel?>;
public record GetFutureCreatorAfterLeaveQuery(long ChannelId, long CurrentCreatorUserId) : IQuery<long?>;
public record GetMaxChannelIdQuery : IQuery<long>;
public record GetChannelCountByUserIdQuery(long UserId) : IQuery<int>;

public record GetPeerNotifySettingsListQuery(IReadOnlyList<string> PeerNotifySettingsIdList)
    : IQuery<IReadOnlyCollection<IPeerNotifySettingsReadModel>>;
public record GetTotalDialogsCountQuery(long UserId) : IQuery<int>;
public record GetDialogPeerIdsByIdListQuery(List<string> Ids) : IQuery<IReadOnlyCollection<long>>;
public record GetPostMessageIdByMessageIdQuery(long ChannelId, int MessageId) : IQuery<int?>;
public record GetChannelIdsByKeywordQuery(long UserId, string Keyword, int Limit) : IQuery<IReadOnlyCollection<long>>;
public record GetPtsByPeerIdQuery(long PeerId) : IQuery<IPtsReadModel?>;
public record GetGroupsForDiscussionQuery(long UserId) : IQuery<IReadOnlyCollection<IChannelReadModel>>;