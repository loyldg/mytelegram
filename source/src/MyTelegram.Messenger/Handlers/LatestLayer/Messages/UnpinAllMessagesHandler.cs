namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// <a href="https://corefork.telegram.org/api/pin">Unpin</a> all pinned messages
/// Possible errors
/// Code Type Description
/// 400 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 400 CHAT_NOT_MODIFIED No changes were made to chat information because the new information you passed is identical to the current information.
/// 400 INPUT_USER_DEACTIVATED The specified user was deleted.
/// 400 PEER_ID_INVALID The provided peer id is invalid.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.unpinAllMessages"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class UnpinAllMessagesHandler(
    ICommandBus commandBus,
    IPeerHelper peerHelper,
    IChannelAccessGuard channelAccessGuard,
    IPtsHelper ptsHelper,
    IQueryProcessor queryProcessor) : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestUnpinAllMessages, MyTelegram.Schema.Messages.IAffectedHistory>
{
    protected override async Task<MyTelegram.Schema.Messages.IAffectedHistory> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Messages.RequestUnpinAllMessages obj)
    {
        var userId = input.ConnectedBotData?.UserId ?? input.UserId;
        var peer = peerHelper.GetPeer(obj.Peer, userId);
        var ownerPeerId = userId;
        if (peer.PeerType == PeerType.Channel)
        {
            await channelAccessGuard.EnsureCanPinMessagesAsync(userId, peer.PeerId);
            ownerPeerId = peer.PeerId;
        }

        var savedPeerId = obj.SavedPeerId == null ? (long?)null : peerHelper.GetPeer(obj.SavedPeerId, userId)?.PeerId;
        const int limit = MyTelegramConsts.UnPinAllMessagesDefaultPageSize;
        var messageItems = await queryProcessor.ProcessAsync(new GetSimpleMessageListQuery(userId, peer, null, true, true,
            limit, obj.TopMsgId, savedPeerId, OtherParticipantPinned: true));
        if (messageItems.Count == 0)
        {
            return new TAffectedHistory
            {
                Pts = ptsHelper.GetCachedPts(ownerPeerId),
                PtsCount = 0,
                Offset = 0
            };
        }

        // The query is limited by the messages of the owner, a full page means there may be more pinned messages
        var hasMore = messageItems.Count(p => p.OwnerPeerId == ownerPeerId) >= limit;
        var command = new StartUnpinAllMessagesCommand(TempId.New, input.ToRequestInfo(), messageItems, peer, hasMore, userId);
        await commandBus.PublishAsync(command);
        return null!;
    }
}