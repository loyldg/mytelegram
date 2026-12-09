namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Delete a <a href="https://corefork.telegram.org/api/channel">channel/supergroup</a>
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 406 CHANNEL_TOO_LARGE Channel is too large to be deleted; this error is issued when trying to delete channels with more than 1000 members (subject to change).
/// 400 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 400 CHAT_NOT_MODIFIED No changes were made to chat information because the new information you passed is identical to the current information.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.deleteChannel"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class DeleteChannelHandler(ICommandBus commandBus,
    IChannelAppService channelAppService,
    IChannelAdminRightsChecker channelAdminRightsChecker, IPeerHelper peerHelper) : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestDeleteChannel, MyTelegram.Schema.IUpdates>
{
    protected override async Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Channels.RequestDeleteChannel obj)
    {
        await channelAdminRightsChecker.ThrowIfNotChannelOwnerAsync(obj.Channel, input.UserId);
        var peer = peerHelper.GetChannel(obj.Channel);
        var channelReadModel = await channelAppService.GetAsync(peer.PeerId);
        var command = new DeleteChannelCommand(ChannelId.Create(peer.PeerId), input.ToRequestInfo());
        await commandBus.PublishAsync(command);

        if (!string.IsNullOrEmpty(channelReadModel.UserName))
        {
            // Only released when the name is still registered for this channel
            var deleteUserNameCommand = new DeleteUserNameCommand(UserNameId.Create(channelReadModel.UserName), peer);
            await commandBus.PublishAsync(deleteUserNameCommand);
        }

        return null!;
    }
}