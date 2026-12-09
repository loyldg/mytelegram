namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Change the photo of a <a href="https://corefork.telegram.org/api/channel">channel/supergroup</a>
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 403 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 400 CHAT_NOT_MODIFIED No changes were made to chat information because the new information you passed is identical to the current information.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// 400 FILE_PARTS_INVALID The number of file parts is invalid.
/// 400 FILE_REFERENCE_INVALID The specified <a href="https://corefork.telegram.org/api/file-references">file reference</a> is invalid.
/// 400 IMAGE_PROCESS_FAILED Failure while processing image.
/// 400 PEER_ID_INVALID The provided peer id is invalid.
/// 400 PHOTO_CROP_SIZE_SMALL Photo is too small.
/// 400 PHOTO_EXT_INVALID The extension of the photo is invalid.
/// 400 PHOTO_FILE_MISSING Profile photo file missing.
/// 400 PHOTO_INVALID Photo invalid.
/// 400 STICKER_MIME_INVALID The specified sticker MIME type is invalid.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.editPhoto"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class EditPhotoHandler(IMediaHelper mediaHelper, ICommandBus commandBus, IRandomHelper randomHelper, IChannelAdminRightsChecker channelAdminRightsChecker, IPhotoAppService photoAppService, ILayeredService<IPhotoConverter> layeredPhotoService) : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestEditPhoto, MyTelegram.Schema.IUpdates>
{
    protected override async Task<IUpdates> HandleCoreAsync(IRequestInput input, RequestEditPhoto obj)
    {
        long channelId = 0;
        if (obj.Channel is TInputChannel inputChannel)
        {
            channelId = inputChannel.ChannelId;
        }
        else
        {
            throw new NotImplementedException();
        }

        await channelAdminRightsChecker.CheckAdminRightAsync(obj.Channel, input.UserId, adminRights => adminRights.ChangeInfo);
        long? photoId = null;
        IMessageAction messageAction;
        switch (obj.Photo)
        {
            case Schema.TInputChatUploadedPhoto inputChatUploadedPhoto:
                {
                    // tdesktop and Android send the static cover (file) together with the animation (video),
                    // both inputFile and inputFileBig are supported
                    var file = inputChatUploadedPhoto.File;
                    var video = inputChatUploadedPhoto.Video;
                    var name = file switch
                    {
                        TInputFile inputFile => inputFile.Name,
                        TInputFileBig inputFileBig => inputFileBig.Name,
                        _ => string.Empty
                    };
                    var r = await mediaHelper.SavePhotoAsync(input.ReqMsgId, input, file.GetFileId(), video != null,
                        inputChatUploadedPhoto.VideoStartTs, file.GetFileParts(), name,
                        file.GetFileMd5Checksum() ?? string.Empty, inputChatUploadedPhoto.VideoEmojiMarkup, true,
                        video.GetFileId(), video.GetFileParts(), video.GetFileMd5Checksum());
                    photoId = r.PhotoId;
                    messageAction = new TMessageActionChatEditPhoto { Photo = r.Photo };
                }

                break;
            case TInputChatPhoto { Id: TInputPhoto inputPhoto }:
                {
                    // Reuse an existing photo, nothing has to be uploaded
                    var photoReadModel = await photoAppService.GetAsync(inputPhoto.Id, false);
                    if (photoReadModel == null!)
                    {
                        RpcErrors.RpcErrors400.PhotoInvalid.ThrowRpcError();
                    }

                    photoId = photoReadModel.PhotoId;
                    messageAction = new TMessageActionChatEditPhoto
                    {
                        Photo = layeredPhotoService.Converter.ToPhoto(photoReadModel)
                    };
                }

                break;
            case TInputChatPhoto:
            case TInputChatPhotoEmpty:
                // Remove the current photo
                messageAction = new TMessageActionChatDeletePhoto();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(obj.Photo));
        }

        var command = new EditChannelPhotoCommand(ChannelId.Create(channelId), input.ToRequestInfo(), photoId, messageAction, randomHelper.NextInt64());
        await commandBus.PublishAsync(command);
        return null!;
    }
}