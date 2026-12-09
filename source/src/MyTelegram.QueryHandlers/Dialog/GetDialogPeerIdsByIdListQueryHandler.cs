namespace MyTelegram.QueryHandlers.Dialog;

public class GetDialogPeerIdsByIdListQueryHandler(IQueryOnlyReadModelStore<DialogReadModel> store) : IQueryHandler<GetDialogPeerIdsByIdListQuery, IReadOnlyCollection<long>>
{
    public async Task<IReadOnlyCollection<long>> ExecuteQueryAsync(GetDialogPeerIdsByIdListQuery query, CancellationToken cancellationToken)
    {
        return await store.FindAsync(p => query.Ids.Contains(p.Id), p => p.ToPeerId, cancellationToken: cancellationToken);
    }
}