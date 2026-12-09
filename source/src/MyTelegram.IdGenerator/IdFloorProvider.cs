
namespace MyTelegram.IdGenerator;

public sealed class IdFloorProvider(IQueryProcessor queryProcessor, IQueryFilterScope queryFilterScope) : IIdFloorProvider
{
    public async Task<long> GetFloorAsync(IdType idType, long key, CancellationToken cancellationToken = default)
    {
        using (queryFilterScope.DisableSoftDelete())
        {
            var floor = idType switch
            {
                IdType.MessageId => await queryProcessor.ProcessAsync(new GetMaxMessageIdByPeerIdQuery(key), cancellationToken),
                IdType.UserId or IdType.UserSequence =>
                    await queryProcessor.ProcessAsync(new GetMaxUserIdQuery(), cancellationToken),
                IdType.ChannelId or IdType.ChannelSequence =>
                    await queryProcessor.ProcessAsync(new GetMaxChannelIdQuery(), cancellationToken),
                // The pts read model stores the final value, the counter stores the raw sequence
                IdType.Pts => (await queryProcessor.ProcessAsync(new GetPtsByPeerIdQuery(key), cancellationToken))?.Pts -
                    MyTelegramConsts.PtsIdBase ?? 0,
                IdType.Qts => (await queryProcessor.ProcessAsync(new GetPtsByPeerIdQuery(key), cancellationToken))?.Qts ?? 0,
                _ => 0L
            };

            return Math.Max(floor, 0);
        }
    }
}
