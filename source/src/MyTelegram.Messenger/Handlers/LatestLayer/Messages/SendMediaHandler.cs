namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Send a media
/// Possible errors
/// Code Type Description
/// 406 ALLOW_PAYMENT_REQUIRED This peer only accepts <a href="https://corefork.telegram.org/api/paid-messages">paid messages »</a>: this error is only emitted for older layers without paid messages support, so the client must be updated in order to use paid messages.  .
/// 403 ALLOW_PAYMENT_REQUIRED_%d This peer charges %d <a href="https://corefork.telegram.org/api/stars">Telegram Stars</a> per message, but the <code>allow_paid_stars</code> was not set or its value is smaller than %d.
/// 400 BOT_GAMES_DISABLED Games can't be sent to channels.
/// 400 BOT_PAYMENTS_DISABLED Please enable bot payments in botfather before calling this method.
/// 400 BROADCAST_PUBLIC_VOTERS_FORBIDDEN You can't forward polls with public voters.
/// 400 BUSINESS_CONNECTION_INVALID The <code>connection_id</code> passed to the wrapping <a href="https://corefork.telegram.org/api/business">invokeWithBusinessConnection</a> call is invalid.
/// 400 BUSINESS_PEER_INVALID Messages can't be set to the specified peer through the current <a href="https://corefork.telegram.org/api/business#connected-bots">business connection</a>.
/// 400 BUSINESS_PEER_USAGE_MISSING You cannot send a message to a user through a <a href="https://corefork.telegram.org/api/business#connected-bots">business connection</a> if the user hasn't recently contacted us.
/// 400 BUTTON_COPY_TEXT_INVALID The specified <a href="https://corefork.telegram.org/constructor/keyboardButtonCopy">keyboardButtonCopy</a>.<code>copy_text</code> is invalid.
/// 400 BUTTON_DATA_INVALID The data of one or more of the buttons you provided is invalid.
/// 400 BUTTON_POS_INVALID The position of one of the keyboard buttons is invalid (i.e. a Game or Pay button not in the first position, and so on...).
/// 400 BUTTON_TYPE_INVALID The type of one or more of the buttons you provided is invalid.
/// 400 BUTTON_URL_INVALID Button URL invalid.
/// 400 BUTTON_USER_PRIVACY_RESTRICTED The privacy setting of the user specified in a <a href="https://corefork.telegram.org/constructor/inputKeyboardButtonUserProfile">inputKeyboardButtonUserProfile</a> button do not allow creating such a button.
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 403 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 400 CHAT_FORWARDS_RESTRICTED You can't forward messages from a protected chat.
/// 403 CHAT_GUEST_SEND_FORBIDDEN You join the discussion group before commenting, see <a href="https://corefork.telegram.org/api/discussion#requiring-users-to-join-the-group">here »</a> for more info.
/// 400 CHAT_RESTRICTED You can't send messages in this chat, you were restricted.
/// 403 CHAT_SEND_AUDIOS_FORBIDDEN You can't send audio messages in this chat.
/// 403 CHAT_SEND_DOCS_FORBIDDEN You can't send documents in this chat.
/// 403 CHAT_SEND_GIFS_FORBIDDEN You can't send gifs in this chat.
/// 403 CHAT_SEND_MEDIA_FORBIDDEN You can't send media in this chat.
/// 403 CHAT_SEND_PHOTOS_FORBIDDEN You can't send photos in this chat.
/// 403 CHAT_SEND_PLAIN_FORBIDDEN You can't send non-media (text) messages in this chat.
/// 403 CHAT_SEND_POLL_FORBIDDEN You can't send polls in this chat.
/// 403 CHAT_SEND_ROUNDVIDEOS_FORBIDDEN You can't send round videos to this chat.
/// 403 CHAT_SEND_STICKERS_FORBIDDEN You can't send stickers in this chat.
/// 403 CHAT_SEND_VIDEOS_FORBIDDEN You can't send videos in this chat.
/// 403 CHAT_SEND_VOICES_FORBIDDEN You can't send voice recordings in this chat.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// 400 CURRENCY_TOTAL_AMOUNT_INVALID The total amount of all prices is invalid.
/// 400 DOCUMENT_INVALID The specified document is invalid.
/// 400 EFFECT_CHAT_INVALID  
/// 400 EFFECT_ID_INVALID The specified effect ID is invalid.
/// 400 EMOTICON_INVALID The specified emoji is invalid.
/// 400 ENTITY_BOUNDS_INVALID A specified <a href="https://corefork.telegram.org/api/entities#entity-length">entity offset or length</a> is invalid, see <a href="https://corefork.telegram.org/api/entities#entity-length">here »</a> for info on how to properly compute the entity offset/length.
/// 400 EXTENDED_MEDIA_AMOUNT_INVALID The specified <code>stars_amount</code> of the passed <a href="https://corefork.telegram.org/constructor/inputMediaPaidMedia">inputMediaPaidMedia</a> is invalid.
/// 400 EXTENDED_MEDIA_EMPTY  
/// 400 EXTENDED_MEDIA_INVALID The specified paid media is invalid.
/// 400 EXTERNAL_URL_INVALID External URL invalid.
/// 400 FILE_PARTS_INVALID The number of file parts is invalid.
/// 400 FILE_PART_LENGTH_INVALID The length of a file part is invalid.
/// 400 FILE_REFERENCE_EMPTY An empty <a href="https://corefork.telegram.org/api/file-references">file reference</a> was specified.
/// 400 FILE_REFERENCE_EXPIRED File reference expired, it must be refetched as described in <a href="https://corefork.telegram.org/api/file-references">the documentation</a>.
/// 400 GAME_BOT_INVALID Bots can't send another bot's game.
/// 400 IMAGE_PROCESS_FAILED Failure while processing image.
/// 400 INPUT_FILE_INVALID The specified <a href="https://corefork.telegram.org/type/InputFile">InputFile</a> is invalid.
/// 400 INPUT_USER_DEACTIVATED The specified user was deleted.
/// 400 INVOICE_PAYLOAD_INVALID The specified invoice payload is invalid.
/// 400 MD5_CHECKSUM_INVALID The MD5 checksums do not match.
/// 400 MEDIA_CAPTION_TOO_LONG The caption is too long.
/// 400 MEDIA_EMPTY The provided media object is invalid.
/// 400 MEDIA_INVALID Media invalid.
/// 400 MESSAGE_EMPTY The provided message is empty.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PAYMENT_PROVIDER_INVALID The specified payment provider is invalid.
/// 406 PEER_ID_INVALID The provided peer id is invalid.
/// 400 PHOTO_EXT_INVALID The extension of the photo is invalid.
/// 400 PHOTO_INVALID_DIMENSIONS The photo dimensions are invalid.
/// 400 PHOTO_SAVE_FILE_INVALID Internal issues, try again later.
/// 400 POLL_ANSWERS_INVALID Invalid poll answers were provided.
/// 400 POLL_ANSWER_INVALID One of the poll answers is not acceptable.
/// 400 POLL_OPTION_DUPLICATE Duplicate poll options provided.
/// 400 POLL_OPTION_INVALID Invalid poll option provided.
/// 400 POLL_QUESTION_INVALID One of the poll questions is not acceptable.
/// 403 PREMIUM_ACCOUNT_REQUIRED A premium account is required to execute this action.
/// 403 PRIVACY_PREMIUM_REQUIRED You need a <a href="https://corefork.telegram.org/api/premium">Telegram Premium subscription</a> to send a message to this user.
/// 400 QUICK_REPLIES_BOT_NOT_ALLOWED <a href="https://corefork.telegram.org/api/business#quick-reply-shortcuts">Quick replies</a> cannot be used by bots.
/// 400 QUICK_REPLIES_TOO_MUCH A maximum of <a href="https://corefork.telegram.org/api/config#quick-replies-limit">appConfig.<code>quick_replies_limit</code></a> shortcuts may be created, the limit was reached.
/// 400 QUIZ_CORRECT_ANSWERS_EMPTY No correct quiz answer was specified.
/// 400 QUIZ_CORRECT_ANSWERS_TOO_MUCH You specified too many correct answers in a quiz, quizzes can only have one right answer!
/// 400 QUIZ_CORRECT_ANSWER_INVALID An invalid value was provided to the correct_answers field.
/// 400 QUIZ_MULTIPLE_INVALID Quizzes can't have the multiple_choice flag set!
/// 500 RANDOM_ID_DUPLICATE You provided a random ID that was already used.
/// 400 REPLY_MARKUP_BUY_EMPTY Reply markup for buy button empty.
/// 400 REPLY_MARKUP_GAME_EMPTY A game message is being edited, but the newly provided keyboard doesn't have a keyboardButtonGame button.
/// 400 REPLY_MARKUP_INVALID The provided reply markup is invalid.
/// 400 REPLY_MARKUP_TOO_LONG The specified reply_markup is too long.
/// 400 REPLY_MESSAGES_TOO_MUCH Each shortcut can contain a maximum of <a href="https://corefork.telegram.org/api/config#quick-reply-messages-limit">appConfig.<code>quick_reply_messages_limit</code></a> messages, the limit was reached.
/// 400 REPLY_MESSAGE_ID_INVALID The specified reply-to message ID is invalid.
/// 400 REPLY_TO_MONOFORUM_PEER_INVALID The specified inputReplyToMonoForum.monoforum_peer_id is invalid.
/// 400 SCHEDULE_BOT_NOT_ALLOWED Bots cannot schedule messages.
/// 400 SCHEDULE_DATE_TOO_LATE You can't schedule a message this far in the future.
/// 400 SCHEDULE_TOO_MUCH There are too many scheduled messages.
/// 400 SEND_AS_PEER_INVALID You can't send messages as the specified peer.
/// 420 SLOWMODE_WAIT_%d Slowmode is enabled in this chat: wait %d seconds before sending another message to this chat.
/// 400 STARS_INVOICE_INVALID The specified Telegram Star invoice is invalid.
/// 400 STORY_ID_INVALID The specified story ID is invalid.
/// 400 SUBSCRIPTION_EXPORT_MISSING You cannot send a <a href="https://corefork.telegram.org/api/subscriptions#bot-subscriptions">bot subscription invoice</a> directly, you may only create invoice links using <a href="https://corefork.telegram.org/method/payments.exportInvoice">payments.exportInvoice</a>.
/// 400 SUGGESTED_POST_PEER_INVALID You cannot send suggested posts to non-<a href="https://corefork.telegram.org/api/monoforum">monoforum</a> peers.
/// 400 TERMS_URL_INVALID The specified <a href="https://corefork.telegram.org/constructor/invoice">invoice</a>.<code>terms_url</code> is invalid.
/// 400 TODO_ITEMS_EMPTY A checklist was specified, but no <a href="https://corefork.telegram.org/api/todo">checklist items</a> were passed.
/// 400 TODO_ITEM_DUPLICATE Duplicate <a href="https://corefork.telegram.org/api/todo">checklist items</a> detected.
/// 406 TOPIC_CLOSED This topic was closed, you can't send messages to it anymore.
/// 406 TOPIC_DELETED The specified topic was deleted.
/// 400 TTL_MEDIA_INVALID Invalid media Time To Live was provided.
/// 400 USER_BANNED_IN_CHANNEL You're banned from sending messages in supergroups/channels.
/// 403 USER_IS_BLOCKED You were blocked by this user.
/// 400 USER_IS_BOT Bots can't send messages to other bots.
/// 400 VIDEO_CONTENT_TYPE_INVALID The video's content type is invalid.
/// 400 VOICE_MESSAGES_FORBIDDEN This user's privacy settings forbid you from sending voice messages.
/// 400 WEBDOCUMENT_MIME_INVALID Invalid webdocument mime type provided.
/// 400 WEBPAGE_CURL_FAILED Failure while fetching the webpage with cURL.
/// 400 WEBPAGE_MEDIA_EMPTY Webpage media empty.
/// 400 WEBPAGE_NOT_FOUND A preview for the specified webpage <code>url</code> could not be generated.
/// 400 WEBPAGE_URL_INVALID The specified webpage <code>url</code> is invalid.
/// 400 YOU_BLOCKED_USER You blocked this user.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.sendMedia"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class SendMediaHandler(IMediaHelper mediaHelper,
    IMessageAppService messageAppService,
    IChannelAppService channelAppService,
    IPeerHelper peerHelper, IRandomHelper randomHelper, ICommandBus commandBus,
    IUserAppService userAppService) : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestSendMedia, MyTelegram.Schema.IUpdates>
{
    protected override async Task<IUpdates> HandleCoreAsync(IRequestInput input, RequestSendMedia obj)
    {
        var senderUserId = input.ConnectedBotData?.UserId ?? input.UserId;
        var toPeer = peerHelper.GetPeer(obj.Peer, senderUserId);
        if (input.ConnectedBotData == null && obj.QuickReplyShortcut != null &&
            toPeer.PeerType != PeerType.Self && (toPeer.PeerType != PeerType.User || toPeer.PeerId != senderUserId))
        {
            RpcErrors.RpcErrors400.PeerIdInvalid.ThrowRpcError();
        }
        if (!string.IsNullOrEmpty(obj.Message) || obj.Entities?.Count > 0)
        {
            MessageContentValidator.ValidateCaption(obj.Message, obj.Entities);
        }

        long? pollId = null;
        CreatePollCommand2? createPollCommand = null;
        if (obj.Media is TInputMediaPoll inputMediaPoll)
        {
            pollId = randomHelper.NextInt64();
            inputMediaPoll.Poll.Id = pollId.Value;
            createPollCommand = await CreatePollCommandAsync(input, senderUserId, toPeer, inputMediaPoll);
        }

        var media = await mediaHelper.SaveMediaAsync(input, obj.Media);
        int? replyToMsgId = null;
        int? topMsgId = null;
        if (obj.ReplyTo is TInputReplyToMessage replyToMessage)
        {
            replyToMsgId = replyToMessage.ReplyToMsgId;
            topMsgId = replyToMessage.TopMsgId;
        }

        var sendMessageInput = new SendMessageInput(input.ToRequestInfo(), senderUserId, peerHelper.GetPeer(obj.Peer, senderUserId), obj.Message, obj.RandomId, ClearDraft: obj.ClearDraft, Entities: obj.Entities, Media: media, InputMedia: obj.Media, //replyToMsgId: replyToMsgId,
 InputReplyTo: obj.ReplyTo, SendMessageType: SendMessageType.Media, MessageType: mediaHelper.GeMessageType(media), PollId: pollId, TopMsgId: topMsgId, SendAs: peerHelper.GetPeer(obj.SendAs, senderUserId), ReplyMarkup: obj.ReplyMarkup, Silent: obj.Silent, InvertMedia: obj.InvertMedia, NoForwards: obj.Noforwards);
        // The poll is created only if the message passed all checks
        await messageAppService.SendMessageAsync([sendMessageInput],
            createPollCommand == null ? null : () => commandBus.PublishAsync(createPollCommand));
   

        return null!;
    }

    private async Task<CreatePollCommand2> CreatePollCommandAsync(IRequestInput input, long creatorUserId, Peer toPeer, TInputMediaPoll inputMediaPoll)
    {
        var poll = inputMediaPoll.Poll;
        var solutionEntities = inputMediaPoll.SolutionEntities;
        if (solutionEntities == null && !string.IsNullOrEmpty(inputMediaPoll.Solution))
        {
            solutionEntities = [];
        }

        TVector<IPollAnswer> answers = [];
        var index = 0;
        foreach (var pollAnswer in inputMediaPoll.Poll.Answers)
        {
            switch (pollAnswer)
            {
                case TInputPollAnswer inputPollAnswer:
                    answers.Add(new TPollAnswer
                    {
                        Text = inputPollAnswer.Text,
                        Option = $"{index}",
                        Media = await mediaHelper.SaveMediaAsync(input, inputPollAnswer.Media)
                    });
                    break;
                case TPollAnswer pollAnswer1:
                    pollAnswer1.Option = $"{index}";
                    answers.Add(pollAnswer1);
                    break;
            }

            index++;
        }

        inputMediaPoll.Poll.Answers = answers;
        // close_period is kept so the clients can show the countdown, close_date is the actual close time
        if (inputMediaPoll.Poll.ClosePeriod > 0)
        {
            inputMediaPoll.Poll.CloseDate = CurrentDate + inputMediaPoll.Poll.ClosePeriod.Value;
        }
        else
        {
            inputMediaPoll.Poll.ClosePeriod = null;
        }

        var tPoll = inputMediaPoll.Poll is TPoll p ? p : null;
        var openAnswers = tPoll?.OpenAnswers ?? false;
        if (toPeer.PeerType == PeerType.Channel)
        {
            var channelReadModel = await channelAppService.GetAsync(toPeer.PeerId);
            if (channelReadModel.Broadcast)
            {
                openAnswers = false;
            }
        }

        var attachedMedia = await mediaHelper.SaveMediaAsync(input, inputMediaPoll.AttachedMedia);
        var solutionMedia = await mediaHelper.SaveMediaAsync(input, inputMediaPoll.SolutionMedia);
        var command = new CreatePollCommand2(PollId.Create(poll.Id),
            toPeer,
            poll.Id,
            poll.MultipleChoice,
            poll.Quiz,
            inputMediaPoll.Poll.PublicVoters,
            poll.Question.Text,
            [],
            inputMediaPoll.CorrectAnswers?.Select(p => p.ToString()).ToList(),
            inputMediaPoll.Solution,
            solutionEntities, poll.Question.Entities,
            creatorUserId,
            inputMediaPoll.Poll.CloseDate,
            inputMediaPoll.Poll.ClosePeriod,
            openAnswers,
            tPoll?.RevotingDisabled ?? false,
            tPoll?.ShuffleAnswers ?? false,
            tPoll?.HideResultsUntilClose ?? false,
            attachedMedia,
            solutionMedia,
            answers.ToList(),
            tPoll?.SubscribersOnly ?? false,
            tPoll?.CountriesIso2?.ToList()
            );

        return command;
    }
}