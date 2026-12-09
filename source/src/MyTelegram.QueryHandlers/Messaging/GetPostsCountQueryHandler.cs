namespace MyTelegram.QueryHandlers.Messaging;

public class GetPostsCountQueryHandler(
    IQueryOnlyReadModelStore<MessageReadModel> store,
    IQueryOnlyReadModelStore<MessageTokenReadModel> messageTokenStore)
    : IQueryHandler<GetPostsCountQuery, int>
{
    public async Task<int> ExecuteQueryAsync(GetPostsCountQuery query, CancellationToken cancellationToken)
    {
        var searchQuery = new SearchPostsQuery(query.Hashtag, query.Query, query.Tokens, 0, 0, 0, 0);
        if (query.Tokens?.Count > 0)
        {
            var tokenPredicate = SearchPostsQueryHandler.BuildTokenPredicate(searchQuery);
            return (int)await messageTokenStore.CountAsync(tokenPredicate, cancellationToken);
        }

        var predicate = SearchPostsQueryHandler.BuildPredicate(searchQuery);
        return (int)await store.CountAsync(predicate, cancellationToken);
    }
}
