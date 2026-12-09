namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Delete all messages sent by a specific participant of a given supergroup
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PARTICIPANT_ID_INVALID The specified participant ID is invalid.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.deleteParticipantHistory"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class DeleteParticipantHistoryHandler(IQueryProcessor queryProcessor, ICommandBus commandBus, IPeerHelper peerHelper, IPtsHelper ptsHelper, IChannelAdminRightsChecker channelAdminRightsChecker, IChannelAppService channelAppService) : RpcResultObjectHandler<RequestDeleteParticipantHistory, IAffectedHistory>
{
    protected override async Task<IAffectedHistory> HandleCoreAsync(IRequestInput input, RequestDeleteParticipantHistory obj)
    {
        var channelId = peerHelper.GetChannel(obj.Channel).PeerId;
        await channelAdminRightsChecker.CheckAdminRightAsync(channelId, input.UserId, rights => rights.DeleteMessages);
        var peer = peerHelper.GetPeer(obj.Participant);
        var pageSize = MyTelegramConsts.ClearHistoryDefaultPageSize;
        var messageIds = (await queryProcessor.ProcessAsync(new GetMessageIdListByUserIdQuery(channelId, peer.PeerId, pageSize))).ToList();
        // The ids are returned newest first, a page that is not full is the last one
        var isLastPage = messageIds.Count < pageSize;
        // The first message (channel created) is kept
        messageIds.Remove(1);
        var channelReadModel = await channelAppService.GetAsync(channelId);
        channelReadModel.ThrowExceptionIfChannelDeleted();

        if (messageIds.Count > 0)
        {
            var newTopMessageId = await queryProcessor.ProcessAsync(new GetTopMessageIdQuery(channelId, channelId, messageIds));

            var command = new StartDeleteParticipantHistoryCommand(TempId.New, input.ToRequestInfo(), channelId, messageIds, newTopMessageId, isLastPage);
            await commandBus.PublishAsync(command);
            return null!;
        }

        return new TAffectedHistory
        {
            Pts = ptsHelper.GetCachedPts(channelId),
            PtsCount = 0,
            Offset = 0
        };
    }
}
