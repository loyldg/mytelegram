namespace MyTelegram.Messenger.Services.Impl;

public enum MessageSendRight
{
    Plain,
    Photos,
    Videos,
    RoundVideos,
    Audios,
    Voices,
    Docs,
    Stickers,
    Gifs,
    Polls,
    Games
}

/// <summary>
/// Maps the content of a message to the banned rights of a supergroup/channel.
/// The mapping follows the clients (tdesktop HistoryItem::requiredSendRight):
/// photos, documents by their attributes, polls and games have their own rights, everything else (text, geo, contacts, dice...) needs send_plain.
/// send_media is the legacy flag that bans every kind of media, link previews are controlled by embed_links.
/// </summary>
public static class ChannelSendRightsChecker
{
    public static MessageSendRight? GetRequiredMediaRight(IMessageMedia? media)
    {
        switch (media)
        {
            case null:
            case TMessageMediaWebPage:
                return null;
            case TMessageMediaPhoto:
                return MessageSendRight.Photos;
            case TMessageMediaDocument messageMediaDocument:
                return GetDocumentRight(messageMediaDocument);
            case TMessageMediaPoll:
                return MessageSendRight.Polls;
            case TMessageMediaGame:
                return MessageSendRight.Games;
            default:
                return MessageSendRight.Plain;
        }
    }

    public static bool IsLinkPreview(IMessageMedia? media) => media is TMessageMediaWebPage;

    /// <summary>
    /// Returns the error for the first banned right the message needs, null if the message can be sent.
    /// </summary>
    /// <param name="rights">The default banned rights of the chat or the restrictions of the member</param>
    /// <param name="isMemberRestriction">Restrictions of a member are reported as USER_BANNED_IN_CHANNEL</param>
    public static RpcError? GetSendError(ChatBannedRights rights, string? message, IMessageMedia? media,
        bool isMemberRestriction)
    {
        var mediaRight = GetRequiredMediaRight(media);
        if (mediaRight == null)
        {
            if (!string.IsNullOrEmpty(message) && rights.SendPlain)
            {
                return isMemberRestriction
                    ? RpcErrors.RpcErrors400.UserBannedInChannel
                    : RpcErrors.RpcErrors403.ChatSendPlainForbidden;
            }
        }
        else
        {
            if (rights.SendMedia)
            {
                return isMemberRestriction
                    ? RpcErrors.RpcErrors400.UserBannedInChannel
                    : RpcErrors.RpcErrors403.ChatSendMediaForbidden;
            }

            if (IsBanned(rights, mediaRight.Value))
            {
                return isMemberRestriction
                    ? RpcErrors.RpcErrors400.UserBannedInChannel
                    : GetForbiddenError(mediaRight.Value);
            }
        }

        return null;
    }

    private static MessageSendRight GetDocumentRight(TMessageMediaDocument messageMediaDocument)
    {
        var attributes = (messageMediaDocument.Document as TDocument)?.Attributes;
        if (attributes != null)
        {
            if (attributes.Any(p => p is TDocumentAttributeSticker or TDocumentAttributeCustomEmoji))
            {
                return MessageSendRight.Stickers;
            }

            if (attributes.Any(p => p is TDocumentAttributeAnimated))
            {
                return MessageSendRight.Gifs;
            }

            var videoAttribute = attributes.OfType<TDocumentAttributeVideo>().FirstOrDefault();
            if (videoAttribute != null)
            {
                return videoAttribute.RoundMessage ? MessageSendRight.RoundVideos : MessageSendRight.Videos;
            }

            var audioAttribute = attributes.OfType<TDocumentAttributeAudio>().FirstOrDefault();
            if (audioAttribute != null)
            {
                return audioAttribute.Voice ? MessageSendRight.Voices : MessageSendRight.Audios;
            }
        }

        if (messageMediaDocument.Round)
        {
            return MessageSendRight.RoundVideos;
        }

        if (messageMediaDocument.Voice)
        {
            return MessageSendRight.Voices;
        }

        return messageMediaDocument.Video ? MessageSendRight.Videos : MessageSendRight.Docs;
    }

    private static bool IsBanned(ChatBannedRights rights, MessageSendRight right)
    {
        return right switch
        {
            MessageSendRight.Plain => rights.SendPlain,
            MessageSendRight.Photos => rights.SendPhotos,
            MessageSendRight.Videos => rights.SendVideos,
            MessageSendRight.RoundVideos => rights.SendRoundVideos,
            MessageSendRight.Audios => rights.SendAudios,
            MessageSendRight.Voices => rights.SendVoices,
            MessageSendRight.Docs => rights.SendDocs,
            MessageSendRight.Stickers => rights.SendStickers,
            MessageSendRight.Gifs => rights.SendGifs,
            MessageSendRight.Polls => rights.SendPolls,
            MessageSendRight.Games => rights.SendGames,
            _ => false
        };
    }

    private static RpcError GetForbiddenError(MessageSendRight right)
    {
        return right switch
        {
            MessageSendRight.Plain => RpcErrors.RpcErrors403.ChatSendPlainForbidden,
            MessageSendRight.Photos => RpcErrors.RpcErrors403.ChatSendPhotosForbidden,
            MessageSendRight.Videos => RpcErrors.RpcErrors403.ChatSendVideosForbidden,
            MessageSendRight.RoundVideos => RpcErrors.RpcErrors403.ChatSendRoundvideosForbidden,
            MessageSendRight.Audios => RpcErrors.RpcErrors403.ChatSendAudiosForbidden,
            MessageSendRight.Voices => RpcErrors.RpcErrors403.ChatSendVoicesForbidden,
            MessageSendRight.Docs => RpcErrors.RpcErrors403.ChatSendDocsForbidden,
            MessageSendRight.Stickers => RpcErrors.RpcErrors403.ChatSendStickersForbidden,
            MessageSendRight.Gifs => RpcErrors.RpcErrors403.ChatSendGifsForbidden,
            MessageSendRight.Polls => RpcErrors.RpcErrors403.ChatSendPollForbidden,
            MessageSendRight.Games => RpcErrors.RpcErrors403.ChatSendGameForbidden,
            _ => RpcErrors.RpcErrors403.ChatSendMediaForbidden
        };
    }
}
