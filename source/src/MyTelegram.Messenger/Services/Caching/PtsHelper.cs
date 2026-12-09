namespace MyTelegram.Messenger.Services.Caching;

public class PtsHelper : IPtsHelper, ISingletonDependency
{
    private readonly ConcurrentDictionary<long, PtsCacheItem> _ownerToPtsDict = new();

    public int GetCachedPts(long ownerId)
    {
        if (_ownerToPtsDict.TryGetValue(ownerId, out var cacheItem))
        {
            return cacheItem.Pts;
        }

        return MyTelegramConsts.PtsIdBase;
    }

    public Task<int> IncrementPtsAsync(long ownerId, int currentPts, int ptsCount = 1, int newUnreadCount = 0)
    {
        // currentPts is the pts after the change (ptsCount is already included), events may arrive out of order
        // or more than once, so keep the max value instead of adding ptsCount
        var cacheItem = _ownerToPtsDict.GetOrAdd(ownerId, static (key, pts) => new PtsCacheItem(key, pts), currentPts);
        cacheItem.SetPtsIfGreater(currentPts);

        if (newUnreadCount != 0)
        {
            cacheItem.AddUnreadCount(newUnreadCount);
        }

        return Task.FromResult(cacheItem.Pts);
    }

    public Task<int> IncrementQtsAsync(long ownerId, int currentQts, int qtsCount = 1)
    {
        var cacheItem = _ownerToPtsDict.GetOrAdd(ownerId, static key => new PtsCacheItem(key, 0));
        cacheItem.SetQtsIfGreater(currentQts);

        return Task.FromResult(cacheItem.Qts);
    }
}