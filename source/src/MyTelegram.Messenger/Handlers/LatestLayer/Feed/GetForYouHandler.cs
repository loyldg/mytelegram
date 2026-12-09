using MyTelegram.Schema.Feed;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.getForYou" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetForYouHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestGetForYou, MyTelegram.Schema.Feed.IForYouFeed>
{
    protected override async Task<MyTelegram.Schema.Feed.IForYouFeed> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestGetForYou obj)
    {
        return new TForYouFeed
        {
            Users = [],
            Chats = [],
            Items = []
        };
    }
}
