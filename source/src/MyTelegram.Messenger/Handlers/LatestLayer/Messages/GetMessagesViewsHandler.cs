namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Get and increase the view counter of a message sent or forwarded from a <a href="https://corefork.telegram.org/api/channel">channel</a>
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHAT_ID_INVALID The provided chat id is invalid.
/// 400 CHAT_NOT_MODIFIED No changes were made to chat information because the new information you passed is identical to the current information.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PEER_ID_INVALID The provided peer id is invalid.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.getMessagesViews"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class GetMessagesViewsHandler(
    IPeerHelper peerHelper,
    IQueryProcessor queryProcessor,
    IChannelAppService channelAppService,
    IChannelMessageViewsAppService channelMessageViewsAppService)
    : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestGetMessagesViews, MyTelegram.Schema.Messages.IMessageViews>
{
    protected override async Task<MyTelegram.Schema.Messages.IMessageViews> HandleCoreAsync(IRequestInput input, RequestGetMessagesViews obj)
    {
        if (obj.Id.Count == 0)
        {
            return new MyTelegram.Schema.Messages.TMessageViews
            {
                Views = [],
                Chats = [],
                Users = []
            };
        }

        var peer = peerHelper.GetPeer(obj.Peer, input.UserId);
        if (peer.PeerType == PeerType.Channel)
        {
            var channelReadModel = await channelAppService.GetAsync(peer.PeerId);
            channelReadModel.ThrowExceptionIfChannelDeleted();
            await channelAppService.CheckPrivateChannelAccessAsync(input.UserId, peer.PeerId);

            var views = await channelMessageViewsAppService.GetMessageViewsAsync(input.UserId,
                channelReadModel,
                obj.Id,
                obj.Increment);
            return new MyTelegram.Schema.Messages.TMessageViews
            {
                Chats = [],
                Users = [],
                Views = [.. views]
            };
        }

        var boxIdList = obj.Id.Where(p => p > 0).Distinct().Select(p => MessageId.Create(input.UserId, p).Value).ToList();
        var messages = boxIdList.Count == 0
            ? []
            : await queryProcessor.ProcessAsync(new GetMessagesByIdListQuery(boxIdList));
        var dict = messages.ToDictionary(k => k.MessageId, v => v);
        return new MyTelegram.Schema.Messages.TMessageViews
        {
            Chats = [],
            Users = [],
            Views = [..obj.Id.Select(p =>
            {
                dict.TryGetValue(p, out var box);
                return new Schema.TMessageViews
                {
                    Views = box?.Views
                };
            })]
        };
    }
}
