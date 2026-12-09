namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Creates a new chat.
/// Possible errors
/// Code Type Description
/// 500 CHAT_ID_GENERATE_FAILED Failure while generating the chat ID.
/// 400 CHAT_INVALID Invalid chat.
/// 400 CHAT_MEMBER_ADD_FAILED Could not add participants.
/// 400 CHAT_TITLE_EMPTY No chat title provided.
/// 400 INPUT_USER_DEACTIVATED The specified user was deleted.
/// 400 TTL_PERIOD_INVALID The specified TTL period is invalid.
/// 400 USERS_TOO_FEW Not enough users (to create a chat, for example).
/// 406 USER_RESTRICTED You're spamreported, you can't create channels or chats.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.createChat"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class CreateChatHandler(ICommandBus commandBus, IIdGenerator idGenerator,
    IRandomHelper randomHelper, IQueryProcessor queryProcessor, IPeerHelper peerHelper,
    IOptionsMonitor<MyTelegramMessengerServerOptions> optionsMonitor) : RpcResultObjectHandler<RequestCreateChat, IObject>
{
    protected override async Task<IObject> HandleCoreAsync(IRequestInput input, RequestCreateChat obj)
    {
        if (obj.Users.Count > 20)
        {
            return RpcErrors.RpcErrors400.UsersTooMuch.ToRpcError();
        }
        var createdChannelCount = await queryProcessor.ProcessAsync(new GetChannelCountByUserIdQuery(input.UserId));
        if (createdChannelCount >= optionsMonitor.CurrentValue.MaxChannelCount)
        {
            RpcErrors.RpcErrors400.ChannelsTooMuch.ThrowRpcError();
        }

        var memberUserIds = new List<long>();
        foreach (var inputUser in obj.Users)
        {
            if (inputUser is TInputUser u)
            {
                memberUserIds.Add(u.UserId);
            }
        }

        memberUserIds = memberUserIds.Distinct().ToList();
        var channelId = await idGenerator.NextLongIdAsync(IdType.ChannelId);

        var accessHash = randomHelper.NextInt64();
        var date = DateTime.UtcNow.ToTimestamp();

        var createChannelCommand = new CreateChannelCommand(ChannelId.Create(channelId), input.ToRequestInfo(), channelId, input.UserId, false, true, obj.Title, string.Empty, accessHash, date, randomHelper.NextInt64(), new TMessageActionChannelCreate { Title = obj.Title }, null, true, memberUserIds);
        await commandBus.PublishAsync(createChannelCommand);
        return null!;
    }
}