namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Get link and embed info of a message in a <a href="https://corefork.telegram.org/api/channel">channel/supergroup</a>
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 MESSAGE_ID_INVALID The provided message id is invalid.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.exportMessageLink"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class ExportMessageLinkHandler(IPeerHelper peerHelper,
    IOptionsMonitor<MyTelegramMessengerServerOptions> options) : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestExportMessageLink, MyTelegram.Schema.IExportedMessageLink>
{
    protected override Task<IExportedMessageLink> HandleCoreAsync(IRequestInput input, RequestExportMessageLink obj)
    {
        var peer = peerHelper.GetChannel(obj.Channel);
        return Task.FromResult<IExportedMessageLink>(new TExportedMessageLink
        {
            Link = $"{options.CurrentValue.JoinChatDomain.EnsureEndsWith("/")}c/{peer.PeerId}/{obj.Id}",
            Html = string.Empty
        });
    }
}