namespace MyTelegram.QueryHandlers.Messaging;

public class GetPostMessageIdByMessageIdQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store)
    : IQueryHandler<GetPostMessageIdByMessageIdQuery, int?>
{
    public async Task<int?> ExecuteQueryAsync(GetPostMessageIdByMessageIdQuery query, CancellationToken cancellationToken)
    {
        return await store.FirstOrDefaultAsync(
            p => p.OwnerPeerId == query.ChannelId && p.MessageId == query.MessageId,
            p => p.PostMessageId, cancellationToken: cancellationToken);
    }
}