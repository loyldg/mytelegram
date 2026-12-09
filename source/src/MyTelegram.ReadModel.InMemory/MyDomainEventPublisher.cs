using EventFlow.Configuration;
using EventFlow.Configuration.Cancellation;
using EventFlow.Jobs;
using EventFlow.Provided.Jobs;
using EventFlow.ReadStores;
using EventFlow.Sagas;
using EventFlow.Subscribers;

namespace MyTelegram.EventFlow;

public class MyDomainEventPublisher2(
    IDispatchToEventSubscribers dispatchToEventSubscribers,
    IDispatchToSagas dispatchToSagas,
    IJobScheduler jobScheduler,
    IServiceProvider serviceProvider,
    IEventFlowConfiguration eventFlowConfiguration,
    IEnumerable<ISubscribeSynchronousToAll> subscribeSynchronousToAlls,
    ICancellationConfiguration cancellationConfiguration,
    ILogger<DomainEventPublisher> logger,
    IDispatchToReadStores dispatchToReadStores) : IDomainEventPublisher
{
    private readonly IReadOnlyCollection<ISubscribeSynchronousToAll> _subscribeSynchronousToAlls = subscribeSynchronousToAlls.ToList();

    public Task PublishAsync<TAggregate, TIdentity>(
        TIdentity id,
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
    {
        return PublishAsync(
            domainEvents,
            cancellationToken);
    }

    public async Task PublishAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        cancellationToken = cancellationConfiguration.Limit(cancellationToken, CancellationBoundary.BeforeUpdatingReadStores);
        var token = cancellationToken;
        await PublishToReadStoresAsync(domainEvents, token);
        cancellationToken = cancellationConfiguration.Limit(cancellationToken, CancellationBoundary.BeforeNotifyingSubscribers);
        await PublishToSubscribersOfAllEventsAsync(domainEvents, cancellationToken).ConfigureAwait(false);

        // Update subscriptions AFTER read stores have been updated
        await PublishToSynchronousSubscribersAsync(domainEvents, cancellationToken).ConfigureAwait(false);

        await PublishToAsynchronousSubscribersAsync(domainEvents, cancellationToken).ConfigureAwait(false);

        await PublishToSagasAsync(domainEvents, cancellationToken);
    }

    private async Task PublishToReadStoresAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        await dispatchToReadStores.DispatchAsync(
                domainEvents,
                cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task PublishToSubscribersOfAllEventsAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        var handle = _subscribeSynchronousToAlls
            .Select(s => s.HandleAsync(domainEvents, cancellationToken));
        await Task.WhenAll(handle).ConfigureAwait(false);
    }

    private async Task PublishToSynchronousSubscribersAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        await dispatchToEventSubscribers.DispatchToSynchronousSubscribersAsync(domainEvents, cancellationToken).ConfigureAwait(false);
    }

    private async Task PublishToAsynchronousSubscribersAsync(
        IEnumerable<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        if (eventFlowConfiguration.IsAsynchronousSubscribersEnabled)
        {
            await Task.WhenAll(domainEvents.Select(
                    d => jobScheduler.ScheduleNowAsync(
                        DispatchToAsynchronousEventSubscribersJob.Create(d, serviceProvider), cancellationToken)))
                .ConfigureAwait(false);
        }
    }

    private async Task PublishToSagasAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        await dispatchToSagas.ProcessAsync(domainEvents, cancellationToken).ConfigureAwait(false);
    }
}