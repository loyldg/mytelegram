using EventFlow.ReadStores;

namespace MyTelegram.Messenger.CommandServer.Services;

public class MyDispatchToReadStores(
    IEnumerable<IReadStoreManager> readStoreManagers,
    IDispatchToReadStoresResilienceStrategy dispatchToReadStoresResilienceStrategy)
    : IDispatchToReadStores
{
    private readonly IReadOnlyCollection<IReadStoreManager> _readStoreManagers = readStoreManagers.ToList();

    public async Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        var updateReadStoresTasks = _readStoreManagers
            .Select(async rsm =>
            {
                await dispatchToReadStoresResilienceStrategy.BeforeUpdateAsync(
                        rsm,
                        domainEvents,
                        cancellationToken)
                    .ConfigureAwait(false);
                try
                {
                    await rsm.UpdateReadStoresAsync(domainEvents, cancellationToken);
                    await dispatchToReadStoresResilienceStrategy.UpdateSucceededAsync(
                            rsm,
                            domainEvents,
                            cancellationToken)
                        .ConfigureAwait(false);
                }
                catch (Exception e)
                {
                    if (!await dispatchToReadStoresResilienceStrategy.HandleUpdateFailedAsync(
                                rsm,
                                domainEvents,
                                e,
                                cancellationToken)
                            .ConfigureAwait(false))
                    {
                        throw;
                    }
                }
            });

        await Task.WhenAll(updateReadStoresTasks).ConfigureAwait(false);
    }
}