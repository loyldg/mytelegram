// ReSharper disable once CheckNamespace

namespace MyTelegram.Queries;

public class GetPeerNotifySettingsListQueryHandler(IQueryOnlyReadModelStore<PeerNotifySettingsReadModel> store)
    : IQueryHandler<GetPeerNotifySettingsListQuery,
    IReadOnlyCollection<IPeerNotifySettingsReadModel>>
{
    public async Task<IReadOnlyCollection<IPeerNotifySettingsReadModel>> ExecuteQueryAsync(
        GetPeerNotifySettingsListQuery query,
        CancellationToken cancellationToken)
    {
        if (query.PeerNotifySettingsIdList.Count == 0)
        {
            return [];
        }

        return await store.FindAsync(p => query.PeerNotifySettingsIdList.Contains(p.Id), cancellationToken: cancellationToken);
    }
}
