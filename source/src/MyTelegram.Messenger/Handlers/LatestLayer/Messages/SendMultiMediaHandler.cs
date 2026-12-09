namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Send an <a href="https://corefork.telegram.org/api/files#albums-grouped-media">album or grouped media</a>
/// Possible errors
/// Code Type Description
/// 403 ALLOW_PAYMENT_REQUIRED_%d This peer charges %d <a href="https://corefork.telegram.org/api/stars">Telegram Stars</a> per message, but the <code>allow_paid_stars</code> was not set or its value is smaller than %d.
/// 400 BUSINESS_CONNECTION_INVALID The <code>connection_id</code> passed to the wrapping <a href="https://corefork.telegram.org/api/business">invokeWithBusinessConnection</a> call is invalid.
/// 400 BUSINESS_PEER_INVALID Messages can't be set to the specified peer through the current <a href="https://corefork.telegram.org/api/business#connected-bots">business connection</a>.
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 400 CHAT_FORWARDS_RESTRICTED You can't forward messages from a protected chat.
/// 403 CHAT_SEND_MEDIA_FORBIDDEN You can't send media in this chat.
/// 403 CHAT_SEND_PHOTOS_FORBIDDEN You can't send photos in this chat.
/// 403 CHAT_SEND_VIDEOS_FORBIDDEN You can't send videos in this chat.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// 400 EFFECT_ID_INVALID The specified effect ID is invalid.
/// 400 ENTITY_BOUNDS_INVALID A specified <a href="https://corefork.telegram.org/api/entities#entity-length">entity offset or length</a> is invalid, see <a href="https://corefork.telegram.org/api/entities#entity-length">here »</a> for info on how to properly compute the entity offset/length.
/// 400 FILE_REFERENCE_%d_EMPTY  
/// 400 FILE_REFERENCE_%d_EXPIRED The file reference of the media file at index %d in the passed media array expired, it <a href="https://corefork.telegram.org/api/file-references">must be refreshed as specified in the documentation</a>. .
/// 400 FILE_REFERENCE_%d_INVALID The <a href="https://corefork.telegram.org/api/file-references">file reference</a> of the media file at index %d in the passed media array is invalid.
/// 400 MEDIA_CAPTION_TOO_LONG The caption is too long.
/// 400 MEDIA_EMPTY The provided media object is invalid.
/// 400 MEDIA_INVALID Media invalid.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 MULTI_MEDIA_TOO_LONG Too many media files for album.
/// 406 PEER_ID_INVALID The provided peer id is invalid.
/// 400 QUICK_REPLIES_BOT_NOT_ALLOWED <a href="https://corefork.telegram.org/api/business#quick-reply-shortcuts">Quick replies</a> cannot be used by bots.
/// 400 QUICK_REPLIES_TOO_MUCH A maximum of <a href="https://corefork.telegram.org/api/config#quick-replies-limit">appConfig.<code>quick_replies_limit</code></a> shortcuts may be created, the limit was reached.
/// 500 RANDOM_ID_DUPLICATE You provided a random ID that was already used.
/// 400 RANDOM_ID_EMPTY Random ID empty.
/// 400 REPLY_MESSAGES_TOO_MUCH Each shortcut can contain a maximum of <a href="https://corefork.telegram.org/api/config#quick-reply-messages-limit">appConfig.<code>quick_reply_messages_limit</code></a> messages, the limit was reached.
/// 400 REPLY_TO_INVALID The specified <code>reply_to</code> field is invalid.
/// 400 SCHEDULE_DATE_TOO_LATE You can't schedule a message this far in the future.
/// 400 SCHEDULE_TOO_MUCH There are too many scheduled messages.
/// 400 SEND_AS_PEER_INVALID You can't send messages as the specified peer.
/// 420 SLOWMODE_WAIT_%d Slowmode is enabled in this chat: wait %d seconds before sending another message to this chat.
/// 400 TOPIC_CLOSED This topic was closed, you can't send messages to it anymore.
/// 400 TOPIC_DELETED The specified topic was deleted.
/// 400 USER_BANNED_IN_CHANNEL You're banned from sending messages in supergroups/channels.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.sendMultiMedia"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class SendMultiMediaHandler(IMessageAppService messageAppService, IMediaHelper mediaHelper,
 IPeerHelper peerHelper, IRandomHelper randomHelper, IUserAppService userAppService) : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestSendMultiMedia, MyTelegram.Schema.IUpdates>
{
    protected override async Task<IUpdates> HandleCoreAsync(IRequestInput input, RequestSendMultiMedia obj)
    {
        if (obj.MultiMedia.Count > 10)
        {
            RpcErrors.RpcErrors400.MultiMediaTooLong.ThrowRpcError();
        }

        var senderUserId = input.ConnectedBotData?.UserId ?? input.UserId;
        var toPeer = peerHelper.GetPeer(obj.Peer, senderUserId);
        if (input.ConnectedBotData == null && obj.QuickReplyShortcut != null &&
            toPeer.PeerType != PeerType.Self && (toPeer.PeerType != PeerType.User || toPeer.PeerId != senderUserId))
        {
            RpcErrors.RpcErrors400.PeerIdInvalid.ThrowRpcError();
        }
        if (obj.MultiMedia.Any(p => !string.IsNullOrEmpty(p.Message) || p.Entities?.Count > 0))
        {
            var senderUserReadModel = await userAppService.GetAsync(senderUserId);
            foreach (var inputSingleMedia in obj.MultiMedia)
            {
                MessageContentValidator.ValidateCaption(inputSingleMedia.Message, inputSingleMedia.Entities, false);
            }
        }
        var groupId = randomHelper.NextInt64();
        var groupItemCount = obj.MultiMedia.Count;
        var requestInfo = input.ToRequestInfo();
        int? topMsgId = null;
        if (obj.ReplyTo is TInputReplyToMessage replyToMessage)
        {
            topMsgId = replyToMessage.TopMsgId;
        }

        var sendAs = peerHelper.GetPeer(obj.SendAs, senderUserId);
        var inputs = new List<SendMessageInput>();
        foreach (var inputSingleMedia in obj.MultiMedia)
        {
            var media = await mediaHelper.SaveMediaAsync(input, inputSingleMedia.Media);
            var sendMessageInput = new SendMessageInput(requestInfo, senderUserId, peerHelper.GetPeer(obj.Peer, senderUserId), inputSingleMedia.Message, inputSingleMedia.RandomId, ClearDraft: obj.ClearDraft, Entities: inputSingleMedia.Entities, Media: media, //replyToMsgId: replyToMsgId,
 InputReplyTo: obj.ReplyTo, SendMessageType: SendMessageType.Media, MessageType: mediaHelper.GeMessageType(media), GroupId: groupId, GroupItemCount: groupItemCount, TopMsgId: topMsgId, SendAs: sendAs, IsSendGroupedMessage: true, Silent: obj.Silent, InvertMedia: obj.InvertMedia, NoForwards: obj.Noforwards);
            inputs.Add(sendMessageInput);
        }

        await messageAppService.SendMessageAsync(inputs);
        return null!;
    }
}