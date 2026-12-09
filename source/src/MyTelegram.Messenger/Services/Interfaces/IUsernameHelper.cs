namespace MyTelegram.Messenger.Services.Interfaces;

public enum UsernameAvailability
{
    Available,

    /// <summary>The username is already registered for the requesting peer.</summary>
    OwnedBySelf,
    Occupied,

    /// <summary>The username is a collectible without owner that can be purchased.</summary>
    PurchaseAvailable
}

public interface IUsernameHelper
{
    /// <summary>
    /// Checks the format of the username and the reserved username list, without looking up existing usernames.
    /// </summary>
    bool IsValidUsernameFormat(string username);

    Task<UsernameAvailability> GetAvailabilityAsync(string username, Peer? selfPeer = null);

    /// <summary>
    /// Throws USERNAME_INVALID, USERNAME_OCCUPIED or USERNAME_PURCHASE_AVAILABLE when the username can not be assigned to <paramref name="selfPeer"/>.
    /// </summary>
    Task EnsureUsernameCanBeAssignedAsync(string username, Peer selfPeer);

    /// <summary>
    /// Throws CHANNELS_ADMIN_PUBLIC_TOO_MUCH when the user already owns the maximum number of public channels.
    /// </summary>
    Task EnsurePublicChannelLimitNotReachedAsync(long userId);
}
