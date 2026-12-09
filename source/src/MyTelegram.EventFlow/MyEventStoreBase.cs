namespace MyTelegram.EventFlow;

public class MyEventStoreBase(
    ILogger<MyEventStoreBase> logger,
    IAggregateFactory aggregateFactory,
    IEventJsonSerializer eventJsonSerializer,
    IEventUpgradeManager eventUpgradeManager,
    IEnumerable<IMetadataProvider> metadataProviders,
    IEventPersistence eventPersistence,
    ISnapshotStore snapshotStore,
    IInMemoryEventPersistence inMemoryEventPersistence,
    INullEventPersistence nullEventPersistence)
    : IEventStore
{
    private readonly IReadOnlyCollection<IMetadataProvider> _metadataProviders = metadataProviders.ToList();

    public virtual async Task<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>> StoreAsync<TAggregate, TIdentity>(
        TIdentity id,
        IReadOnlyCollection<IUncommittedEvent>? uncommittedDomainEvents,
        ISourceId sourceId,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
    {
        if (id == null)
        {
            throw new ArgumentNullException(nameof(id));
        }

        if (sourceId.IsNone())
        {
            throw new ArgumentNullException(nameof(sourceId));
        }

        if (uncommittedDomainEvents == null || uncommittedDomainEvents.Count == 0)
        {
            return Array.Empty<IDomainEvent<TAggregate, TIdentity>>();
        }

        var aggregateType = typeof(TAggregate);
        logger.StoringAggregateEvents(uncommittedDomainEvents.Count, aggregateType.PrettyPrint(), id);

        var persistence = GetEventPersistence<TAggregate>();
        if (persistence is IInMemoryEventPersistence myInMemoryEventPersistence)
        {
            return myInMemoryEventPersistence.CommitEvents<TAggregate, TIdentity>(id, uncommittedDomainEvents);
        }

        var isEphemeralPersistence = persistence is INullEventPersistence;
        var batchId = Guid.NewGuid().ToString();
        var storeMetadata = new[]
        {
            new KeyValuePair<string, string>(MetadataKeys.BatchId, batchId),
            new KeyValuePair<string, string>(MetadataKeys.SourceId, sourceId.Value)
        };
        var serializedEvents = uncommittedDomainEvents
            .Select(e =>
            {
                var md = _metadataProviders
                    .SelectMany(p => p.ProvideMetadata<TAggregate, TIdentity>(id, e.AggregateEvent, e.Metadata))
                    .Concat(e.Metadata)
                    .Concat(storeMetadata);
                if (isEphemeralPersistence)
                {
                    // Aggregates backed by NullEventPersistence do not persist event streams, so (id, version) can repeat.
                    md = md
                        .Where(kv => kv.Key != MetadataKeys.EventId)
                        .Append(new KeyValuePair<string, string>(MetadataKeys.EventId, global::EventFlow.Aggregates.EventId.New.Value));
                }

                return eventJsonSerializer.Serialize(e.AggregateEvent, md);
            })
            .ToList();

        var committedDomainEvents = await persistence.CommitEventsAsync(
                id,
                serializedEvents,
                cancellationToken)
     ;

        var domainEvents = committedDomainEvents
            .Select(e => eventJsonSerializer.Deserialize<TAggregate, TIdentity>(id, e))
            .ToList();

        return domainEvents;
    }

    public async Task<AllEventsPage> LoadAllEventsAsync(
        GlobalPosition globalPosition,
        int pageSize,
        IEventUpgradeContext eventUpgradeContext,
        CancellationToken cancellationToken)
    {
        if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize));

        var allCommittedEventsPage = await eventPersistence.LoadAllCommittedEvents(
                globalPosition,
                pageSize,
                cancellationToken)
            .ConfigureAwait(false);
        var domainEvents = (IReadOnlyCollection<IDomainEvent>)allCommittedEventsPage.CommittedDomainEvents
            .Select(e => eventJsonSerializer.Deserialize(e))
            .ToList();
        //IAsyncEnumerable<IDomainEvent> a=new 

        // TODO: Pass a real IAsyncEnumerable instead
        domainEvents = await eventUpgradeManager.UpgradeAsync(
            domainEvents.ToAsyncEnumerable(),
            eventUpgradeContext,
            cancellationToken).ToArrayAsync(cancellationToken);

        return new AllEventsPage(allCommittedEventsPage.NextGlobalPosition, domainEvents);
    }

    public Task<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>> LoadEventsAsync<TAggregate, TIdentity>(
        TIdentity id,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
    {
        return LoadEventsAsync<TAggregate, TIdentity>(
            id,
            1,
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>> LoadEventsAsync<TAggregate, TIdentity>(
        TIdentity id,
        int fromEventSequenceNumber,
        int toEventSequenceNumber,
        CancellationToken cancellationToken) where TAggregate : IAggregateRoot<TIdentity> where TIdentity : IIdentity
    {
        if (fromEventSequenceNumber < 1) throw new ArgumentOutOfRangeException(nameof(fromEventSequenceNumber), "Event sequence numbers start at 1");
        if (toEventSequenceNumber <= fromEventSequenceNumber) throw new ArgumentOutOfRangeException(nameof(toEventSequenceNumber), "Event sequence numbers end at start");

        var persistence = GetEventPersistence<TAggregate>();
        if (persistence is IInMemoryEventPersistence myInMemoryEventPersistence)
        {
            var events =
                await myInMemoryEventPersistence.LoadEventsAsync<TAggregate, TIdentity>(
                    id,
                    fromEventSequenceNumber,
                    cancellationToken);


            if (events.Count == 0)
                return events;


            return await eventUpgradeManager
                .UpgradeAsync(
                    events.ToAsyncEnumerable(),
                    cancellationToken)
                .ToArrayAsync(cancellationToken);
        }


        var committedDomainEvents = await eventPersistence.LoadCommittedEventsAsync(
                id,
                fromEventSequenceNumber,
                toEventSequenceNumber,
                cancellationToken)
            .ConfigureAwait(false);

        return await MapToDomainEvents<TAggregate, TIdentity>(id, cancellationToken, committedDomainEvents);
    }

    private async Task<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>> MapToDomainEvents<TAggregate, TIdentity>(TIdentity id, CancellationToken cancellationToken,
        IReadOnlyCollection<ICommittedDomainEvent> committedDomainEvents) where TAggregate : IAggregateRoot<TIdentity> where TIdentity : IIdentity
    {
        var domainEvents = (IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>)committedDomainEvents
            .Select(e => eventJsonSerializer.Deserialize<TAggregate, TIdentity>(id, e))
            .ToList();

        if (!domainEvents.Any())
        {
            return domainEvents;
        }

        // TODO: Pass a real IAsyncEnumerable instead
        domainEvents = await eventUpgradeManager.UpgradeAsync(
            domainEvents.ToAsyncEnumerable(),
            cancellationToken).ToArrayAsync(cancellationToken);

        return domainEvents;
    }

    public virtual async Task<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>> LoadEventsAsync<TAggregate, TIdentity>(
        TIdentity id,
        int fromEventSequenceNumber,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
    {
        if (fromEventSequenceNumber < 1) throw new ArgumentOutOfRangeException(nameof(fromEventSequenceNumber), "Event sequence numbers start at 1");

        var persistence = GetEventPersistence<TAggregate>();
        if (persistence is IInMemoryEventPersistence myInMemoryEventPersistence)
        {
            var events =
                await myInMemoryEventPersistence.LoadEventsAsync<TAggregate, TIdentity>(
                    id,
                    fromEventSequenceNumber,
                    cancellationToken);


            if (events.Count == 0)
                return events;


            return await eventUpgradeManager
                .UpgradeAsync(
                    events.ToAsyncEnumerable(),
                    cancellationToken)
                .ToArrayAsync(cancellationToken);
        }


        var committedDomainEvents = await GetEventPersistence<TAggregate>().LoadCommittedEventsAsync(
                id,
                fromEventSequenceNumber,
                cancellationToken)
            .ConfigureAwait(false);
        var domainEvents = (IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>)committedDomainEvents
            .Select(e => eventJsonSerializer.Deserialize<TAggregate, TIdentity>(id, e))
            .ToArray();

        if (domainEvents.Count == 0)
        {
            return domainEvents;
        }

        // TODO: Pass a real IAsyncEnumerable instead
        domainEvents = await eventUpgradeManager.UpgradeAsync(
            domainEvents.ToAsyncEnumerable(),
            cancellationToken).ToArrayAsync(cancellationToken);

        return domainEvents;
    }

    public virtual async Task<TAggregate> LoadAggregateAsync<TAggregate, TIdentity>(
        TIdentity id,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
    {
        var aggregate = await aggregateFactory.CreateNewAggregateAsync<TAggregate, TIdentity>(id);
        await aggregate.LoadAsync(this, snapshotStore, cancellationToken);
        return aggregate;
    }

    public Task DeleteAggregateAsync<TAggregate, TIdentity>(
        TIdentity id,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
    {
        return GetEventPersistence<TAggregate>().DeleteEventsAsync(
            id,
            cancellationToken);
    }

    private IEventPersistence GetEventPersistence<TAggregate>()
    {
        if (typeof(ISkipAggregateEvents).IsAssignableFrom(typeof(TAggregate)))
        {
            return nullEventPersistence;
        }

        if (typeof(IDurableSaga).IsAssignableFrom(typeof(TAggregate)))
        {
            return eventPersistence;
        }

        if (typeof(IInMemoryAggregate).IsAssignableFrom(typeof(TAggregate)))
        {
            return inMemoryEventPersistence;
        }

        return eventPersistence;
    }
}