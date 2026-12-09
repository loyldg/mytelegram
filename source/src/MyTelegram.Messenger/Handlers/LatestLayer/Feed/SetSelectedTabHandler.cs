namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.setSelectedTab" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SetSelectedTabHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestSetSelectedTab, MyTelegram.Schema.IFeedSettings>
{
    protected override async Task<MyTelegram.Schema.IFeedSettings> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestSetSelectedTab obj)
    {
        return new TFeedSettings
        {
            FilterIds = []
        };
    }
}
