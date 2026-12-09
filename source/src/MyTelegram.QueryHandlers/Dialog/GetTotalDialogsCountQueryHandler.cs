namespace MyTelegram.QueryHandlers.Dialog;

public class GetTotalDialogsCountQueryHandler(IQueryOnlyReadModelStore<DialogReadModel> store) : IQueryHandler<GetTotalDialogsCountQuery, int>
{
    public async Task<int> ExecuteQueryAsync(GetTotalDialogsCountQuery query, CancellationToken cancellationToken)
    {
        return (int)await store.CountAsync(p => p.OwnerId == query.UserId, cancellationToken);
    }
}