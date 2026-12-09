namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Forwards messages by their IDs.
/// Possible errors
/// Code Type Description
/// 406 ALLOW_PAYMENT_REQUIRED This peer only accepts <a href="https://corefork.telegram.org/api/paid-messages">paid messages »</a>: this error is only emitted for older layers without paid messages support, so the client must be updated in order to use paid messages.  .
/// 403 ALLOW_PAYMENT_REQUIRED_%d This peer charges %d <a href="https://corefork.telegram.org/api/stars">Telegram Stars</a> per message, but the <code>allow_paid_stars</code> was not set or its value is smaller than %d.
/// 400 BROADCAST_PUBLIC_VOTERS_FORBIDDEN You can't forward polls with public voters.
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 403 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 406 CHAT_FORWARDS_RESTRICTED You can't forward messages from a protected chat.
/// 403 CHAT_GUEST_SEND_FORBIDDEN You join the discussion group before commenting, see <a href="https://corefork.telegram.org/api/discussion#requiring-users-to-join-the-group">here »</a> for more info.
/// 400 CHAT_ID_INVALID The provided chat id is invalid.
/// 400 CHAT_RESTRICTED You can't send messages in this chat, you were restricted.
/// 403 CHAT_SEND_AUDIOS_FORBIDDEN You can't send audio messages in this chat.
/// 403 CHAT_SEND_DOCS_FORBIDDEN You can't send documents in this chat.
/// 403 CHAT_SEND_GAME_FORBIDDEN You can't send a game to this chat.
/// 403 CHAT_SEND_GIFS_FORBIDDEN You can't send gifs in this chat.
/// 403 CHAT_SEND_INLINE_FORBIDDEN You can't send inline messages in this group.
/// 403 CHAT_SEND_MEDIA_FORBIDDEN You can't send media in this chat.
/// 403 CHAT_SEND_PHOTOS_FORBIDDEN You can't send photos in this chat.
/// 403 CHAT_SEND_PLAIN_FORBIDDEN You can't send non-media (text) messages in this chat.
/// 403 CHAT_SEND_POLL_FORBIDDEN You can't send polls in this chat.
/// 403 CHAT_SEND_STICKERS_FORBIDDEN You can't send stickers in this chat.
/// 403 CHAT_SEND_VIDEOS_FORBIDDEN You can't send videos in this chat.
/// 403 CHAT_SEND_VOICES_FORBIDDEN You can't send voice recordings in this chat.
/// 403 CHAT_SEND_WEBPAGE_FORBIDDEN You can't send webpage previews to this chat.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// 400 GROUPED_MEDIA_INVALID Invalid grouped media.
/// 400 INPUT_USER_DEACTIVATED The specified user was deleted.
/// 400 MEDIA_EMPTY The provided media object is invalid.
/// 400 MESSAGE_IDS_EMPTY No message ids were provided.
/// 400 MESSAGE_ID_INVALID The provided message id is invalid.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 500 NEED_DOC_INVALID  
/// 406 PAYMENT_UNSUPPORTED A detailed description of the error will be received separately as described <a href="https://corefork.telegram.org/api/errors#406-not-acceptable">here »</a>.
/// 406 PEER_ID_INVALID The provided peer id is invalid.
/// 403 PREMIUM_ACCOUNT_REQUIRED A premium account is required to execute this action.
/// 406 PRIVACY_PREMIUM_REQUIRED You need a <a href="https://corefork.telegram.org/api/premium">Telegram Premium subscription</a> to send a message to this user.
/// 400 QUICK_REPLIES_BOT_NOT_ALLOWED <a href="https://corefork.telegram.org/api/business#quick-reply-shortcuts">Quick replies</a> cannot be used by bots.
/// 400 QUICK_REPLIES_TOO_MUCH A maximum of <a href="https://corefork.telegram.org/api/config#quick-replies-limit">appConfig.<code>quick_replies_limit</code></a> shortcuts may be created, the limit was reached.
/// 400 QUIZ_ANSWER_MISSING You can forward a quiz while hiding the original author only after choosing an option in the quiz.
/// 500 RANDOM_ID_DUPLICATE You provided a random ID that was already used.
/// 400 RANDOM_ID_INVALID A provided random ID is invalid.
/// 400 REPLY_MESSAGES_TOO_MUCH Each shortcut can contain a maximum of <a href="https://corefork.telegram.org/api/config#quick-reply-messages-limit">appConfig.<code>quick_reply_messages_limit</code></a> messages, the limit was reached.
/// 400 REPLY_TO_MONOFORUM_PEER_INVALID The specified inputReplyToMonoForum.monoforum_peer_id is invalid.
/// 400 SCHEDULE_BOT_NOT_ALLOWED Bots cannot schedule messages.
/// 400 SCHEDULE_DATE_TOO_LATE You can't schedule a message this far in the future.
/// 400 SCHEDULE_TOO_MUCH There are too many scheduled messages.
/// 400 SEND_AS_PEER_INVALID You can't send messages as the specified peer.
/// 400 SLOWMODE_MULTI_MSGS_DISABLED Slowmode is enabled, you cannot forward multiple messages to this group.
/// 420 SLOWMODE_WAIT_%d Slowmode is enabled in this chat: wait %d seconds before sending another message to this chat.
/// 400 SUGGESTED_POST_PEER_INVALID You cannot send suggested posts to non-<a href="https://corefork.telegram.org/api/monoforum">monoforum</a> peers.
/// 406 TOPIC_CLOSED This topic was closed, you can't send messages to it anymore.
/// 406 TOPIC_DELETED The specified topic was deleted.
/// 400 USER_BANNED_IN_CHANNEL You're banned from sending messages in supergroups/channels.
/// 403 USER_IS_BLOCKED You were blocked by this user.
/// 400 USER_IS_BOT Bots can't send messages to other bots.
/// 403 VOICE_MESSAGES_FORBIDDEN This user's privacy settings forbid you from sending voice messages.
/// 400 YOU_BLOCKED_USER You blocked this user.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.forwardMessages"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class ForwardMessagesHandler(ICommandBus commandBus, IPeerHelper peerHelper,
    IChannelAppService channelAppService, IMessageAppService messageAppService, IUserAppService userAppService, IQueryProcessor queryProcessor, ISlowModeAppService slowModeAppService,
    ISentRandomIdAppService sentRandomIdAppService) : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestForwardMessages, MyTelegram.Schema.IUpdates>
{
    protected override async Task<IUpdates> HandleCoreAsync(IRequestInput input, RequestForwardMessages obj)
    {
        if (obj.Id.Count == 0)
        {
            RpcErrors.RpcErrors400.MessageIdsEmpty.ThrowRpcError();
        }

        // Every message needs its own random_id, it maps the new message to the message the client is sending
        if (obj.RandomId.Count != obj.Id.Count || obj.RandomId.Distinct().Count() != obj.RandomId.Count)
        {
            RpcErrors.RpcErrors400.RandomIdInvalid.ThrowRpcError();
        }

        var fromPeer = peerHelper.GetPeer(obj.FromPeer, input.UserId);
        var toPeer = peerHelper.GetPeer(obj.ToPeer, input.UserId);
        var sendAs = peerHelper.GetPeer(obj.SendAs);
        var post = false;
        string? postAuthor = null;
        var fromNames = new Dictionary<long, string>();

        if (fromPeer.PeerType == PeerType.Channel)
        {
            await channelAppService.CheckPrivateChannelAccessAsync(input.UserId, fromPeer.PeerId);
        }

        List<MessageItem>? ephemeralSourceItems = null;
        var sourceMessages = await GetSourceMessagesAsync(input.UserId, fromPeer, obj.Id);
        var sourceContents = sourceMessages
            .Select(p => ToForwardedContent(!string.IsNullOrEmpty(p.Message) || p.EncryptedData is { Length: > 0 },
                p.Media2, obj.DropMediaCaptions))
            .ToList();

        switch (fromPeer.PeerType)
        {
            case PeerType.User:

                break;
            case PeerType.Channel:
                var fromChannelReadModel = await channelAppService.GetAsync(fromPeer.PeerId);
                if (fromChannelReadModel.NoForwards)
                {
                    RpcErrors.RpcErrors406.ChatForwardsRestricted.ThrowRpcError();
                }

                // Ephemeral messages were checked against their receiver above, they are sent by bots
                if (obj.FromEphemeral)
                {
                    break;
                }

                if (!fromChannelReadModel!.Broadcast)
                {
                    var userIds = await queryProcessor.ProcessAsync(new GetMessageSenderUserIdListQuery(fromChannelReadModel.ChannelId, obj.Id.ToList()));

                    if (userIds.Count > 0)
                    {
                        var userReadModels = await userAppService.GetListAsync(userIds);
                        foreach (var user in userReadModels)
                        {
                            fromNames.TryAdd(user.UserId, $"{user.FirstName} {user.LastName}");
                        }
                    }
                }

                break;
        }

        ForwardTarget? forwardTarget = null;
        if (toPeer.PeerType == PeerType.Channel)
        {
            await messageAppService.CheckSendAsAsync(input.UserId, toPeer, sendAs);
            var channelReadModel = await channelAppService.GetAsync(toPeer.PeerId);

            post = channelReadModel!.Broadcast;
            // A send_as passed by the client was validated above and is not replaced by the default one
            if ((channelReadModel.Broadcast || channelReadModel.LinkedChatId != null) && sendAs == null)
            {
                if (await messageAppService.CanSendAsPeerAsync(channelReadModel.ChannelId, input.UserId))
                {
                    var defaultSendAs = await queryProcessor.ProcessAsync(new GetUserConfigByKeyQuery(input.UserId, $"{input.UserId}_{toPeer.PeerId}_{UserConfigType.SendAsPeer}"));
                    if (defaultSendAs != null)
                    {
                        if (long.TryParse(defaultSendAs.Value, out var sendAsPeerId))
                        {
                            var tempSendAs = peerHelper.GetPeer(sendAsPeerId);
                            if (await messageAppService.IsValidSendAsPeerAsync(input.UserId, toPeer, tempSendAs))
                            {
                                sendAs = tempSendAs;
                            }
                        }
                    }

                    sendAs ??= toPeer;
                }
            }

            // Forwarded posts are signed by the rules of the target channel, like sent posts
            if (channelReadModel.Broadcast)
            {
                (postAuthor, sendAs) = await messageAppService.GetChannelPostAuthorAsync(channelReadModel, input.UserId, sendAs);
            }
        }

        // The same rules as sending the messages directly: blocked users, privacy, banned rights of the chat and the member
        await messageAppService.CheckForwardMessagesCanBeSentAsync(input.ToRequestInfo(), toPeer, sourceContents);

        // A resent request must not forward (and charge) the messages again
        var randomIdList = obj.RandomId.ToList();
        await sentRandomIdAppService.CheckRandomIdsAsync(input.UserId, randomIdList);

        var isSlowModeSendDateReserved = false;
        try
        {
            // Check and reserve slow mode before charging paid messages so concurrent forwards cannot bypass it
            if (toPeer.PeerType == PeerType.Channel &&
                await slowModeAppService.CheckSlowModeAsync(toPeer.PeerId, input.UserId, obj.Id.Count, false))
            {
                await slowModeAppService.SaveLastSendDateAsync(toPeer.PeerId, input.UserId, CurrentDate);
                isSlowModeSendDateReserved = true;
            }

            // Only bots can protect the forwarded messages
            var noForwards = obj.Noforwards;
            var command = new StartForwardMessagesCommand(TempId.New, input.ToRequestInfo(), obj.Silent, obj.Background, obj.WithMyScore, obj.DropAuthor, obj.DropMediaCaptions, noForwards, fromPeer, toPeer, obj.Id.ToList(), randomIdList, sendAs, false, post, fromNames, obj.ReplyTo, forwardTarget: forwardTarget, videoTimestamp: obj.VideoTimestamp, sourceMessageItems: ephemeralSourceItems, postAuthor: postAuthor);
            await commandBus.PublishAsync(command);
        }
        catch
        {
            if (isSlowModeSendDateReserved)
            {
                await slowModeAppService.RemoveLastSendDateAsync(toPeer.PeerId, input.UserId);
            }

            await sentRandomIdAppService.ReleaseRandomIdsAsync(input.UserId, randomIdList);
            throw;
        }

        await sentRandomIdAppService.SaveRandomIdsAsync(input.UserId, randomIdList);
        return null!;
    }

    /// <summary>
    /// Gets the source messages, throws MESSAGE_ID_INVALID if one of them does not exist.
    /// </summary>
    private async Task<IReadOnlyCollection<IMessageReadModel>> GetSourceMessagesAsync(long selfUserId, Peer fromPeer,
        IList<int> messageIds)
    {
        var ownerPeerId = fromPeer.PeerType == PeerType.Channel ? fromPeer.PeerId : selfUserId;
        var distinctMessageIds = messageIds.Distinct().ToList();
        var messages = await queryProcessor.ProcessAsync(new GetMessagesByIdListQuery(
            distinctMessageIds.Select(p => MessageId.Create(ownerPeerId, p).Value).ToList()));
        if (messages.Count != distinctMessageIds.Count)
        {
            RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
        }

        return messages;
    }

    private static ForwardedMessageContent ToForwardedContent(bool hasText, IMessageMedia? media,
        bool dropMediaCaptions)
    {
        // The caption of a media message is not sent when captions are dropped
        if (dropMediaCaptions && media != null && media is not TMessageMediaWebPage)
        {
            hasText = false;
        }

        return new ForwardedMessageContent(hasText, media);
    }
}