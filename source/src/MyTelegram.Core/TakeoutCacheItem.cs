namespace MyTelegram.Core;

/// <summary>
/// A takeout session, created by account.initTakeoutSession.
/// It belongs to the user, not to an auth key: the client downloads files from other DCs (media DCs),
/// which use their own auth keys but the same takeout id
/// </summary>
public record TakeoutCacheItem(
    bool Contacts,
    bool MessageUsers,
    bool MessageChats,
    bool MessageMegagroups,
    bool MessageChannels,
    bool Files,
    long? FileMaxSize,
    long TakeoutId,
    long UserId,
    long CreatedAt,
    long LastActiveAt
)
{
    /// <summary>
    /// The session expires after this many seconds without any request, every request extends it
    /// </summary>
    public const int IdleTimeoutSeconds = 24 * 60 * 60;

    public static string GetCacheKey(long userId)
    {
        return MyCacheKey.With("takeout", $"{userId}");
    }
}
