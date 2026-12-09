namespace MyTelegram.Domain.Aggregates.Channel;

public class ChannelSnapshot(
    bool broadcast,
    long channelId,
    long accessHash,
    string title,
    long creatorUid,
    long? photoId,
    bool preHistoryHidden,
    int maxMessageId,
    long latestNoneBotSenderPeerId,
    int latestNoneBotSenderMessageId,
    ChatBannedRights? defaultBannedRights,
    int slowModeSeconds,
    int lastSendDate,
    IReadOnlyList<ChatAdmin> adminList,
    int pinnedMsgId,
    byte[]? photo,
    long? linkedChannelId,
    string? userName,
    bool noForwards,
    bool isFirstChatInviteCreated,
    int? requestsPending,
    List<long>? recentRequesters,
    bool signatureEnabled,
    int participantCount,
    PeerColor? color,
    bool hasLink,
    bool isDeleted,
    int topMessageId,
    bool participantsHidden,
    bool joinRequest,
    string? about
)
    : ISnapshot
{
    public IReadOnlyList<ChatAdmin> AdminList { get; } = adminList;

    public bool Broadcast { get; } = broadcast;

    public long ChannelId { get; } = channelId;
    public long AccessHash { get; } = accessHash;
    public string Title { get; } = title;

    public long CreatorUid { get; } = creatorUid;
    public long? PhotoId { get; } = photoId;
    public ChatBannedRights? DefaultBannedRights { get; } = defaultBannedRights;

    public int LastSendDate { get; } = lastSendDate;
    public int LatestNoneBotSenderMessageId { get; } = latestNoneBotSenderMessageId;

    public long LatestNoneBotSenderPeerId { get; } = latestNoneBotSenderPeerId;
    public long? LinkedChannelId { get; } = linkedChannelId;
    public int MaxMessageId { get; } = maxMessageId;
    public byte[]? Photo { get; } = photo;
    public int PinnedMsgId { get; } = pinnedMsgId;
    public bool PreHistoryHidden { get; } = preHistoryHidden;
    public int SlowModeSeconds { get; } = slowModeSeconds;
    public string? UserName { get; } = userName;
    public bool NoForwards { get; } = noForwards;
    public bool IsFirstChatInviteCreated { get; } = isFirstChatInviteCreated;
    public int? RequestsPending { get; } = requestsPending;
    public List<long>? RecentRequesters { get; } = recentRequesters;
    public bool SignatureEnabled { get; } = signatureEnabled;
    public int ParticipantCount { get; } = participantCount;
    public PeerColor? Color { get; } = color;
    public bool HasLink { get; } = hasLink;
    public bool IsDeleted { get; } = isDeleted;
    public int TopMessageId { get; } = topMessageId;
    public bool ParticipantsHidden { get; } = participantsHidden;
    public bool JoinRequest { get; } = joinRequest;
    public string? About { get; } = about;
}