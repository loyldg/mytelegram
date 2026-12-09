namespace MyTelegram.IdGenerator;

/// <summary>
/// Provides the max raw sequence value already used by the read models. It is only a lower bound for a new counter:
/// the read models are updated asynchronously and may lag behind the values handed out.
/// </summary>
public interface IIdFloorProvider
{
    Task<long> GetFloorAsync(IdType idType, long key, CancellationToken cancellationToken = default);
}
