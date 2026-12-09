namespace MyTelegram.QueryHandlers.Messaging;

public class GetLatestIncomingMessageQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store)
    : IQueryHandler<GetLatestIncomingMessageQuery, IMessageReadModel?>
{
    public async Task<IMessageReadModel?> ExecuteQueryAsync(GetLatestIncomingMessageQuery query, CancellationToken cancellationToken)
    {
        var messages = await store.FindAsync(
            p => p.OwnerPeerId == query.OwnerUserId && p.ToPeerId == query.ToPeerId && !p.Out &&
                 p.MessageId > query.MinMessageId && p.MessageId <= query.MaxMessageId,
            limit: 1,
            sort: new SortOptions<MessageReadModel>(p => p.MessageId, SortType.Descending),
            cancellationToken: cancellationToken);

        return messages.FirstOrDefault();
    }
}
