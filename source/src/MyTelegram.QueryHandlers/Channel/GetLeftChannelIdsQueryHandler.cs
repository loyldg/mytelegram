namespace MyTelegram.QueryHandlers.Channel;

public class GetLeftChannelIdsQueryHandler
    (IQueryOnlyReadModelStore<ChannelMemberReadModel> store) : IQueryHandler<GetLeftChannelIdsQuery, IReadOnlyCollection<long>>
{
    public async Task<IReadOnlyCollection<long>> ExecuteQueryAsync(GetLeftChannelIdsQuery query,
        CancellationToken cancellationToken)
    {
        Expression<Func<ChannelMemberReadModel, bool>> predicate = p => p.UserId == query.UserId && p.Left;
        predicate = predicate.WhereIf(query.ChannelIds?.Count > 0, p => query.ChannelIds!.Contains(p.ChannelId));
        // A stable order is required for skip based paging
        var sort = new SortOptions<ChannelMemberReadModel>(p => p.ChannelId, SortType.Ascending);

        return await store.FindAsync(predicate, p => p.ChannelId, skip: Math.Max(query.Skip, 0), limit: query.Limit,
            sort: sort, cancellationToken: cancellationToken);
    }
}