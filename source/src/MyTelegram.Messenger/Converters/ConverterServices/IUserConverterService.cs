namespace MyTelegram.Messenger.Converters.ConverterServices;

public interface IUserConverterService
{
    Task<TUser> GetUserAsync(IRequestWithAccessHashKeyId request, long userId,
        bool skipSetContactProperties = true,
        bool skipPrivacy = true);

    Task<List<TUser>> GetUserListAsync(IRequestWithAccessHashKeyId request, List<long> userIds,
        bool skipSetContactProperties = true,
        bool skipCheckPrivacy = true);

    Task<IUserFull> GetUserFullAsync(IRequestWithAccessHashKeyId request, long userId);

    Task<IUserFull> ToUserFullAsync(IRequestWithAccessHashKeyId request,
        IUserReadModel userReadModel,
        IReadOnlyCollection<IPhotoReadModel>? photoReadModels,
        IReadOnlyCollection<IContactReadModel>? contactReadModels);
    Task<TUser> ToUserAsync(IRequestWithAccessHashKeyId request, IUserReadModel userReadModel,
        IReadOnlyCollection<IPhotoReadModel>? photoReadModels = null,
        IContactReadModel? contactReadModel = null, IContactReadModel? targetUserContactReadModel = null);

    Task<List<TUser>> ToUserListAsync(IRequestWithAccessHashKeyId request,
        IReadOnlyCollection<IUserReadModel> userReadModels,
        IReadOnlyCollection<IPhotoReadModel> photoReadModels,
        IReadOnlyCollection<IContactReadModel> contactReadModels);
}