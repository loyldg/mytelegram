namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.setChannelHidden" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SetChannelHiddenHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestSetChannelHidden, IBool>
{
    protected override async Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestSetChannelHidden obj)
    {
        return new TBoolTrue();
    }
}
