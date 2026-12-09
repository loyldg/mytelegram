using System.Collections.Concurrent;

namespace MyTelegram.EventFlow;

public class MyInMemorySnapshotPersistence(ILogger<MyInMemorySnapshotPersistence> logger)
    : IMyInMemorySnapshotPersistence
{
    private const long MaxCachedSnapshots = 100_000;
    private readonly ConcurrentDictionary<Type, ConcurrentDictionary<string, SnapshotContainer>> _snapshots = new();
    private long _totalCount;

    public Task<SnapshotContainer?> GetSnapshotAsync<TAggregate>(IIdentity identity,
        CancellationToken cancellationToken)
    {
        var type = typeof(TAggregate);
        if (_snapshots.TryGetValue(type, out var snapshotContainers))
        {
            if (snapshotContainers.TryGetValue(identity.Value, out var snapshotContainer))
            {
                return Task.FromResult<SnapshotContainer?>(snapshotContainer);
            }
        }

        return Task.FromResult<SnapshotContainer?>(null);
    }

    public Task SetSnapshotAsync<TAggregate>(IIdentity identity,
        SnapshotContainer snapshotContainer,
        CancellationToken cancellationToken)
    {
        var type = typeof(TAggregate);
        var snapshotContainers = _snapshots.GetOrAdd(type, static _ => new ConcurrentDictionary<string, SnapshotContainer>());

        if (!snapshotContainers.ContainsKey(identity.Value) && Volatile.Read(ref _totalCount) >= MaxCachedSnapshots)
        {
            EvictSome(snapshotContainers);
        }

        var isNew = false;
        snapshotContainers.AddOrUpdate(
            identity.Value,
            _ =>
            {
                isNew = true;
                return snapshotContainer;
            },
            (_, _) => snapshotContainer);

        if (isNew)
        {
            var total = Interlocked.Increment(ref _totalCount);
            if (total % 1000 == 0)
            {
                logger.SnapshotCacheStatistics(total);
            }
        }

        return Task.CompletedTask;
    }

    public Task DeleteSnapshotAsync<TAggregate>(IIdentity identity,
        CancellationToken cancellationToken)
    {
        var type = typeof(TAggregate);
        if (_snapshots.TryGetValue(type, out var snapshotContainers) &&
            snapshotContainers.TryRemove(identity.Value, out _))
        {
            Interlocked.Decrement(ref _totalCount);
        }

        return Task.CompletedTask;
    }

    private void EvictSome(ConcurrentDictionary<string, SnapshotContainer> target)
    {
        var toRemove = Math.Max(1, target.Count / 5);
        var removed = 0;
        foreach (var kv in target)
        {
            if (target.TryRemove(kv.Key, out _))
            {
                Interlocked.Decrement(ref _totalCount);
                if (++removed >= toRemove)
                {
                    break;
                }
            }
        }
    }
}