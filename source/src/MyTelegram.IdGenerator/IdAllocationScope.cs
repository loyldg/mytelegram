namespace MyTelegram.IdGenerator;

public readonly record struct IdAllocation(IdType IdType, long Key, int Count, long Value);

/// <summary>
/// Makes pts/qts allocations of an operation that is retried (an aggregate or saga update retried after an optimistic
/// concurrency conflict) return the same values in every attempt. The events of a failed attempt are discarded, so
/// without the scope the values it allocated would never be used and leave holes in the update log.
/// </summary>
public sealed class IdAllocationScope : IDisposable
{
    private static readonly AsyncLocal<IdAllocationScope?> CurrentScope = new();

    private readonly IdAllocationScope? _previousScope;
    private readonly Lock _lock = new();
    private readonly List<IdAllocation> _allAllocations = [];
    private List<IdAllocation> _previousAttempt = [];
    private List<IdAllocation> _currentAttempt = [];

    private IdAllocationScope(IdAllocationScope? previousScope)
    {
        _previousScope = previousScope;
    }

    public static IdAllocationScope? Current => CurrentScope.Value;

    public static IdAllocationScope Begin()
    {
        var scope = new IdAllocationScope(CurrentScope.Value);
        CurrentScope.Value = scope;

        return scope;
    }

    /// <summary>
    /// Starts an attempt: its allocations replay the ones of the previous attempt in the same order.
    /// </summary>
    public void BeginAttempt()
    {
        lock (_lock)
        {
            if (_currentAttempt.Count > 0)
            {
                _previousAttempt = _currentAttempt;
                _currentAttempt = [];
            }
        }
    }

    /// <summary>
    /// The value the previous attempt got for the same allocation, null when there is none.
    /// </summary>
    public long? TryReplay(IdType idType, long key, int count)
    {
        lock (_lock)
        {
            var index = _currentAttempt.Count(p => p.IdType == idType && p.Key == key);
            var previous = _previousAttempt.Where(p => p.IdType == idType && p.Key == key).ElementAtOrDefault(index);
            if (previous.Count != count)
            {
                return null;
            }

            _currentAttempt.Add(previous);
            return previous.Value;
        }
    }

    public void Record(IdType idType, long key, int count, long value)
    {
        lock (_lock)
        {
            var allocation = new IdAllocation(idType, key, count, value);
            _currentAttempt.Add(allocation);
            _allAllocations.Add(allocation);
        }
    }

    /// <summary>
    /// Allocations made during discarded attempts (or all allocations when the operation did not commit)
    /// that were not reused by the final attempt and can be voided immediately.
    /// </summary>
    public IReadOnlyList<IdAllocation> GetUnusedAllocations(bool committed)
    {
        lock (_lock)
        {
            if (_allAllocations.Count == 0)
            {
                return [];
            }

            if (!committed)
            {
                return _allAllocations.ToList();
            }

            var used = _currentAttempt.ToHashSet();
            return _allAllocations.Where(p => !used.Contains(p)).ToList();
        }
    }

    public void Dispose()
    {
        CurrentScope.Value = _previousScope;
    }
}
