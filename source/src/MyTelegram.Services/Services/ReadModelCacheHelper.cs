using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;

namespace MyTelegram.Services.Services;

public class ReadModelCacheHelper<TReadModel, TKey> : IReadModelCacheHelper<TReadModel, TKey> where TKey : notnull
{
    private const long DefaultSizeLimit = 100_000;
    private static readonly TimeSpan DefaultSlidingExpiration = TimeSpan.FromHours(1);

    private static readonly MemoryCache SharedCache = new(new MemoryCacheOptions
    {
        SizeLimit = DefaultSizeLimit,
        CompactionPercentage = 0.2
    });

    private static readonly ConcurrentDictionary<string, HashSet<TKey>> SharedReadModelIds = new(StringComparer.Ordinal);
    private static readonly object SharedSyncLock = new();

    private readonly MemoryCache _cache;
    private readonly ConcurrentDictionary<string, HashSet<TKey>> _readModelIds;
    private readonly object _syncLock;
    private readonly TimeSpan _slidingExpiration;

    public ReadModelCacheHelper()
        : this(SharedCache, SharedReadModelIds, SharedSyncLock, DefaultSlidingExpiration)
    {
    }

    public ReadModelCacheHelper(long sizeLimit, TimeSpan? slidingExpiration = null)
        : this(
            new MemoryCache(new MemoryCacheOptions
            {
                SizeLimit = Math.Max(sizeLimit, 1),
                CompactionPercentage = 0.2
            }),
            new ConcurrentDictionary<string, HashSet<TKey>>(StringComparer.Ordinal),
            new object(),
            slidingExpiration ?? DefaultSlidingExpiration)
    {
    }

    private ReadModelCacheHelper(
        MemoryCache cache,
        ConcurrentDictionary<string, HashSet<TKey>> readModelIds,
        object syncLock,
        TimeSpan slidingExpiration)
    {
        _cache = cache;
        _readModelIds = readModelIds;
        _syncLock = syncLock;
        _slidingExpiration = slidingExpiration;
    }

    public async Task<TReadModel?> GetOrCreateAsync(TKey id, Func<Task<TReadModel?>> createFactory, Func<TReadModel, string> createReadModelIdFunc)
    {
        if (_cache.TryGetValue(id, out TReadModel? readModel))
        {
            return readModel;
        }

        readModel = await createFactory().ConfigureAwait(false);
        if (readModel == null)
        {
            return readModel;
        }

        var readModelId = createReadModelIdFunc(readModel);
        lock (_syncLock)
        {
            if (_cache.TryGetValue(id, out TReadModel? existing))
            {
                return existing;
            }

            AddCore(id, readModelId, readModel);
        }

        return readModel;
    }

    public bool TryGetReadModel(TKey readModelId, out TReadModel? readModel)
    {
        return _cache.TryGetValue(readModelId, out readModel);
    }

    public bool TryGetReadModelById(string readModelId, out TReadModel? readModel)
    {
        lock (_syncLock)
        {
            if (_readModelIds.TryGetValue(readModelId, out var keys))
            {
                foreach (var key in keys)
                {
                    if (_cache.TryGetValue(key, out readModel))
                    {
                        return true;
                    }
                }
            }
        }

        readModel = default;
        return false;
    }

    public void Add(TKey id, string readModelId, TReadModel readModel)
    {
        lock (_syncLock)
        {
            AddCore(id, readModelId, readModel);
        }
    }

    public void Remove(string readModelId)
    {
        lock (_syncLock)
        {
            if (_readModelIds.TryRemove(readModelId, out var keys))
            {
                foreach (var key in keys)
                {
                    _cache.Remove(key);
                }
            }
        }
    }

    public TReadModel? Get(string readModelId)
    {
        return TryGetReadModelById(readModelId, out var readModel) ? readModel : default;
    }

    public void Compact(double percentage)
    {
        _cache.Compact(percentage);
    }

    private void AddCore(TKey id, string readModelId, TReadModel readModel)
    {
        var entryOptions = new MemoryCacheEntryOptions
        {
            Size = 1,
            SlidingExpiration = _slidingExpiration
        };
        entryOptions.RegisterPostEvictionCallback((evictedKey, _, reason, _) =>
        {
            if (reason == EvictionReason.Replaced || evictedKey is not TKey typedKey)
            {
                return;
            }

            lock (_syncLock)
            {
                // Skip removing the index entry if the key was re-added before this async callback ran
                if (_cache.TryGetValue(typedKey, out _))
                {
                    return;
                }

                if (_readModelIds.TryGetValue(readModelId, out var existingKeys))
                {
                    existingKeys.Remove(typedKey);
                    if (existingKeys.Count == 0)
                    {
                        _readModelIds.TryRemove(readModelId, out _);
                    }
                }
            }
        });

        _cache.Set(id, readModel, entryOptions);
        if (!_readModelIds.TryGetValue(readModelId, out var keys))
        {
            keys = [];
            _readModelIds[readModelId] = keys;
        }

        keys.Add(id);
    }
}

public class ReadModelCacheHelper<TReadModel> : ReadModelCacheHelper<TReadModel, long>, IReadModelCacheHelper<TReadModel>
{
}
