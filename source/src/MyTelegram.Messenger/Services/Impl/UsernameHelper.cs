namespace MyTelegram.Messenger.Services.Impl;

public partial class UsernameHelper(IOptionsMonitor<MyTelegramMessengerServerOptions> options,
    IQueryProcessor queryProcessor,
    IUserAppService userAppService
    ) : IUsernameHelper, ITransientDependency
{
    // Starts with a letter, ends with a letter or digit, 5-32 characters, no consecutive underscores (checked separately)
    [GeneratedRegex("^[a-z][a-z0-9_]{3,30}[a-z0-9]$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UsernameRegex();

    public bool IsValidUsernameFormat(string username)
    {
        if (string.IsNullOrEmpty(username) || !UsernameRegex().IsMatch(username) ||
            username.Contains("__", StringComparison.Ordinal))
        {
            return false;
        }

        if (username.EndsWith("bot", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }

    public async Task<UsernameAvailability> GetAvailabilityAsync(string username, Peer? selfPeer = null)
    {
        var userNameReadModel = await queryProcessor.ProcessAsync(new GetUserNameByNameQuery(username));
        if (userNameReadModel != null)
        {
            return selfPeer != null && userNameReadModel.PeerType == selfPeer.PeerType &&
                   userNameReadModel.PeerId == selfPeer.PeerId
                ? UsernameAvailability.OwnedBySelf
                : UsernameAvailability.Occupied;
        }

        return UsernameAvailability.Available;
    }

    public async Task EnsureUsernameCanBeAssignedAsync(string username, Peer selfPeer)
    {
        if (!IsValidUsernameFormat(username))
        {
            RpcErrors.RpcErrors400.UsernameInvalid.ThrowRpcError();
        }

        switch (await GetAvailabilityAsync(username, selfPeer))
        {
            case UsernameAvailability.Occupied:
                RpcErrors.RpcErrors400.UsernameOccupied.ThrowRpcError();
                break;
            case UsernameAvailability.PurchaseAvailable:
                RpcErrors.RpcErrors400.UsernamePurchaseAvailable.ThrowRpcError();
                break;
        }
    }

    public async Task EnsurePublicChannelLimitNotReachedAsync(long userId)
    {
        var publicChannels = await queryProcessor.ProcessAsync(new GetAdminedPublicChannelsQuery(userId));
        if (publicChannels.Count < MyTelegramConsts.ChannelsPublicLimitDefault)
        {
            return;
        }

        var limit = MyTelegramConsts.ChannelsPublicLimitDefault;
        if (publicChannels.Count >= limit)
        {
            RpcErrors.RpcErrors400.ChannelsAdminPublicTooMuch.ThrowRpcError();
        }
    }
}
