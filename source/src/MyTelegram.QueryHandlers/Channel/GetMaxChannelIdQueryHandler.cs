namespace MyTelegram.QueryHandlers.Channel;

public class GetMaxChannelIdQueryHandler(IQueryOnlyReadModelStore<ChannelReadModel> store) : IQueryHandler<GetMaxChannelIdQuery, long>
{
    public async Task<long> ExecuteQueryAsync(GetMaxChannelIdQuery query, CancellationToken cancellationToken)
    {
        //var maxId = await store.FirstOrDefaultAsync(p => p.Sequence > 0, p => p.Sequence, sort: new SortOptions<ChannelReadModel>(p => p.Sequence, SortType.Descending), cancellationToken: cancellationToken);
        //if (maxId > 0)
        //{
        //    return maxId;
        //}

        //1600000230121
        //900000000000
        var id = (await store.FirstOrDefaultAsync(p => p.ChannelId < 900000000000, p => p.ChannelId,
            sort: new SortOptions<ChannelReadModel>(p => p.ChannelId, SortType.Descending), cancellationToken: cancellationToken));

        if (id > 0)
        {
            id -= MyTelegramConsts.ChannelIdBase;
        }
        else
        {
            id = 0;
        }

        return id;
    }
}