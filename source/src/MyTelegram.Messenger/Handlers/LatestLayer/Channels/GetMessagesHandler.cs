namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Get <a href="https://corefork.telegram.org/api/channel">channel/supergroup</a> messages
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHAT_NOT_MODIFIED No changes were made to chat information because the new information you passed is identical to the current information.
/// 400 FROZEN_PARTICIPANT_MISSING The current account is <a href="https://corefork.telegram.org/api/auth#frozen-accounts">frozen</a>, and cannot access the specified peer.
/// 400 MESSAGE_IDS_EMPTY No message ids were provided.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 USER_BANNED_IN_CHANNEL You're banned from sending messages in supergroups/channels.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.getMessages"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class GetMessagesHandler(IMessageAppService messageAppService, IChannelAppService channelAppService, IGetHistoryConverterService getHistoryConverterService, IQueryProcessor queryProcessor) : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestGetMessages, MyTelegram.Schema.Messages.IMessages>
{
    private const int MaxMessageCount = 100;

    protected override async Task<IMessages> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Channels.RequestGetMessages obj)
    {
        long channelId = 0;
        var isMonoForum = false;
        var channelHistoryMinId = 0;
        if (obj.Channel is TInputChannel inputChannel)
        {
            channelId = inputChannel.ChannelId;
            var channelReadModel = await channelAppService.GetAsync(inputChannel.ChannelId, false);
            if (channelReadModel == null!)
            {
                RpcErrors.RpcErrors400.ChannelIdInvalid.ThrowRpcError();
            }

            // Non-members can not read messages of private channels
            if (await channelAppService.SendRpcErrorIfNotChannelMemberAsync(input, channelReadModel!))
            {
                return null!;
            }

            // Respect hidden pre-history for members joined after the history was hidden
            var dialogReadModel = await queryProcessor.ProcessAsync(new GetDialogByIdQuery(DialogId.Create(input.UserId, PeerType.Channel, channelId).Value));
            channelHistoryMinId = dialogReadModel?.ChannelHistoryMinId ?? 0;
        }
        else
        {
            RpcErrors.RpcErrors400.ChannelIdInvalid.ThrowRpcError();
        }

        var idList = new List<int>();
        // At most 100 messages can be fetched at once
        foreach (var inputMessage in obj.Id.Take(MaxMessageCount))
        {
            if (inputMessage is TInputMessageID inputMessageId)
            {
                idList.Add(inputMessageId.Id);
            }
        }

        var getMessageOutput = await messageAppService.GetMessagesAsync(new GetMessagesInput(input.UserId, channelId, idList, new Peer(PeerType.Channel, channelId)) { Limit = MaxMessageCount, ChannelHistoryMinId = channelHistoryMinId });
        return await getHistoryConverterService.ToMessagesAsync(input, getMessageOutput);
    }
}