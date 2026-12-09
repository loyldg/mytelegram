using MyTelegram.Schema.Feed;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.getHiddenChannels" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetHiddenChannelsHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestGetHiddenChannels, MyTelegram.Schema.Feed.IHiddenChannels>
{
    protected override async Task<MyTelegram.Schema.Feed.IHiddenChannels> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestGetHiddenChannels obj)
    {
        return new THiddenChannels
        {
            Chats = [],
            Users = [],
            Items = [],
            NextOffset = string.Empty
        };
    }
}
