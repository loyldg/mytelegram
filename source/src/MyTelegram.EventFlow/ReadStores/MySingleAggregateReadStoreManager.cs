using EventFlow.ReadStores;

namespace MyTelegram.EventFlow.ReadStores;

/// <summary>
/// Extends EventFlow's <see cref="SingleAggregateReadStoreManager{TAggregate,TIdentity,TReadModelStore,TReadModel}"/>
/// so aggregates marked with <see cref="ISkipAggregateEvents"/> (backed by <see cref="NullEventPersistence"/>)
/// fall back to applying the incoming domain event batch when the event store has no persisted history.
/// </summary>
public class MySingleAggregateReadStoreManager<TAggregate, TIdentity, TReadModelStore, TReadModel>(
    ILogger<SingleAggregateReadStoreManager<TAggregate, TIdentity, TReadModelStore, TReadModel>> logger,
    IServiceProvider serviceProvider,
    TReadModelStore readModelStore,
    IReadModelDomainEventApplier readModelDomainEventApplier,
    IReadModelFactory<TReadModel> readModelFactory,
    IEventStore eventStore)
    : SingleAggregateReadStoreManager<TAggregate, TIdentity, TReadModelStore, TReadModel>(
        logger,
        serviceProvider,
        readModelStore,
        readModelDomainEventApplier,
        readModelFactory,
        eventStore)
    where TAggregate : IAggregateRoot<TIdentity>
    where TIdentity : IIdentity
    where TReadModelStore : IReadModelStore<TReadModel>
    where TReadModel : class, IReadModel
{
    protected override async Task<ReadModelUpdateResult<TReadModel>> UpdateAsync(
        IReadModelContext readModelContext,
        IReadOnlyCollection<IDomainEvent> domainEvents,
        ReadModelEnvelope<TReadModel> readModelEnvelope,
        CancellationToken cancellationToken)
    {
        if (domainEvents.Count > 0 &&
            typeof(ISkipAggregateEvents).IsAssignableFrom(typeof(TAggregate)) &&
            readModelEnvelope.Version.HasValue)
        {
            var expectedVersion = domainEvents.Min(d => d.AggregateSequenceNumber) - 1;
            var envelopeVersion = readModelEnvelope.Version.Value;
            if (expectedVersion > envelopeVersion)
            {
                var readModel = readModelEnvelope.ReadModel
                                ?? await ReadModelFactory
                                    .CreateAsync(readModelEnvelope.ReadModelId, cancellationToken)
                                    .ConfigureAwait(false);

                await ReadModelDomainEventApplier
                    .UpdateReadModelAsync(readModel, domainEvents, readModelContext, cancellationToken)
                    .ConfigureAwait(false);

                var readModelVersion = Math.Max(
                    domainEvents.Max(e => e.AggregateSequenceNumber),
                    envelopeVersion);

                return readModelEnvelope.AsModifedResult(readModel, readModelVersion);
            }
        }

        return await base.UpdateAsync(
                readModelContext,
                domainEvents,
                readModelEnvelope,
                cancellationToken)
            .ConfigureAwait(false);
    }
}
