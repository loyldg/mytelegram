using MyTelegram.Schema.Feed;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Feed;

/// <summary>
/// <para><c>See <a href="https://corefork.telegram.org/method/feed.getInterestCategories" /> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ?] [Bot ?] [Anonymous ?]
/// </remarks>
internal sealed class GetInterestCategoriesHandler : RpcResultObjectHandler<MyTelegram.Schema.Feed.RequestGetInterestCategories, MyTelegram.Schema.Feed.IInterestCategories>
{
    protected override async Task<MyTelegram.Schema.Feed.IInterestCategories> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Feed.RequestGetInterestCategories obj)
    {
        return new TInterestCategories
        {
            Categories = [],
            Selected = []
        };
    }
}
