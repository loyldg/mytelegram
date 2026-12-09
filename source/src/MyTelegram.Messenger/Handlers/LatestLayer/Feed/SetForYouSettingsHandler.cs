namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.setForYouSettings" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SetForYouSettingsHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestSetForYouSettings, MyTelegram.Schema.IFeedSettings>
{
    protected override async Task<MyTelegram.Schema.IFeedSettings> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestSetForYouSettings obj)
    {
        return new TFeedSettings
        {
            FilterIds = [],
        };
    }
}
