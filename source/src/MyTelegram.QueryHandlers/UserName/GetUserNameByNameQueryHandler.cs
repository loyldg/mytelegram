namespace MyTelegram.QueryHandlers.UserName;

public class
    GetUserNameByNameQueryHandler(IQueryOnlyReadModelStore<UserNameReadModel> store) : IQueryHandler<GetUserNameByNameQuery, IUserNameReadModel?>
{
    public async Task<IUserNameReadModel?> ExecuteQueryAsync(GetUserNameByNameQuery query,
        CancellationToken cancellationToken)
    {
        // The read model id is derived from the lowercase username, look it up by id so the primary key index is used
        var id = MyTelegram.Domain.Aggregates.UserName.UserNameId.Create(query.Name).Value;
        return await store.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }
}
