namespace MyTelegram.Messenger.Services.Interfaces;

public interface IMediaHelper
{
    MessageType GeMessageType(IMessageMedia? media);

    Task<IMessageMedia?> SaveMediaAsync(IRequestWithAccessHashKeyId request, IInputMedia? media);

    Task<SavePhotoResult> SavePhotoAsync(long reqMsgId,
        IRequestWithAccessHashKeyId request,
        long fileId,
        bool hasVideo,
        double? videoStartTs,
        int parts,
        string? name,
        string? md5,
        IVideoSize? videoEmojiMarkup = null,
        bool isProfilePhoto = false,
        long videoFileId = 0,
        int videoParts = 0,
        string? videoMd5 = null,
        bool addToUserProfilePhotos = false,
        long ownerUserId = 0
    );
    //Task CreateProfilePhotoFromDocumentAsync(long documentId, long userId, long newPhotoId);
}