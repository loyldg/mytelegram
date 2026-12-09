namespace MyTelegram.QueryHandlers.Messaging;

public class GetMessageReadParticipantsQueryHandler(IQueryOnlyReadModelStore<ReadingHistoryReadModel> store) :
    IQueryHandler<GetMessageReadParticipantsQuery,
    IReadOnlyCollection<IReadingHistoryReadModel>>
{
    public async Task<IReadOnlyCollection<IReadingHistoryReadModel>> ExecuteQueryAsync(GetMessageReadParticipantsQuery query,
        CancellationToken cancellationToken)
    {
        var readingHistoryList = await store.FindAsync(
            p => p.TargetPeerId == query.TargetPeerId &&
                 p.MessageId >= query.MessageId && p.ReaderPeerId != query.SelfUserId,
            limit: 1000,
            sort: new SortOptions<ReadingHistoryReadModel>(p => p.MessageId, SortType.Ascending),
            cancellationToken: cancellationToken);

        return readingHistoryList
            .GroupBy(p => p.ReaderPeerId)
            .Select(g => g.First())
            .Take(100)
            .ToList();
    }
}
