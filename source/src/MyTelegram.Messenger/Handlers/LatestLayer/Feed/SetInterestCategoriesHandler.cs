namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.setInterestCategories" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class SetInterestCategoriesHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestSetInterestCategories, IBool>
{
    protected override async Task<IBool> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestSetInterestCategories obj)
    {
        return new TBoolTrue();
    }
}
