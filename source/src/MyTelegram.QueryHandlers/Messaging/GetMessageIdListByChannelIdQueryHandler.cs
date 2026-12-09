namespace MyTelegram.QueryHandlers.Messaging;

public class
    GetMessageIdListByChannelIdQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store) : IQueryHandler<GetMessageIdListByChannelIdQuery, IReadOnlyCollection<int>>
{
    public async Task<IReadOnlyCollection<int>> ExecuteQueryAsync(GetMessageIdListByChannelIdQuery query,
        CancellationToken cancellationToken)
    {
        Expression<Func<MessageReadModel, bool>> predicate = p => p.OwnerPeerId == query.ChannelId;
        predicate = predicate.WhereIf(query.MaxId > 0, p => p.MessageId <= query.MaxId);

        return await store.FindAsync(predicate,
                p => p.MessageId,
                limit: query.Limit,
                sort: new SortOptions<MessageReadModel>(p => p.MessageId, SortType.Descending),
                cancellationToken: cancellationToken);
    }
}
