namespace MyTelegram.Messenger.Services.Interfaces;

[Flags]
public enum ChannelAccessRequirement
{
    None = 0,

    /// <summary>
    /// The user can see the channel: kicked users and non-members of private channels are rejected with CHANNEL_PRIVATE.
    /// </summary>
    View = 1,

    /// <summary>
    /// The user is an active (not kicked, not left) member, the creator or an admin.
    /// </summary>
    Member = 2,

    /// <summary>
    /// The user can write to the channel: post right in broadcast channels, default banned rights and member restrictions in supergroups.
    /// </summary>
    Write = 4,

    /// <summary>
    /// The user is the creator or an admin, optionally with a specific admin right.
    /// </summary>
    Admin = 8
}

/// <summary>
/// The errors used by <see cref="IChannelAccessGuard"/>, methods override them when Telegram reports another error code.
/// </summary>
public sealed record ChannelAccessErrors(
    RpcError NotMember,
    RpcError WriteForbidden,
    RpcError MemberRestricted,
    RpcError AdminRequired)
{
    public static readonly ChannelAccessErrors Default = new(
        RpcErrors.RpcErrors400.UserNotParticipant,
        RpcErrors.RpcErrors403.ChatWriteForbidden,
        RpcErrors.RpcErrors400.UserBannedInChannel,
        RpcErrors.RpcErrors400.ChatAdminRequired);
}

public sealed record ChannelAccessContext(
    IChannelReadModel Channel,
    IChannelMemberReadModel? Member,
    ChatAdmin? Admin,
    bool IsCreator)
{
    public bool IsAdmin => IsCreator || Admin != null;

    public bool IsActiveMember => IsAdmin || Member is { Kicked: false, Left: false };

    public bool HasAdminRight(Func<ChatAdminRights, bool> adminRight) =>
        IsCreator || (Admin != null && adminRight(Admin.AdminRights));
}

/// <summary>
/// Resolves the channel, membership and admin rights of a user once and checks the requested access in a fixed order:
/// channel exists, view, member, write, admin.
/// </summary>
public interface IChannelAccessGuard
{
    Task<ChannelAccessContext> EnsureAsync(
        long userId,
        long channelId,
        ChannelAccessRequirement requirement,
        Func<ChatAdminRights, bool>? adminRight = null,
        ChannelAccessErrors? errors = null);

    /// <summary>
    /// Ensures the user can pin and unpin messages: the edit messages right in broadcast channels,
    /// the pin messages right or unrestricted default and member rights in supergroups.
    /// </summary>
    Task<ChannelAccessContext> EnsureCanPinMessagesAsync(long userId, long channelId);
}
