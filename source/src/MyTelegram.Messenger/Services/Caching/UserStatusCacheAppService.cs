namespace MyTelegram.Messenger.Services.Caching;

public class UserStatusCacheAppService(
    ICacheManager<UserStatusCacheItem> cacheManager,
    ILogger<UserStatusCacheAppService>? logger = null) : IUserStatusCacheAppService, ISingletonDependency
{
    private readonly ConcurrentDictionary<long, UserStatus> _userStatusList = [];
    private const int MaxLocalCacheSize = 100_000;
    private const int OnlineTimeoutSeconds = 120;
    private const int DistributedCacheTtlSeconds = 3600;
    private static readonly TimeSpan CacheTimeout = TimeSpan.FromSeconds(1);

    public async Task<IUserStatus> GetUserStatusAsync(long userId)
    {
        if (!_userStatusList.TryGetValue(userId, out var status))
        {
            try
            {
                var cachedItem = await cacheManager
                    .GetAsync(UserStatusCacheItem.GetCacheKey(userId))
                    .WaitAsync(CacheTimeout)
                    .ConfigureAwait(false);
                if (cachedItem != null)
                {
                    return GetUserStatus(cachedItem.LastUpdateDate, cachedItem.IsOnline);
                }
            }
            catch (Exception ex)
            {
                // Degrade gracefully when Redis is slow or unavailable so user/dialog queries keep serving
                logger?.UserStatusCacheReadFailed(ex, userId);
            }

            return new TUserStatusEmpty();
        }

        return GetUserStatus(status.LastUpdateDate, status.Online);
    }

    public async Task UpdateStatusAsync(long userId, bool online)
    {
        if (!_userStatusList.TryGetValue(userId, out var status))
        {
            if (_userStatusList.Count >= MaxLocalCacheSize)
            {
                EvictStaleEntries();
            }
            status = new UserStatus(userId, online);
            _userStatusList.TryAdd(userId, status);
        }
        else
        {
            status.UpdateStatus(online);
        }

        try
        {
            await cacheManager
                .SetAsync(
                    UserStatusCacheItem.GetCacheKey(userId),
                    new UserStatusCacheItem(userId, online, DateTime.UtcNow.ToTimestamp()),
                    DistributedCacheTtlSeconds)
                .WaitAsync(CacheTimeout)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger?.UserStatusCacheWriteFailed(ex, userId);
        }

#if DEBUG
        UpdateOnlineCount();
#endif
    }

    private void UpdateOnlineCount()
    {
        try
        {
            var (onlineCount1, onlineCount2) = GetOnlineCount();
            var title =
                $"MyTelegram query server, layer: {MyTelegramConsts.Layer}  Online count: {onlineCount1}({onlineCount2}), Offline Count: {_userStatusList.Count - onlineCount1} ,Total Count: {_userStatusList.Count}";
            Console.Title = title;
        }
        catch
        {
            // Ignore console title errors in non-interactive or redirected test hosts
        }
    }

    public (int onlineCount1, int onlineCount2) GetOnlineCount()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        int count = 0;
        int onlineCount2 = 0;

        foreach (var kv in _userStatusList)
        {
            if (kv.Value.Online)
            {
                onlineCount2++;

                if (now - kv.Value.LastUpdateDate <= OnlineTimeoutSeconds)
                {
                    count++;
                }
            }
        }

        return (count, onlineCount2);
    }

    private static IUserStatus GetUserStatus(int lastUpdateUtcTime,
        bool isOnline)
    {
        var now = DateTime.UtcNow.ToTimestamp();
        var timespan = now - lastUpdateUtcTime;
        var wasOnline = lastUpdateUtcTime;
        var expire = lastUpdateUtcTime + 300;// 5 minutes
        const int day = 60 * 60 * 24;
        if (isOnline)
        {
            if (timespan < 60)
            {
                return new TUserStatusOnline { Expires = expire };
            }
        }

        IUserStatus status = timespan switch
        {
            < 60 * 7 => new TUserStatusOffline { WasOnline = wasOnline },
            < day * 1 => new TUserStatusRecently(),
            < day * 14 => new TUserStatusLastWeek(),
            < day * 30 => new TUserStatusLastMonth(),
            _ => new TUserStatusEmpty()
        };

        return status;
    }

    private void EvictStaleEntries()
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var removed = 0;
        foreach (var kv in _userStatusList)
        {
            if (!kv.Value.Online || now - kv.Value.LastUpdateDate > DistributedCacheTtlSeconds)
            {
                if (_userStatusList.TryRemove(kv.Key, out _))
                {
                    removed++;
                    if (removed >= MaxLocalCacheSize / 5)
                    {
                        break;
                    }
                }
            }
        }
    }
}
