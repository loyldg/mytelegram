namespace MyTelegram.Messenger.Services.Interfaces;

public interface IPhotoAppService : IReadModelWithCacheAppService<IPhotoReadModel>
{
    Task<IReadOnlyCollection<IPhotoReadModel>> GetPhotosAsync(IUserReadModel? userReadModel,
        IContactReadModel? contactReadModel = null);

    Task<IReadOnlyCollection<IPhotoReadModel>> GetPhotosAsync(IReadOnlyCollection<IUserReadModel> userReadModels,
        IReadOnlyCollection<IContactReadModel>? contactReadModels = null, IReadOnlyCollection<IChannelReadModel>? channelReadModels = null);

    Task<IReadOnlyCollection<IPhotoReadModel>> GetPhotosAsync(IReadOnlyCollection<IChannelReadModel> channelReadModels);

    /// <summary>
    /// Returns the most recent profile photo of the user that is not in the excluded list, used as the new main photo
    /// after the current one is removed.
    /// </summary>
    Task<long?> GetLatestProfilePhotoIdAsync(long userId, IReadOnlyCollection<long> excludedPhotoIds);
}