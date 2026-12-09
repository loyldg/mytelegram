namespace MyTelegram.Messenger.Services.Caching;

public class PtsCacheItem(long ownerPeerId, int pts = 1, int qts = 0, int date = 0, int unreadCount = 0)
{
    private int _unreadCount = unreadCount;
    private int _pts = pts;
    private int _qts = qts;
    public long OwnerPeerId { get; } = ownerPeerId;
    public int Date { get; } = date;
    public int Pts => _pts;

    public int Qts => _qts;
    public int UnreadCount => Math.Max(Volatile.Read(ref _unreadCount), 0);

    public void IncrementPts()
    {
        Interlocked.Increment(ref _pts);
    }

    public void AddUnreadCount(int unreadCount)
    {
        Interlocked.Add(ref _unreadCount, unreadCount);
    }

    public void AddPts(int ptsCount)
    {
        Interlocked.Add(ref _pts, ptsCount);
    }

    public void AddQts(int qtsCount)
    {
        Interlocked.Add(ref _qts, qtsCount);
    }

    public void IncrementQts()
    {
        Interlocked.Increment(ref _qts);
    }

    /// <summary>
    /// Pts only moves forward: events can be processed out of order or delivered more than once,
    /// so the cached value must be the max of all seen values instead of a counter
    /// </summary>
    public void SetPtsIfGreater(int pts)
    {
        SetIfGreater(ref _pts, pts);
    }

    public void SetQtsIfGreater(int qts)
    {
        SetIfGreater(ref _qts, qts);
    }

    private static void SetIfGreater(ref int location, int value)
    {
        int current;
        while (value > (current = Volatile.Read(ref location)))
        {
            if (Interlocked.CompareExchange(ref location, value, current) == current)
            {
                return;
            }
        }
    }
}