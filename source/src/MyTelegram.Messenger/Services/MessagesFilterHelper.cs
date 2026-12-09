namespace MyTelegram.Messenger.Services;

public static class MessagesFilterHelper
{
    public static (MessageSearchFilterType FilterType, MessageType LegacyMessageType, bool PhoneCallMissedOnly) ParseFilter(IMessagesFilter? filter)
    {
        switch (filter)
        {
            case null:
            case TInputMessagesFilterEmpty:
                return (MessageSearchFilterType.None, MessageType.Unknown, false);
            case TInputMessagesFilterPhotos:
                return (MessageSearchFilterType.Photos, MessageType.Photo, false);
            case TInputMessagesFilterVideo:
                return (MessageSearchFilterType.Video, MessageType.Video, false);
            case TInputMessagesFilterPhotoVideo:
                return (MessageSearchFilterType.PhotoVideo, MessageType.Unknown, false);
            case TInputMessagesFilterDocument:
                return (MessageSearchFilterType.Document, MessageType.Document, false);
            case TInputMessagesFilterUrl:
                return (MessageSearchFilterType.Url, MessageType.Url, false);
            case TInputMessagesFilterGif:
                return (MessageSearchFilterType.Gif, MessageType.Gif, false);
            case TInputMessagesFilterVoice:
                return (MessageSearchFilterType.Voice, MessageType.Voice, false);
            case TInputMessagesFilterMusic:
                return (MessageSearchFilterType.Music, MessageType.Music, false);
            case TInputMessagesFilterRoundVideo:
                return (MessageSearchFilterType.RoundVideo, MessageType.Unknown, false);
            case TInputMessagesFilterRoundVoice:
                return (MessageSearchFilterType.RoundVoice, MessageType.Unknown, false);
            case TInputMessagesFilterPhoneCalls phoneCalls:
                return (MessageSearchFilterType.PhoneCalls, MessageType.Unknown, phoneCalls.Missed);
            case TInputMessagesFilterChatPhotos:
                return (MessageSearchFilterType.ChatPhotos, MessageType.Unknown, false);
            case TInputMessagesFilterMyMentions:
                return (MessageSearchFilterType.MyMentions, MessageType.MyMentions, false);
            case TInputMessagesFilterPinned:
                return (MessageSearchFilterType.Pinned, MessageType.Pinned, false);
            case TInputMessagesFilterPoll:
                return (MessageSearchFilterType.Poll, MessageType.Poll, false);
            case TInputMessagesFilterContacts:
                return (MessageSearchFilterType.Contacts, MessageType.Contacts, false);
            case TInputMessagesFilterGeo:
                return (MessageSearchFilterType.Geo, MessageType.Unknown, false);
            default:
                RpcErrors.RpcErrors400.InputFilterInvalid.ThrowRpcError();
                return default;
        }
    }
}
