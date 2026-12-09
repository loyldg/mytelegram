using System.Collections.Concurrent;

namespace MyTelegram.Messenger.Services.Caching;

public class CacheAppService
{
    // Singleton caches are read by request handlers while domain event handlers modify them
    private readonly ConcurrentDictionary<Int128, byte> _caches = new();

    public Task<bool> IsExistsAsync(long selfUserId, long targetUserId)
    {
        return Task.FromResult(_caches.ContainsKey(GetKey(selfUserId, targetUserId)));
    }

    public void Add(long selfUserId, long targetUserId)
    {
        _caches.TryAdd(GetKey(selfUserId, targetUserId), 0);
    }

    public void Remove(long selfUserId, long targetUserId)
    {
        _caches.TryRemove(GetKey(selfUserId, targetUserId), out _);
    }

    private Int128 GetKey(long selfUserId, long targetUserId)
    {
        return new Int128((ulong)selfUserId, (ulong)targetUserId);
    }
}
