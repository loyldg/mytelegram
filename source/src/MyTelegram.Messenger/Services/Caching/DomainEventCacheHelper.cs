namespace MyTelegram.Messenger.Services.Caching;

public class DomainEventCacheHelper<TDomainEvent> : IDomainEventCacheHelper<TDomainEvent>
{
    private readonly ConcurrentDictionary<long, TDomainEvent> _cache = new();

    public void Add(long key,
        TDomainEvent domainEvent)
    {
        // The latest event wins: an entry left by an earlier event with the same key must not be used again
        _cache[key] = domainEvent;
    }

    public bool TryRemoveDomainEvent(long key, out TDomainEvent? domainEvent)
    {
        return _cache.TryRemove(key, out domainEvent);
    }

    public bool TryGetDomainEvent(long key, out TDomainEvent? domainEvent)
    {
        return _cache.TryGetValue(key, out domainEvent);
    }
}