namespace MyTelegram.QueryHandlers.Updates;

public class GetUpdatesQueryHandler(IQueryOnlyReadModelStore<UpdatesReadModel> store) : IQueryHandler<GetUpdatesQuery, IReadOnlyCollection<IUpdatesReadModel>>
{
    public async Task<IReadOnlyCollection<IUpdatesReadModel>> ExecuteQueryAsync(GetUpdatesQuery query,
        CancellationToken cancellationToken)
    {
        Expression<Func<UpdatesReadModel, bool>> predicate = p => p.OwnerPeerId == query.PeerId &&
                                                                  (p.OnlySendToUserId == null || p.OnlySendToUserId == query.SelfUserId);
        predicate =
            predicate
            //.WhereIf(query.Date > 0, p => p.Date > query.Date)
            .WhereIf(query.MinPts > 0, p => p.Pts > query.MinPts);

        // Sorted by pts, otherwise the limit may skip lower pts and the difference would lose updates
        return await store.FindAsync(predicate,
            0,
            query.Limit,
            sort: new SortOptions<UpdatesReadModel>(p => p.Pts, SortType.Ascending),
            cancellationToken: cancellationToken);
    }
}