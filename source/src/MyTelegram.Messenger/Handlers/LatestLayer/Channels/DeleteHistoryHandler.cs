using RequestDeleteHistory = MyTelegram.Schema.Channels.RequestDeleteHistory;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Delete the history of a <a href="https://corefork.telegram.org/api/channel">supergroup</a>
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 400 CHANNEL_PARICIPANT_MISSING The current user is not in the channel.
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHANNEL_TOO_BIG This channel has too many participants (&gt;1000) to be deleted.
/// 400 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.deleteHistory"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class DeleteHistoryHandler(IQueryProcessor queryProcessor, ICommandBus commandBus,
    IPeerHelper peerHelper,
    IChannelAppService channelAppService,
    IChannelAdminRightsChecker channelAdminRightsChecker) : RpcResultObjectHandler<RequestDeleteHistory, IUpdates> //, IShouldCacheRequest
{
    protected override async Task<IUpdates> HandleCoreAsync(IRequestInput input, RequestDeleteHistory obj)
    {
        var channelId = peerHelper.GetChannel(obj.Channel).PeerId;
        var channelReadModel = await channelAppService.GetAsync(channelId, false);
        // Only the history of supergroups can be deleted
        if (channelReadModel == null! || channelReadModel.IsDeleted || channelReadModel.Broadcast)
        {
            RpcErrors.RpcErrors400.ChannelInvalid.ThrowRpcError();
        }

        var channelMemberReadModel = await queryProcessor.ProcessAsync(new GetChannelMemberByUserIdQuery(channelId, input.UserId));
        if (channelMemberReadModel == null || channelMemberReadModel.Kicked || channelMemberReadModel.Left)
        {
            RpcErrors.RpcErrors400.ChannelPrivate.ThrowRpcError();
        }

        // Clients send int.MaxValue (or 0) to delete the whole history
        var maxId = obj.MaxId <= 0 || obj.MaxId > channelReadModel!.TopMessageId ? channelReadModel!.TopMessageId : obj.MaxId;
        if (obj.ForEveryone)
        {
            await channelAdminRightsChecker.CheckAdminRightAsync(channelId, input.UserId, adminRights => adminRights.DeleteMessages);
            var messageIds = await GetMessageIdsToDeleteAsync(channelId, maxId);

            if (messageIds.Count == 0)
            {
                return new TUpdates
                {
                    Updates = [],
                    Users = [],
                    Chats = [],
                    Date = DateTime.UtcNow.ToTimestamp()
                };
            }

            var newTopMessageId = await queryProcessor.ProcessAsync(new GetTopMessageIdQuery(channelId, channelId, messageIds));
            // Clients do not call channels.deleteHistory again, all messages are deleted at once
            var command = new StartDeleteParticipantHistoryCommand(TempId.New, input.ToRequestInfo(), channelId,
                messageIds, newTopMessageId, isLastPage: true, isDeleteHistoryForEveryone: true);
            await commandBus.PublishAsync(command);
        }
        else
        {
            var command = new ClearChannelHistoryCommand(DialogId.Create(input.UserId, PeerType.Channel, channelId), input.ToRequestInfo(), maxId);
            await commandBus.PublishAsync(command);
        }

        return null!;
    }

    private async Task<List<int>> GetMessageIdsToDeleteAsync(long channelId, int maxId)
    {
        var pageSize = MyTelegramConsts.ClearHistoryDefaultPageSize;
        var messageIds = new List<int>();
        while (true)
        {
            var pageMessageIds = await queryProcessor.ProcessAsync(new GetMessageIdListByChannelIdQuery(channelId, pageSize, maxId));
            messageIds.AddRange(pageMessageIds);
            // The ids are returned newest first
            if (pageMessageIds.Count < pageSize)
            {
                break;
            }

            maxId = pageMessageIds.Min() - 1;
            if (maxId <= 1)
            {
                break;
            }
        }

        // Keep the first message (channel created)
        messageIds.Remove(1);

        return messageIds;
    }
}
