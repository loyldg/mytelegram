namespace MyTelegram.QueryHandlers.Messaging;

public class GetChannelMessageSenderUserIdsQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store)
    : IQueryHandler<GetChannelMessageSenderUserIdsQuery, IReadOnlyCollection<long>>
{
    public async Task<IReadOnlyCollection<long>> ExecuteQueryAsync(GetChannelMessageSenderUserIdsQuery query, CancellationToken cancellationToken)
    {
        var senderUserIds = await store.FindAsync(
            p => p.OwnerPeerId == query.ChannelId && p.MessageId > query.MinMessageId && p.MessageId <= query.MaxMessageId,
            p => p.SenderUserId,
            limit: query.Limit,
            sort: new SortOptions<MessageReadModel>(p => p.MessageId, SortType.Descending),
            cancellationToken: cancellationToken);

        return senderUserIds.Distinct().ToList();
    }
}
