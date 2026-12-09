namespace MyTelegram.QueryHandlers.Messaging;

public class GetPollIdByMessageIdQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store) : IQueryHandler<GetPollIdByMessageIdQuery, long?>
{
    public async Task<long?> ExecuteQueryAsync(GetPollIdByMessageIdQuery query,
        CancellationToken cancellationToken)
    {
        if (query.OwnerPeerId.HasValue)
        {
            return await store.FirstOrDefaultAsync(
                p => p.OwnerPeerId == query.OwnerPeerId.Value && p.MessageId == query.MessageId,
                p => p.PollId, cancellationToken: cancellationToken);
        }

        return await store.FirstOrDefaultAsync(p => p.ToPeerId == query.PeerId && p.MessageId == query.MessageId,
            p => p.PollId, cancellationToken: cancellationToken);
    }
}
