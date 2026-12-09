namespace MyTelegram.IdGenerator;

/// <summary>
/// Notified before an id counter is created, i.e. before the first id of the key is handed out.
/// </summary>
public interface IIdCounterCreationListener
{
    /// <param name="floorId">Every id handed out by the new counter is greater than this value.</param>
    Task OnCounterCreatingAsync(IdType idType, long key, long floorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Notified when a generator reserves its first segment for an already existing counter in this process.
    /// </summary>
    /// <param name="firstId">The first id that will be handed out from the reserved segment.</param>
    Task OnFirstSegmentReservedAsync(IdType idType, long key, long firstId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <summary>
    /// Notified when the unused tail of a segment can not be given back because a newer segment was reserved after it
    /// (e.g. by another process), the ids of the tail are never handed out.
    /// </summary>
    /// <param name="firstId">The first id of the tail.</param>
    /// <param name="lastId">The last id of the tail.</param>
    Task OnSegmentTailAbandonedAsync(IdType idType, long key, long firstId, long lastId,
        CancellationToken cancellationToken = default) => Task.CompletedTask;
}
