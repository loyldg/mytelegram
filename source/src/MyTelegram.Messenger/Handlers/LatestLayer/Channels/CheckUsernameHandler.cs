namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Check if a username is free and can be assigned to a channel/supergroup
/// Possible errors
/// Code Type Description
/// 400 CHANNELS_ADMIN_PUBLIC_TOO_MUCH You're admin of too many public channels, make some channels private to change the username of this channel.
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHAT_ID_INVALID The provided chat id is invalid.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PEER_ID_INVALID The provided peer id is invalid.
/// 400 USERNAME_INVALID The provided username is not valid.
/// 400 USERNAME_OCCUPIED The provided username is already occupied.
/// 400 USERNAME_PURCHASE_AVAILABLE The specified username can be purchased on <a href="https://fragment.com/">https://fragment.com</a>.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.checkUsername"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class CheckUsernameHandler(IUsernameHelper usernameHelper, IChannelAppService channelAppService, IChannelAdminRightsChecker channelAdminRightsChecker)
    : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestCheckUsername, IBool>
{
    protected override async Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Channels.RequestCheckUsername obj)
    {
        Peer? channelPeer = null;
        var isPublic = false;
        switch (obj.Channel)
        {
            case TInputChannel inputChannel:
                await channelAdminRightsChecker.ThrowIfNotChannelOwnerAsync(inputChannel, input.UserId);
                var channelReadModel = await channelAppService.GetAsync(inputChannel.ChannelId);
                channelPeer = inputChannel.ChannelId.ToChannelPeer();
                isPublic = !string.IsNullOrEmpty(channelReadModel.UserName);
                break;
            case TInputChannelEmpty:
                // Checking a username for a channel that is about to be created
                break;
            default:
                RpcErrors.RpcErrors400.ChannelInvalid.ThrowRpcError();
                break;
        }

        // Checked before the format: clients probe the limit with an invalid username when opening the channel type box
        if (!isPublic)
        {
            await usernameHelper.EnsurePublicChannelLimitNotReachedAsync(input.UserId);
        }

        if (!usernameHelper.IsValidUsernameFormat(obj.Username))
        {
            RpcErrors.RpcErrors400.UsernameInvalid.ThrowRpcError();
        }

        var availability = await usernameHelper.GetAvailabilityAsync(obj.Username, channelPeer);
        if (availability == UsernameAvailability.PurchaseAvailable)
        {
            RpcErrors.RpcErrors400.UsernamePurchaseAvailable.ThrowRpcError();
        }

        return availability is UsernameAvailability.Available or UsernameAvailability.OwnedBySelf
            ? new TBoolTrue()
            : new TBoolFalse();
    }
}
