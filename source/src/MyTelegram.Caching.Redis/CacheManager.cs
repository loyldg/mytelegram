using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;
using MyTelegram.Core;

namespace MyTelegram.Caching.Redis;

public class CacheManager<TCacheItem>(
    IDistributedCache distributedCache,
    ICacheSerializer cacheSerializer)
    : ICacheManager<TCacheItem>
    where TCacheItem : class
{
    private const int GetManyMaxConcurrency = 16;
    private static readonly TimeSpan DefaultAbsoluteTtl = TimeSpan.FromHours(24);

    public async Task<TCacheItem?> GetAsync(string key)
    {
        var cachedBytes = await distributedCache.GetAsync(key);
        if (cachedBytes == null)
        {
            return default;
        }

        return cacheSerializer.Deserialize<TCacheItem?>(cachedBytes);
    }

    public async Task<IDictionary<string, TCacheItem>> GetManyAsync(IReadOnlyList<string> keys)
    {
        if (keys.Count == 0)
        {
            return new Dictionary<string, TCacheItem>();
        }

        if (keys.Count == 1)
        {
            var single = await GetAsync(keys[0]);
            return single == null
                ? new Dictionary<string, TCacheItem>()
                : new Dictionary<string, TCacheItem>(1) { [keys[0]] = single };
        }

        var distinctKeys = keys.Distinct(StringComparer.Ordinal).ToList();
        var results = new ConcurrentDictionary<string, TCacheItem>(StringComparer.Ordinal);
        using var semaphore = new SemaphoreSlim(Math.Min(GetManyMaxConcurrency, distinctKeys.Count));

        var tasks = distinctKeys.Select(async key =>
        {
            await semaphore.WaitAsync().ConfigureAwait(false);
            try
            {
                var cacheItem = await GetAsync(key).ConfigureAwait(false);
                if (cacheItem != null)
                {
                    results.TryAdd(key, cacheItem);
                }
            }
            finally
            {
                semaphore.Release();
            }
        });

        await Task.WhenAll(tasks).ConfigureAwait(false);

        return new Dictionary<string, TCacheItem>(results, StringComparer.Ordinal);
    }

    public Task RemoveAsync(string key)
    {
        return distributedCache.RemoveAsync(key);
    }

    public Task SetAsync(string key,
        TCacheItem value,
        int ttlInSeconds = -1)
    {
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = ttlInSeconds > 0
                ? TimeSpan.FromSeconds(ttlInSeconds)
                : DefaultAbsoluteTtl
        };

        var bytes = cacheSerializer.Serialize(value);
        return distributedCache.SetAsync(key, bytes, cacheOptions);
    }
}
