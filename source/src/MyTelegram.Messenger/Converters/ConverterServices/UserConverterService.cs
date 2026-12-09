using TPeerSettings = MyTelegram.Schema.TPeerSettings;

namespace MyTelegram.Messenger.Converters.ConverterServices;

public class UserConverterService(
    IQueryProcessor queryProcessor,
    IUserAppService userAppService,
    IPhotoAppService photoAppService,
    IAccessHashHelper2 accessHashHelper2,
    IUserStatusCacheAppService userStatusCacheAppService,
    IUserConverter userConverter,
    IUserFullConverter userFullConverter,
    IPhotoConverter photoConverter
    ) : IUserConverterService, ITransientDependency
{
    public async Task<TUser> GetUserAsync(IRequestWithAccessHashKeyId request, long userId,
        bool skipSetContactProperties = true,
        bool skipCheckPrivacy = true)
    {
        var userReadModel = await userAppService.GetAsync(userId);
        if (userReadModel == null)
        {
            throw new RpcException(RpcErrors.RpcErrors400.UserIdInvalid);
        }

        IContactReadModel? myContactReadModel = null;
        IContactReadModel? targetUserContactReadModel = null;
        if (!skipSetContactProperties)
        {
            var contactReadModels =
                await queryProcessor.ProcessAsync(
                    new GetContactListBySelfIdAndTargetUserIdQuery(request.UserId, userId));
            myContactReadModel =
                contactReadModels?.FirstOrDefault(p => p.SelfUserId == request.UserId && p.TargetUserId == userId);
            targetUserContactReadModel =
                contactReadModels?.FirstOrDefault(p => p.SelfUserId == userId && p.TargetUserId == request.UserId);
        }

        var photoReadModels =
            (await photoAppService.GetPhotosAsync(userReadModel, myContactReadModel)).ToDictionary(k => k.PhotoId);
        return await ToUserCoreAsync(request, userReadModel, photoReadModels, myContactReadModel, targetUserContactReadModel);
    }

    public async Task<List<TUser>> GetUserListAsync(IRequestWithAccessHashKeyId request, List<long> userIds,
        bool skipSetContactProperties = true,
        bool skipCheckPrivacy = true)
    {
        var userReadModels = await userAppService.GetListAsync(userIds);
        var photoReadModels = await photoAppService.GetPhotosAsync(userReadModels);
        IReadOnlyCollection<IContactReadModel>? contactReadModels = null;
        if (!skipSetContactProperties)
        {
            contactReadModels = await queryProcessor.ProcessAsync(new GetContactListQuery(request.UserId, userIds));
        }

        return await ToUserListAsync(request, userReadModels, photoReadModels, contactReadModels);
    }

    public async Task<IUserFull> ToUserFullAsync(IRequestWithAccessHashKeyId request,
        IUserReadModel userReadModel,
        IReadOnlyCollection<IPhotoReadModel>? photoReadModels,
        IReadOnlyCollection<IContactReadModel>? contactReadModels)
    {
        var userId = userReadModel.UserId;
        var isOfficialUserId = userId == MyTelegramConsts.NotificationServiceUserId;
        var phoneCallAvailable = !isOfficialUserId &&
                                 userId != request.UserId;
        var userFull = userFullConverter.ToUserFull(userReadModel);
        userFull.CanPinMessage = !isOfficialUserId;

        if (userReadModel.IsDeleted)
        {
            userFull.Settings = new TPeerSettings();
            userFull.NotifySettings = new TPeerNotifySettings();

            return userFull;
        }

        userFull.PhoneCallsAvailable = phoneCallAvailable;
        userFull.VideoCallsAvailable = phoneCallAvailable;
        userFull.PhoneCallsPrivate = isOfficialUserId;

        var photos = photoReadModels?.ToDictionary(k => k.PhotoId) ?? [];

        if (userReadModel.ProfilePhotoId != null)
        {
            if (photos.TryGetValue(userReadModel.ProfilePhotoId.Value, out var profilePhotoReadModel))
            {
                userFull.ProfilePhoto = photoConverter.ToPhoto(profilePhotoReadModel);
            }
        }

        if (userReadModel.FallbackPhotoId != null)
        {
            if (photos.TryGetValue(userReadModel.FallbackPhotoId.Value, out var fallbackPhotoReadModel))
            {
                userFull.FallbackPhoto = photoConverter.ToPhoto(fallbackPhotoReadModel);
                var profilePhotoId = userReadModel.ProfilePhotoId;

                userFull.ProfilePhoto =
                    profilePhotoId is null or 0 ? null : new TPhotoEmpty { Id = profilePhotoId.Value };
            }
        }

        if (request.UserId != userId)
        {
            var myContactReadModel =
                contactReadModels?.FirstOrDefault(p => p.SelfUserId == request.UserId && p.TargetUserId == userId);

            if (myContactReadModel != null)
            {
                userFull.Note = myContactReadModel.Note;

                if (myContactReadModel.PhotoId != null)
                {
                    if (photos.TryGetValue(myContactReadModel.PhotoId.Value, out var photoReadModel))
                    {
                        userFull.PersonalPhoto = photoConverter.ToPhoto(photoReadModel);
                        userFull.ProfilePhoto ??= userFull.PersonalPhoto;
                    }
                }
            }
        }

        return userFull;
    }

    public async Task<IUserFull> GetUserFullAsync(IRequestWithAccessHashKeyId request, long userId)
    {
        var userReadModel = await userAppService.GetAsync(userId);
        IReadOnlyCollection<IContactReadModel>? contactReadModels = null;
        IContactReadModel? myContactReadModel = null;
        if (request.UserId != userId)
        {
            contactReadModels =
                await queryProcessor.ProcessAsync(
                    new GetContactListBySelfIdAndTargetUserIdQuery(request.UserId, userId));
            myContactReadModel =
                contactReadModels?.FirstOrDefault(p => p.SelfUserId == request.UserId && p.TargetUserId == userId);
        }

        var photoReadModels = await photoAppService.GetPhotosAsync(userReadModel, myContactReadModel);

        return await ToUserFullAsync(request, userReadModel, photoReadModels, contactReadModels);
    }

    public async Task<TUser> ToUserAsync(IRequestWithAccessHashKeyId request, IUserReadModel userReadModel,
        IReadOnlyCollection<IPhotoReadModel>? photoReadModels = null,
        IContactReadModel? contactReadModel = null,
        IContactReadModel? targetUserContactReadModel = null)
    {
        var photos = photoReadModels?.ToDictionary(k => k.PhotoId);
        return await ToUserCoreAsync(request, userReadModel, photos, contactReadModel, targetUserContactReadModel);
    }

    public async Task<List<TUser>> ToUserListAsync(IRequestWithAccessHashKeyId request,
        IReadOnlyCollection<IUserReadModel> userReadModels,
        IReadOnlyCollection<IPhotoReadModel>? photoReadModels = null,
        IReadOnlyCollection<IContactReadModel>? contactReadModels = null)
    {
        var users = new List<TUser>();

        var photos = photoReadModels?
            .DistinctBy(p => p.PhotoId)
            .ToDictionary(k => k.PhotoId) ?? [];

        var targetUserContacts = contactReadModels?
            .Where(p => p.TargetUserId == request.UserId)
            .DistinctBy(p => p.SelfUserId)
            .ToDictionary(k => k.SelfUserId) ?? [];

        var myContacts = contactReadModels?
            .Where(p => p.SelfUserId == request.UserId)
            .DistinctBy(p => p.TargetUserId)
            .ToDictionary(k => k.TargetUserId) ?? [];

        foreach (var userReadModel in userReadModels)
        {
            myContacts.TryGetValue(userReadModel.UserId, out var myContactReadModel);
            targetUserContacts.TryGetValue(userReadModel.UserId, out var targetUserContactReadModel);
            var user = await ToUserCoreAsync(request, userReadModel, photos, myContactReadModel,
                targetUserContactReadModel);
            users.Add(user);
        }

        return users;
    }

    private async Task<TUser> ToUserCoreAsync(IRequestWithAccessHashKeyId request, IUserReadModel userReadModel,
        Dictionary<long, IPhotoReadModel>? photoReadModels = null,
        IContactReadModel? myContactReadModel = null,
        IContactReadModel? targetUserContactReadModel = null)
    {
        var user = userConverter.ToUser(userReadModel);
        user.AccessHash = 0;
        if (request.AccessHashKeyId != 0)
        {
            user.AccessHash = accessHashHelper2.GenerateAccessHash(request.UserId, request.AccessHashKeyId,
                userReadModel.UserId, AccessHashType.User);
        }

        if (userReadModel.IsDeleted)
        {
            user.Deleted = true;
            user.Photo = null;

            return user;
        }

        if (request.UserId == userReadModel.UserId)
        {
            user.Self = true;
            user.SendPaidMessagesStars = null;
        }

        user.Status = await userStatusCacheAppService.GetUserStatusAsync(user.Id);
        var photos = photoReadModels ?? [];
        SetUserProfilePhoto(userReadModel, user, photos);
        SetContactPersonalProfilePhoto(user, photos, myContactReadModel);

        return user;
    }

    private void SetContactPersonalProfilePhoto(TUser user, Dictionary<long, IPhotoReadModel> photos,
        IContactReadModel? contactReadModel)
    {
        if (contactReadModel != null)
        {
            user.Contact = true;
            user.FirstName = contactReadModel.FirstName;
            if (!string.IsNullOrEmpty(contactReadModel.LastName))
            {
                user.LastName = contactReadModel.LastName;
            }

            if (contactReadModel.PhotoId != null)
            {
                if (photos.TryGetValue(contactReadModel.PhotoId.Value, out var photoReadModel))
                {
                    user.Photo = photoConverter.ToProfilePhoto(photoReadModel);
                    if (user.Photo is TUserProfilePhoto profilePhoto)
                    {
                        profilePhoto.Personal = true;
                    }
                }
            }
        }
    }

    private void SetUserProfilePhoto(IUserReadModel userReadModel,
        TUser user, Dictionary<long, IPhotoReadModel> photoReadModels)
    {
        if (userReadModel.ProfilePhotoId != null)
        {
            if (photoReadModels.TryGetValue(userReadModel.ProfilePhotoId.Value, out var photoReadModel))
            {
                user.Photo = photoConverter.ToProfilePhoto(photoReadModel);
            }
        }
    }
}