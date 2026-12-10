namespace MyTelegram.Services.Services;

public interface IReadModelCacheHelper<TReadModel> : IReadModelCacheHelper<TReadModel, long>
{

}

public interface IReadModelCacheHelper<TReadModel, in TKey>
{
    Task<TReadModel?> GetOrCreateAsync(TKey id, Func<Task<TReadModel?>> createFactory, Func<TReadModel, string> createReadModelIdFunc);
    bool TryGetReadModel(TKey readModelId, out TReadModel? readModel);
    bool TryGetReadModelById(string readModelId, out TReadModel? readModel);
    void Add(TKey id, string readModelId, TReadModel readModel);

    /// <summary>
    /// Adds the read model unless the key is cached already. Returns the cached instance.
    /// A read model loaded from the database must not replace a cached instance that may contain newer updates.
    /// </summary>
    TReadModel AddIfNotExists(TKey id, string readModelId, TReadModel readModel)
    {
        if (TryGetReadModel(id, out var existing) && existing != null)
        {
            return existing;
        }

        Add(id, readModelId, readModel);
        return readModel;
    }
    void Remove(string readModelId);
}