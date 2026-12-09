namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.likePost" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class LikePostHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestLikePost, IBool>
{
    protected override async Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestLikePost obj)
    {
        return new TBoolTrue();
    }
}
