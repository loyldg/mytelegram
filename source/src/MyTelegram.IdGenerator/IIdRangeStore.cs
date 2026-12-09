namespace MyTelegram.IdGenerator;

/// <summary>
/// An inclusive range of raw sequence values reserved by <see cref="IIdRangeStore"/>.
/// </summary>
public readonly record struct IdRange(long Start, long End);

/// <summary>
/// Durable counter of the reserved id ranges. The counter only records the max reserved value,
/// every value handed out is less than or equal to it, so a reservation never overlaps an earlier one.
/// </summary>
public interface IIdRangeStore
{
    /// <summary>
    /// Reserves <paramref name="count"/> values after the current max, returns null when the counter does not exist yet.
    /// </summary>
    Task<IdRange?> TryReserveAsync(IdType idType, long key, int count, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the counter when needed and reserves <paramref name="count"/> values after max(current, floor).
    /// The floor can only raise the counter.
    /// </summary>
    Task<IdRange> ReserveAsync(IdType idType, long key, int count, long floor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gives back an unused tail: sets the max to <paramref name="newMax"/> only when it is still
    /// <paramref name="expectedMax"/>, i.e. nobody reserved a range after it.
    /// </summary>
    Task<bool> TryReleaseAsync(IdType idType, long key, long expectedMax, long newMax, CancellationToken cancellationToken = default);
}
