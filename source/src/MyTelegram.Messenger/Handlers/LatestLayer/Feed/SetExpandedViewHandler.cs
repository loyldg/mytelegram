namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.setExpandedView" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SetExpandedViewHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestSetExpandedView, MyTelegram.Schema.IFeedSettings>
{
    protected override async  Task<MyTelegram.Schema.IFeedSettings> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestSetExpandedView obj)
    {
        return new TFeedSettings
        {
            FilterIds = [],
        };
    }
}
