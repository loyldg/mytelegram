namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.editChannelNews" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class EditChannelNewsHandler : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestEditChannelNews, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Channels.RequestEditChannelNews obj)
    {
        throw new NotImplementedException();
    }
}
