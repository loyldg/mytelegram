namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.readFeed" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class ReadFeedHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestReadFeed, MyTelegram.Schema.IUpdates>
{
    protected override Task<MyTelegram.Schema.IUpdates> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestReadFeed obj)
    {
        throw new NotImplementedException();
    }
}
