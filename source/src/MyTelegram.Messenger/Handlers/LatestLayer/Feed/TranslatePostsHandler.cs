namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.translatePosts" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class TranslatePostsHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestTranslatePosts, MyTelegram.Schema.Messages.ITranslatedText>
{
    protected override Task<MyTelegram.Schema.Messages.ITranslatedText> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestTranslatePosts obj)
    {
        throw new NotImplementedException();
    }
}
