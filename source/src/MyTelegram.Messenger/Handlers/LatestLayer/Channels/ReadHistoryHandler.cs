namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Mark <a href="https://corefork.telegram.org/api/channel">channel/supergroup</a> history as read
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.readHistory"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
internal sealed class ReadHistoryHandler(ICommandBus commandBus, IQueryProcessor queryProcessor, IChannelAppService channelAppService) : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestReadHistory, IBool>
{
    // Only the senders of the latest messages read by one request are told that their messages were read
    private const int MaxOutboxSenderMessageCount = 200;

    protected override async Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Channels.RequestReadHistory obj)
    {
        if (obj.Channel is not TInputChannel inputChannel)
        {
            return new TBoolTrue();
        }

        var channelId = inputChannel.ChannelId;
        if (obj.MaxId > 0)
        {
            var messageReadModel = await queryProcessor.ProcessAsync(new GetMessageByIdQuery(MessageId.Create(channelId, obj.MaxId).Value));
            if (messageReadModel == null)
            {
                RpcErrors.RpcErrors400.MessageIdInvalid.ThrowRpcError();
            }
        }

        var dialogReadModel = await queryProcessor.ProcessAsync(new GetDialogByIdQuery(DialogId.Create(input.UserId, channelId.ToChannelPeer()).Value));
        if (dialogReadModel == null)
        {
            return new TBoolTrue();
        }

        var channelReadModel = await channelAppService.GetAsync(channelId);
        // max_id = 0 reads the whole history
        var maxId = obj.MaxId > 0 ? obj.MaxId : channelReadModel.TopMessageId;
        if (dialogReadModel.ReadInboxMaxId >= maxId)
        {
            return new TBoolFalse();
        }

        var outboxSenderUserIds = await GetOutboxSenderUserIdsAsync(input.UserId, channelReadModel, dialogReadModel.ReadInboxMaxId, maxId);
        var command = new UpdateReadChannelInboxCommand(
            DialogId.Create(input.UserId, PeerType.Channel, channelId), input.ToRequestInfo(),
            channelId, outboxSenderUserIds, maxId);
        await commandBus.PublishAsync(command);

        return null!;
    }

    private async Task<List<long>> GetOutboxSenderUserIdsAsync(long readerUserId, IChannelReadModel channelReadModel, int readInboxMaxId, int maxId)
    {
        // The read state of the outbox is not shown in broadcast channels
        if (channelReadModel.Broadcast)
        {
            return [];
        }

        var senderUserIds = await queryProcessor.ProcessAsync(new GetChannelMessageSenderUserIdsQuery(channelReadModel.ChannelId,
            readInboxMaxId, maxId, MaxOutboxSenderMessageCount));

        return senderUserIds.Where(p => p != 0 && p != readerUserId && !p.IsBotPeer()).Distinct().ToList();
    }
}