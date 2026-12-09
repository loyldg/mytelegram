using MyTelegram.Schema.Feed;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.getFeed" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetFeedHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestGetFeed, MyTelegram.Schema.Feed.IFeedMessages>
{
    protected override async Task<MyTelegram.Schema.Feed.IFeedMessages> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestGetFeed obj)
    {
        return new TFeedMessages
        {
            Chats = [],
            Messages = [],
            Users = [],
            Settings = new TFeedSettings
            {
                FilterIds = []
            }
        };
    }
}
