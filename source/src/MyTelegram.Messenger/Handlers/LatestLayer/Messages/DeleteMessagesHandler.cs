namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Deletes messages by their identifiers.
/// Possible errors
/// Code Type Description
/// 403 BOT_ACCESS_FORBIDDEN The specified method <em>can</em> be used over a <a href="https://corefork.telegram.org/api/bots/connected-business-bots">business connection</a> for some operations, but the specified query attempted an operation that is not allowed over a business connection.
/// 400 BUSINESS_CONNECTION_INVALID The <code>connection_id</code> passed to the wrapping <a href="https://corefork.telegram.org/api/business">invokeWithBusinessConnection</a> call is invalid.
/// 403 MESSAGE_DELETE_FORBIDDEN You can't delete one of the messages you tried to delete, most likely because it is a service message.
/// 400 MESSAGE_ID_INVALID The provided message id is invalid.
/// 400 SELF_DELETE_RESTRICTED Business bots can't delete messages just for the user, <code>revoke</code> <strong>must</strong> be set.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.deleteMessages"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class DeleteMessagesHandler(
    ICommandBus commandBus,
    IPtsHelper ptsHelper,
    IQueryProcessor queryProcessor,
    IPeerHelper peerHelper) : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestDeleteMessages, MyTelegram.Schema.Messages.IAffectedMessages>
{
    // Bots can't delete messages older than 2 days
    private const int BotDeleteTimeLimitSeconds = 2 * 86400;

    // A dice can't be deleted for everyone within a day, the sender could send it again until the outcome suits
    private const int DiceRevokeTimeLimitSeconds = 86400;

    protected override async Task<IAffectedMessages> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestDeleteMessages obj)
    {
        var userId = input.ConnectedBotData?.UserId ?? input.UserId;
        if (input.ConnectedBotData != null && !obj.Revoke)
        {
            RpcErrors.RpcErrors400.SelfDeleteRestricted.ThrowRpcError();
        }

        if (obj.Id.Count > 0)
        {
            var messageIds = obj.Id.Distinct().ToList();
            IReadOnlyCollection<IMessageReadModel>? targetMessages = null;
            if (input.ConnectedBotData != null || obj.Revoke)
            {
                var idStrings = messageIds.Select(id => MessageId.Create(userId, id).Value).ToList();
                targetMessages = await queryProcessor.ProcessAsync(new GetMessagesByIdListQuery(idStrings));
            }

            if (targetMessages != null)
            {
                EnsureMessagesCanBeDeleted(targetMessages, obj.Revoke);
            }

            var messageItemsToBeDeletedList = await queryProcessor.ProcessAsync(new GetMessageItemListToBeDeletedQuery(userId, messageIds, obj.Revoke));
            if (messageItemsToBeDeletedList.Count == 0)
            {
                return new TAffectedMessages
                {
                    Pts = ptsHelper.GetCachedPts(userId),
                    PtsCount = 0
                };
            }

            // The messages may belong to several dialogs (and to the other participants when revoked)
            var dialogTopMessageItems = await messageItemsToBeDeletedList.GetDialogTopMessageItemsAsync(queryProcessor);
            var command = new StartDeleteMessagesCommand(TempId.New, input.ToRequestInfo(), messageItemsToBeDeletedList,
                obj.Revoke, obj.Revoke, null, null, userId, dialogTopMessageItems);
            await commandBus.PublishAsync(command);
            return null!;
        }

        var pts = ptsHelper.GetCachedPts(userId);
        return new TAffectedMessages
        {
            Pts = pts,
            PtsCount = 0
        };
    }

    private static void EnsureMessagesCanBeDeleted(IReadOnlyCollection<IMessageReadModel> messages, bool revoke)
    {
        var now = DateTime.UtcNow.ToTimestamp();
        foreach (var message in messages)
        {
            if (now - message.Date > BotDeleteTimeLimitSeconds)
            {
                RpcErrors.RpcErrors403.MessageDeleteForbidden.ThrowRpcError();
            }

            // The rules below are about deleting the copy of the other participant of a private chat
            if (!revoke || message.ToPeerType != PeerType.User || message.ToPeerId == message.OwnerPeerId)
            {
                continue;
            }

            // The screenshot notification of the other participant can't be removed from their chat
            if (!message.Out && message.MessageActionType == MessageActionType.ScreenShotTaken)
            {
                RpcErrors.RpcErrors403.MessageDeleteForbidden.ThrowRpcError();
            }

            // Dice messages have the message type Game
            if (now - message.Date < DiceRevokeTimeLimitSeconds && message.MessageType == MessageType.Game &&
                (message.Media2 ?? message.Media.ToTObject<IMessageMedia>()) is TMessageMediaDice)
            {
                RpcErrors.RpcErrors403.MessageDeleteForbidden.ThrowRpcError();
            }
        }
    }
}
