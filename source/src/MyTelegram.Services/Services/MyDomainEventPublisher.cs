using EventFlow.Configuration;
using EventFlow.Configuration.Cancellation;
using EventFlow.Core;
using EventFlow.Jobs;
using EventFlow.ReadStores;
using EventFlow.Subscribers;

namespace MyTelegram.Services.Services;

public class MyDomainEventPublisher(
    IDispatchToEventSubscribers dispatchToEventSubscribers,
    IJobScheduler jobScheduler,
    IServiceProvider serviceProvider,
    IEventFlowConfiguration eventFlowConfiguration,
    IEnumerable<ISubscribeSynchronousToAll> subscribeSynchronousToAlls,
    ICancellationConfiguration cancellationConfiguration,
    IShardedMessageQueueProcessor<WrappedReadModelDomainEvent> readModelShardedMessageQueueProcessor,
    IShardedMessageQueueProcessor<WrappedSagaDomainEvent> sagaShardedMessageQueueProcessor) : IDomainEventPublisher
{
    private const int ReadModelLockStripeCount = 128;
    private readonly IReadOnlyCollection<ISubscribeSynchronousToAll> _subscribeSynchronousToAlls = subscribeSynchronousToAlls.ToList();
    private readonly SemaphoreSlim[] _readModelStripeLocks = Enumerable.Range(0, ReadModelLockStripeCount)
        .Select(_ => new SemaphoreSlim(1, 1))
        .ToArray();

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
        var dispatchToReadStores = serviceProvider.GetService(typeof(IDispatchToReadStores)) as IDispatchToReadStores;
        if (dispatchToReadStores != null)
        {
            await UpdateReadStoresSynchronouslyAsync(dispatchToReadStores, domainEvents, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            foreach (var domainEvent in domainEvents)
            {
                readModelShardedMessageQueueProcessor.Enqueue(new WrappedReadModelDomainEvent(domainEvent), domainEvent.GetIdentity().Value);
            }
        }

        cancellationToken = cancellationConfiguration.Limit(cancellationToken, CancellationBoundary.BeforeNotifyingSubscribers);
        await PublishToSubscribersOfAllEventsAsync(domainEvents, cancellationToken).ConfigureAwait(false);

        // Update subscriptions AFTER read stores have been updated
        await PublishToSynchronousSubscribersAsync(domainEvents, cancellationToken).ConfigureAwait(false);

        await PublishToAsynchronousSubscribersAsync(domainEvents, cancellationToken).ConfigureAwait(false);

        foreach (var domainEvent in domainEvents)
        {
            sagaShardedMessageQueueProcessor.Enqueue(new WrappedSagaDomainEvent(domainEvent), GetSagaShardKey(domainEvent));
        }
    }

    private async Task UpdateReadStoresSynchronouslyAsync(
        IDispatchToReadStores dispatchToReadStores,
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        if (domainEvents.Count == 0)
        {
            return;
        }

        // Group by aggregate identity and serialize each stripe so ReadModels are committed
        // in aggregate order before QueryServer or downstream subscribers read them.
        foreach (var group in domainEvents.GroupBy(e => e.GetIdentity().Value))
        {
            var stripe = (uint)StringComparer.Ordinal.GetHashCode(group.Key) % ReadModelLockStripeCount;
            var stripeLock = _readModelStripeLocks[stripe];
            await stripeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await dispatchToReadStores.DispatchAsync(group.ToList(), cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                stripeLock.Release();
            }
        }
    }

    private static string GetSagaShardKey(IDomainEvent domainEvent)
    {
        // Route all fan-out events belonging to the same Saga instance (located by RequestId) onto one shard.
        if (domainEvent.GetAggregateEvent() is IHasRequestInfo { RequestInfo.RequestId: var requestId } &&
            requestId != Guid.Empty)
        {
            return requestId.ToString("N");
        }

        return domainEvent.GetIdentity().Value;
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
}