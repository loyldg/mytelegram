namespace MyTelegram.QueryHandlers.Messaging;

public class GetMessageItemListToBeDeletedQuery2Handler(IQueryOnlyReadModelStore<MessageReadModel> store)
    : IQueryHandler<GetMessageItemListToBeDeletedQuery2, IReadOnlyCollection<MessageItemToBeDeleted>>
{
    public Task<IReadOnlyCollection<MessageItemToBeDeleted>> ExecuteQueryAsync(GetMessageItemListToBeDeletedQuery2 query, CancellationToken cancellationToken)
    {
        Expression<Func<MessageReadModel, bool>> predicate = p => p.ToPeerId == query.ToPeerId;
        predicate = predicate
            // Clients send int.MaxValue (or 0) to delete the whole history
            .WhereIf(query.MaxId > 0 && query.MaxId < int.MaxValue, p => p.MessageId <= query.MaxId)
            .WhereIf(query.MinDate > 0, p => p.Date > query.MinDate)
            .WhereIf(query.MaxDate > 0, p => p.Date < query.MaxDate);

        return store.FindMessageItemsToBeDeletedAsync(query.OwnerPeerId, predicate, query.Revoke, query.Limit,
            cancellationToken);
    }
}
