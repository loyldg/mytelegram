namespace MyTelegram.IdGenerator;

/// <summary>
/// Process-local id counters, used by MyTelegram.AllInOne and tests.
/// </summary>
public sealed class InMemoryIdRangeStore : IIdRangeStore
{
    private readonly Dictionary<(IdType IdType, long Key), long> _counters = [];
    private readonly Lock _lock = new();

    public Task<IdRange?> TryReserveAsync(IdType idType, long key, int count, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (!_counters.TryGetValue((idType, key), out var max))
            {
                return Task.FromResult<IdRange?>(null);
            }

            max += count;
            _counters[(idType, key)] = max;

            return Task.FromResult<IdRange?>(new IdRange(max - count + 1, max));
        }
    }

    public Task<IdRange> ReserveAsync(IdType idType, long key, int count, long floor, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _counters.TryGetValue((idType, key), out var max);
            max = Math.Max(max, floor) + count;
            _counters[(idType, key)] = max;

            return Task.FromResult(new IdRange(max - count + 1, max));
        }
    }

    public Task<bool> TryReleaseAsync(IdType idType, long key, long expectedMax, long newMax, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            if (_counters.TryGetValue((idType, key), out var max) && max == expectedMax)
            {
                _counters[(idType, key)] = newMax;
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }
    }
}
