namespace MyTelegram.QueryHandlers.Messaging;

public class GetMessageItemListToBeDeletedQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store)
    : IQueryHandler<GetMessageItemListToBeDeletedQuery, IReadOnlyCollection<MessageItemToBeDeleted>>
{
    public Task<IReadOnlyCollection<MessageItemToBeDeleted>> ExecuteQueryAsync(GetMessageItemListToBeDeletedQuery query, CancellationToken cancellationToken)
    {
        return store.FindMessageItemsToBeDeletedAsync(query.OwnerPeerId,
            p => query.MessageIds.Contains(p.MessageId),
            query.Revoke,
            0,
            cancellationToken);
    }
}
