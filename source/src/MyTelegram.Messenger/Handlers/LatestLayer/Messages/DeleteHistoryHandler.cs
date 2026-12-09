namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Deletes communication history.
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 400 CHAT_ID_INVALID The provided chat id is invalid.
/// 400 CHAT_REVOKE_DATE_UNSUPPORTED <code>min_date</code> and <code>max_date</code> are not available for using with non-user peers.
/// 400 MAX_DATE_INVALID The specified maximum date is invalid.
/// 400 MESSAGE_ID_INVALID The provided message id is invalid.
/// 400 MIN_DATE_INVALID The specified minimum date is invalid.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PEER_ID_INVALID The provided peer id is invalid.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.deleteHistory"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class DeleteHistoryHandler(ICommandBus commandBus, //IRandomHelper randomHelper,
 IPeerHelper peerHelper, IQueryProcessor queryProcessor, IPtsHelper ptsHelper) : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestDeleteHistory, MyTelegram.Schema.Messages.IAffectedHistory>
{
    protected override async Task<IAffectedHistory> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestDeleteHistory obj)
    {
        var peer = peerHelper.GetPeer(obj.Peer, input.UserId);
        var hasDateRange = obj.MinDate > 0 || obj.MaxDate > 0;
        var isPrivatePeer = peer.PeerType is PeerType.User or PeerType.Self;
        if (!isPrivatePeer)
        {
            if (hasDateRange)
            {
                RpcErrors.RpcErrors400.ChatRevokeDateUnsupported.ThrowRpcError();
            }

            // The history of channels is deleted with channels.deleteHistory
            if (peer.PeerType != PeerType.Chat)
            {
                RpcErrors.RpcErrors400.PeerIdInvalid.ThrowRpcError();
            }
        }

        var pageSize = MyTelegramConsts.ClearHistoryDefaultPageSize;
        var messageItemsToBeDeleted = await queryProcessor.ProcessAsync(new GetMessageItemListToBeDeletedQuery2(input.UserId, peer.PeerId, obj.MaxId, pageSize, obj.Revoke, obj.MinDate, obj.MaxDate));
        // Without just_clear the dialog is removed once no message is left in it
        var removeDialog = !obj.JustClear && !hasDateRange && isPrivatePeer;
        if (messageItemsToBeDeleted.Count == 0)
        {
            if (removeDialog)
            {
                await commandBus.PublishAsync(new DeleteDialogCommand(DialogId.Create(input.UserId, peer)));
            }

            var cachedPts = ptsHelper.GetCachedPts(input.UserId);
            return new TAffectedHistory
            {
                Offset = 0,
                Pts = cachedPts,
                PtsCount = 0
            };
        }

        // The own messages are returned newest first, a page that is not full is the last one
        var isLastPage = messageItemsToBeDeleted.Count(p => p.OwnerUserId == input.UserId) < pageSize;
        var dialogTopMessageItems = await messageItemsToBeDeleted.GetDialogTopMessageItemsAsync(queryProcessor,
            _ => removeDialog && isLastPage);
        var command = new StartDeleteHistoryCommand(TempId.New, input.ToRequestInfo(), messageItemsToBeDeleted,
            obj.Revoke, obj.Revoke, dialogTopMessageItems: dialogTopMessageItems, isLastPage: isLastPage);
        await commandBus.PublishAsync(command);
        return null!;
    }
}
