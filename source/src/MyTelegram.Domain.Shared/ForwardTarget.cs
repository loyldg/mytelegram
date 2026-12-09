namespace MyTelegram;

/// <summary>
/// Where forwarded messages go inside the target chat
/// </summary>
/// <param name="TopMsgId">The forum topic of the forwarded messages, null for the "General" topic</param>
/// <param name="IsForum">The target chat is a forum</param>
/// <param name="MonoForumSavedPeerId">The monoforum topic (user) of the forwarded messages</param>
/// <param name="IsMonoForumAdmin">The messages are forwarded to a monoforum topic by an admin, on behalf of the channel</param>
public record ForwardTarget(int? TopMsgId, bool IsForum, Peer? MonoForumSavedPeerId, bool IsMonoForumAdmin);
