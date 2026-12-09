using Google.Protobuf;
using MyTelegram.Domain.Aggregates.Photo;

namespace MyTelegram.Messenger.Services.Impl;

public class MediaHelper(
    IOptionsMonitor<MyTelegramMessengerServerOptions> options,
    ICacheManager<UserCacheItem> cacheManager,
    IQueryProcessor queryProcessor,
    IAccessHashHelper2 accessHashHelper2,
    IPeerHelper peerHelper,
    IObjectMapper objectMapper,
    ICommandBus commandBus,
    ILogger<MediaHelper> logger)
    : IMediaHelper, ITransientDependency
{
    public MessageType GeMessageType(IMessageMedia? media)
    {
        if (media == null)
        {
            return MessageType.Text;
        }

        return media switch
        {
            TMessageMediaContact => MessageType.Contacts,
            TMessageMediaDice => MessageType.Game,
            TMessageMediaDocument doc => GetDocumentMessageType(doc),
            TMessageMediaEmpty => MessageType.Text,
            TMessageMediaGame => MessageType.Game,
            TMessageMediaPhoto => MessageType.Photo,
            TMessageMediaPoll => MessageType.Poll,
            TMessageMediaUnsupported => MessageType.Text,
            TMessageMediaWebPage => MessageType.Url,
            TMessageMediaStory => MessageType.Text,
            _ => throw new ArgumentOutOfRangeException(nameof(media))
        };
    }

    private static MessageType GetDocumentMessageType(TMessageMediaDocument mediaDocument)
    {
        if (mediaDocument.Document is not TDocument document || document.Attributes.Count == 0)
        {
            return MessageType.Document;
        }

        var isVideo = false;
        var isRoundVideo = false;
        var isAudio = false;
        var isVoice = false;

        foreach (var attribute in document.Attributes)
        {
            switch (attribute)
            {
                case TDocumentAttributeAnimated:
                    return MessageType.Gif;
                case TDocumentAttributeVideo videoAttr:
                    isVideo = true;
                    if (videoAttr.RoundMessage)
                    {
                        isRoundVideo = true;
                    }
                    break;
                case TDocumentAttributeAudio audioAttr:
                    isAudio = true;
                    if (audioAttr.Voice)
                    {
                        isVoice = true;
                    }
                    break;
            }
        }

        if (isVideo)
        {
            return MessageType.Video;
        }

        if (isVoice)
        {
            return MessageType.Voice;
        }

        if (isAudio)
        {
            return MessageType.Music;
        }

        return MessageType.Document;
    }

    private static readonly TimeSpan MediaGrpcDeadline = TimeSpan.FromSeconds(30);

    public Task<IMessageMedia?> SaveMediaAsync(IRequestWithAccessHashKeyId request, IInputMedia? media)
    {
        return SaveMediaCoreAsync(media, request.UserId);
    }

    //public async Task CreateProfilePhotoFromDocumentAsync(long documentId, long userId, long newPhotoId)
    //{
    //    var client = GrpcClientFactory.CreateMediaServiceClient(options.CurrentValue.FileServerGrpcServiceUrl);
    //    var r = await client.CreatePhotoFromDocumentAsync(new CreatePhotoFromDocumentRequest
    //    {
    //        DocumentId = documentId,
    //        UserId = userId,
    //        NewPhotoId = newPhotoId
    //    }, GrpcClientFactory.CreateCallOptions(MediaGrpcDeadline));
    //}

    private async Task CreatePhotoAsync(IRequestWithAccessHashKeyId request, IPhoto photo, bool hasVideo, int size,
        bool addToUserProfilePhotos, long ownerUserId)
    {

        switch (photo)
        {
            case TPhoto photo1:
                var accessHash = accessHashHelper2.GenerateAccessHash(request.UserId, request.AccessHashKeyId, photo1.Id, AccessHashType.Photo);
                photo1.AccessHash = accessHash;
                var command = new CreatePhotoCommand(PhotoId.Create(photo1.Id),
                    ownerUserId == 0 ? request.UserId : ownerUserId,
                    new PhotoItem(photo1.Id, accessHash, photo1.FileReference, photo1.Date,
                        photo1.DcId,
                        size,
                        false,
                        hasVideo,
                        IsProfilePhoto: addToUserProfilePhotos,
                        Sizes2: [.. photo1.Sizes],
                        VideoSizes2: photo1.VideoSizes?.ToList()
                    )
                );
                await commandBus.PublishAsync(command);
                break;
        }
    }

    private List<PhotoSize>? ToPhotoSize(TVector<IPhotoSize> photoSizes)
    {
        List<PhotoSize>? sizes = null;
        foreach (var photoSize in photoSizes)
        {
            switch (photoSize)
            {
                case TPhotoSize photoSize1:
                    sizes ??= [];
                    sizes.Add(new PhotoSize(photoSize1.W, photoSize1.H, photoSize1.Size, photoSize1.Type));
                    break;
            }
        }

        return sizes;
    }

    private List<VideoSize>? ToVideoSizes(TVector<IVideoSize>? videoSizes)
    {
        List<VideoSize>? sizes = null;
        foreach (var videoSize in videoSizes ?? [])
        {
            switch (videoSize)
            {
                case TVideoSize videoSize1:
                    sizes ??= [];
                    sizes.Add(new VideoSize(videoSize1.W, videoSize1.H, videoSize1.Size, videoSize1.Type, videoSize1.VideoStartTs ?? 0));
                    break;
            }
        }

        return sizes;
    }

    public async Task<SavePhotoResult> SavePhotoAsync(long reqMsgId,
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
        )
    {
        var client = GrpcClientFactory.CreateMediaServiceClient(options.CurrentValue.FileServerGrpcServiceUrl);

        var r = await client.SavePhotoAsync(new SavePhotoRequest
        {
            UserId = request.UserId,
            FileId = fileId,
            HasVideo = hasVideo,
            Md5 = md5 ?? string.Empty,
            Name = name ?? string.Empty,
            Parts = parts,
            ReqMsgId = reqMsgId,
            VideoStartTs = videoStartTs ?? 0,
            VideoEmojiMarkup = videoEmojiMarkup == null ? ByteString.Empty : ByteString.CopyFrom(videoEmojiMarkup.ToBytes()),
            IsProfilePhoto = isProfilePhoto,
            VideoFileId = videoFileId,
            VideoParts = videoParts,
            VideoMd5 = videoMd5 ?? string.Empty

        }, GrpcClientFactory.CreateCallOptions(MediaGrpcDeadline)).ResponseAsync;

        var photo = r.Photo.Memory.ToTObject<IPhoto>();
        await CreatePhotoAsync(request, photo, hasVideo, (int)r.Size, addToUserProfilePhotos, ownerUserId);

        return new SavePhotoResult(r.PhotoId, r.Photo.Memory.ToTObject<IPhoto>());
    }

    private async Task<TMessageMediaContact> CreateMediaContactAsync(TInputMediaContact inputMediaContact)
    {
        var cachedUserItem = await cacheManager
                .GetAsync(UserCacheItem.GetCacheKey(inputMediaContact.PhoneNumber))
            ;
        return new TMessageMediaContact
        {
            FirstName = inputMediaContact.FirstName,
            LastName = inputMediaContact.LastName ?? string.Empty,
            PhoneNumber = inputMediaContact.PhoneNumber?.ToPhoneNumberWithPlus() ?? string.Empty,
            Vcard = inputMediaContact.Vcard ?? string.Empty,
            UserId = cachedUserItem?.UserId ?? 0
        };
    }

    private IMessageMedia CreateMediaDice(TInputMediaDice inputMediaDice)
    {
        int value;// dice value: 1-6
        switch (inputMediaDice.Emoticon)
        {
            case "🎰": // Slot machine, value: 0-65
                value = Random.Shared.Next(0, 65);
                break;
            case "⚽️":
            case "🏀":
                value = Random.Shared.Next(1, 6);
                break;
            default:// dice value: 1-6
                value = Random.Shared.Next(1, 7);
                break;
        }

        return new TMessageMediaDice
        {
            Emoticon = inputMediaDice.Emoticon,
            Value = value
        };
    }

    private IMessageMedia CreateMediaGeoLive(TInputMediaGeoLive inputMediaGeoLive)
    {
        IGeoPoint geo = new TGeoPointEmpty();
        if (inputMediaGeoLive.GeoPoint is TInputGeoPoint inputGeoPoint1)
        {
            geo = new TGeoPoint
            {
                AccuracyRadius = inputGeoPoint1.AccuracyRadius,
                Lat = inputGeoPoint1.Lat,
                Long = inputGeoPoint1.Long,
                AccessHash = Random.Shared.NextInt64()
            };
        }

        return new TMessageMediaGeoLive
        {
            Heading = inputMediaGeoLive.Heading,
            Period = inputMediaGeoLive.Period ?? 0,
            ProximityNotificationRadius = inputMediaGeoLive.ProximityNotificationRadius,
            Geo = geo
        };
    }

    private IMessageMedia CreateMediaGeoPoint(TInputMediaGeoPoint inputMediaGeoPoint)
    {
        switch (inputMediaGeoPoint.GeoPoint)
        {
            case TInputGeoPoint inputGeoPoint1:
                return new TMessageMediaGeo
                {
                    Geo = new TGeoPoint
                    {
                        AccuracyRadius = inputGeoPoint1.AccuracyRadius,
                        Lat = inputGeoPoint1.Lat,
                        Long = inputGeoPoint1.Long,
                        AccessHash = Random.Shared.NextInt64()
                    }
                };
        }

        return new TMessageMediaGeo
        {
            Geo = new TGeoPointEmpty()
        };
    }

    private async Task<IMessageMedia> CreateMediaOnFileServerAsync(IInputMedia media, long userId)
    {
        try
        {
            var client = GrpcClientFactory.CreateMediaServiceClient(options.CurrentValue.FileServerGrpcServiceUrl);
            var r = await client.SaveMediaAsync(new SaveMediaRequest
            {
                Media = ByteString.CopyFrom(media.ToBytes()),
                // Uploads are bound to the uploading user
                UserId = userId
            }, GrpcClientFactory.CreateCallOptions(MediaGrpcDeadline))
                .ResponseAsync;
            return r.Media.Memory.ToTObject<IMessageMedia>();
        }
        catch (Grpc.Core.RpcException grpcEx) when (grpcEx.StatusCode is Grpc.Core.StatusCode.DeadlineExceeded or Grpc.Core.StatusCode.Unavailable or Grpc.Core.StatusCode.Cancelled or Grpc.Core.StatusCode.Internal)
        {
            logger.FileServerGrpcTransientFailure(grpcEx, grpcEx.StatusCode);
            new RpcError(500, "INTERNAL").ThrowRpcError();
        }
        catch (Exception ex)
        {
            logger.SaveMediaFailed(ex);
            RpcErrors.RpcErrors400.FileIdInvalid.ThrowRpcError();
        }

        throw new InvalidOperationException();
    }

    private async Task<IMessageMedia> CreateMediaPollAsync(TInputMediaPoll inputMediaPoll, long userId)
    {
        IMessageMedia? attachedMedia = null;
        if (inputMediaPoll.AttachedMedia != null)
        {
            attachedMedia = await SaveMediaCoreAsync(inputMediaPoll.AttachedMedia, userId);
        }

        return new TMessageMediaPoll
        {
            Poll = inputMediaPoll.Poll,
            Results = new TPollResults(),
            AttachedMedia = attachedMedia
        };
    }

    private async Task<IMessageMedia?> SaveMediaCoreAsync(IInputMedia? media, long userId)
    {
        switch (media)
        {
            case TInputMediaContact inputMediaContact:
                return await CreateMediaContactAsync(inputMediaContact);
            case TInputMediaDice inputMediaDice:
                return CreateMediaDice(inputMediaDice);
            case TInputMediaDocument:
            case TInputMediaDocumentExternal:
            case TInputMediaPhoto:
            case TInputMediaPhotoExternal:
            case TInputMediaUploadedDocument:
            case TInputMediaUploadedPhoto:


                return await CreateMediaOnFileServerAsync(media, userId);
            case TInputMediaPaidMedia inputMediaPaidMedia:
                var messageMediaPaidMedia = new TMessageMediaPaidMedia
                {
                    StarsAmount = inputMediaPaidMedia.StarsAmount,
                    ExtendedMedia = []
                };
                foreach (var extendedMedia in inputMediaPaidMedia.ExtendedMedia)
                {
                    // Photo/Video
                    var messageMedia = await CreateMediaOnFileServerAsync(extendedMedia, userId);
                    messageMediaPaidMedia.ExtendedMedia.Add(new TMessageExtendedMedia
                    {
                        Media = messageMedia
                    });
                }

                return messageMediaPaidMedia;

            case TInputMediaGame:
            case TInputMediaInvoice:
                throw new NotImplementedException();
            case TInputMediaEmpty:
                return new TMessageMediaEmpty();
            case TInputMediaGeoLive inputMediaGeoLive:
                return CreateMediaGeoLive(inputMediaGeoLive);
            case TInputMediaGeoPoint inputMediaGeoPoint:
                return CreateMediaGeoPoint(inputMediaGeoPoint);
            case TInputMediaPoll inputMediaPoll:
                return await CreateMediaPollAsync(inputMediaPoll, userId);
           
            case TInputMediaTodo inputMediaTodo:
                return new TMessageMediaToDo
                {
                    Todo = inputMediaTodo.Todo
                };
         
            default:
                return null;
                //throw new ArgumentOutOfRangeException(nameof(media));
        }
    }
}
