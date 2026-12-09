namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.getSettings" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetSettingsHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestGetSettings, MyTelegram.Schema.IFeedSettings>
{
    protected override Task<MyTelegram.Schema.IFeedSettings> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestGetSettings obj)
    {
        return Task.FromResult<MyTelegram.Schema.IFeedSettings>(new TFeedSettings
        {
            FilterIds = []
        });
    }
}
