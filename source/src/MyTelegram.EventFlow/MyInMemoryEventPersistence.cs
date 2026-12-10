using EventFlow.Exceptions;
using System.Collections.Concurrent;

namespace MyTelegram.EventFlow;

public sealed class MyInMemoryEventPersistence : IInMemoryEventPersistence
{
    private readonly ConcurrentDictionary<string, EventStream> _eventStore = new();
    private readonly ILogger<MyInMemoryEventPersistence> _logger;
    private readonly IEventDefinitionService _eventDefinitionService;
    private readonly IDomainEventFactory _domainEventFactory;
    private long _globalSequenceNumber;
    private long _commitCounter;
    private const int StreamExpirationSeconds = 600;
    private const int CleanupCommitInterval = 1024;

    public MyInMemoryEventPersistence(ILogger<MyInMemoryEventPersistence> logger,
        IEventDefinitionService eventDefinitionService,
        IDomainEventFactory domainEventFactory)
    {
        _logger = logger;
        _eventDefinitionService = eventDefinitionService;
        _domainEventFactory = domainEventFactory;

#if DEBUG
        _ = Task.Run(async () =>
        {
            while (true)
            {
                if (_eventStore.Count > 0 && _logger.IsEnabled(LogLevel.Debug))
                {
                    var first = _eventStore.FirstOrDefault();
                    _logger.InMemoryEventStoreStatistics(_eventStore.Count, first.Key, first.Value?.ExpiresAt ?? 0,
                        first.Value?.Version ?? 0, first.Value?.Events.Count ?? 0);
                }

                await Task.Delay(3000);
            }
        });
#endif
    }

    public Task<AllCommittedEventsPage> LoadAllCommittedEvents(
        GlobalPosition globalPosition,
        int pageSize,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
        //var startPosition = globalPosition.IsStart
        //    ? 0
        //    : long.Parse(globalPosition.Value);

        //var result = new List<ICommittedDomainEvent>(pageSize);

        //long nextPosition = startPosition;

        //foreach (var stream in _eventStore.Values)
        //{
        //    var events = stream.Events;

        //    var count = events.Count;

        //    for (var i = 0; i < count; i++)
        //    {
        //        var e = events[i];

        //        if (e.GlobalSequenceNumber < startPosition)
        //            continue;

        //        result.Add(e);

        //        if (result.Count >= pageSize)
        //            break;
        //    }

        //    if (result.Count >= pageSize)
        //        break;
        //}

        //if (result.Count > 0)
        //{
        //    var last = result[^1];

        //    nextPosition = last.GlobalSequenceNumber + 1;
        //}

        //return Task.FromResult(
        //    new AllCommittedEventsPage(
        //        new GlobalPosition(nextPosition.ToString()),
        //        result));
    }

    public Task<IReadOnlyCollection<ICommittedDomainEvent>> CommitEventsAsync(
        IIdentity id,
        IReadOnlyCollection<SerializedEvent> serializedEvents,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<IReadOnlyCollection<ICommittedDomainEvent>> LoadCommittedEventsAsync(
        IIdentity id,
        int fromEventSequenceNumber,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
        //if (!_eventStore.TryGetValue(id.Value, out var stream))
        //{
        //    return Task.FromResult<IReadOnlyCollection<ICommittedDomainEvent>>(
        //        Array.Empty<ICommittedDomainEvent>());
        //}

        //var events = stream.Events;

        //if (fromEventSequenceNumber <= 1)
        //{
        //    return Task.FromResult<
        //        IReadOnlyCollection<ICommittedDomainEvent>>(events);
        //}

        //var result = new List<ICommittedDomainEvent>(events.Count);
        //var count = events.Count;

        //for (var i = 0; i < count; i++)
        //{
        //    var e = events[i];

        //    if (e.AggregateSequenceNumber >= fromEventSequenceNumber)
        //    {
        //        result.Add(e);
        //    }
        //}

        //return Task.FromResult<
        //    IReadOnlyCollection<ICommittedDomainEvent>>(result);
    }

    public Task<IReadOnlyCollection<ICommittedDomainEvent>> LoadCommittedEventsAsync(IIdentity id, int fromEventSequenceNumber, int toEventSequenceNumber,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task DeleteEventsAsync(
        IIdentity id,
        CancellationToken cancellationToken)
    {
        if (_eventStore.TryRemove(
                id.Value,
                out var stream))
        {
            // A commit holding the removed stream starts over with a new stream
            using (stream.Lock.EnterScope())
            {
                stream.Removed = true;
            }

            _logger.InMemoryAggregateEventsDeleted(id.Value, stream.Events.Count, _eventStore.Count);
        }

        return Task.CompletedTask;
    }

    public IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>> CommitEvents<TAggregate, TIdentity>(TIdentity id,
        IReadOnlyCollection<IUncommittedEvent> events) where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
    {
        // The domain events are created before the stream lock is taken: the lock only guards the version check
        // and the append (it was held during the metadata LINQ and the event factory before).
        var committed =
            new IDomainEvent<TAggregate, TIdentity>[events.Count];

        var index = 0;
        foreach (var e in events)
        {
            // In-memory aggregates/sagas are deleted shortly after completion, so (id, version) is not globally unique.
            var metadata = new Metadata(e.Metadata
                .Where(kv => kv.Key != MetadataKeys.EventName &&
                             kv.Key != MetadataKeys.EventVersion &&
                             kv.Key != MetadataKeys.EventId)
                .Concat([
                    new KeyValuePair<string, string>(MetadataKeys.EventName, e.AggregateEvent.GetType().Name),
                    new KeyValuePair<string, string>(MetadataKeys.EventVersion, "1"),
                    new KeyValuePair<string, string>(MetadataKeys.EventId, global::EventFlow.Aggregates.EventId.New.Value)
                ]));

            committed[index++] = _domainEventFactory.Create<TAggregate, TIdentity>(e.AggregateEvent, metadata, id,
                e.Metadata.AggregateSequenceNumber);
        }

        var firstSequenceNumber = events.First().Metadata.AggregateSequenceNumber;
        var lastSequenceNumber = events.Last().Metadata.AggregateSequenceNumber;
        while (true)
        {
            var stream = _eventStore.GetOrAdd(id.Value, static _ => new EventStream());
            using (stream.Lock.EnterScope())
            {
                if (stream.Removed)
                {
                    // Removed by the expiry cleanup after GetOrAdd returned it: events appended to it would be lost
                    continue;
                }

                if (stream.Version != firstSequenceNumber - 1)
                {
                    throw new OptimisticConcurrencyException(string.Empty);
                }

                stream.Events.AddRange(committed);
                stream.Version = lastSequenceNumber;
                stream.ExpiresAt = (int)DateTimeOffset.UtcNow.AddSeconds(StreamExpirationSeconds).ToUnixTimeSeconds();
                break;
            }
        }

        if ((Interlocked.Increment(ref _commitCounter) & (CleanupCommitInterval - 1)) == 0)
        {
            RemoveExpiredStreams();
        }

        return committed;
    }

    private void RemoveExpiredStreams()
    {
        var now = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (var kv in _eventStore)
        {
            if (kv.Value.ExpiresAt > now)
            {
                continue;
            }

            // Checked again under the stream lock: a commit running now extends the expiry, and a stream marked as
            // removed is never written again (CommitEvents takes a new stream instead).
            var stream = kv.Value;
            using (stream.Lock.EnterScope())
            {
                if (stream.ExpiresAt <= now && _eventStore.TryRemove(kv))
                {
                    stream.Removed = true;
                }
            }
        }
    }

    public Task<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>> LoadEventsAsync<TAggregate, TIdentity>(
        TIdentity id, int fromEventSequenceNumber,
        CancellationToken cancellationToken) where TAggregate : IAggregateRoot<TIdentity> where TIdentity : IIdentity
    {
        if (!_eventStore.TryGetValue(
                id.Value,
                out var stream))
        {
            return Task.FromResult<
                IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>>(
                Array.Empty<IDomainEvent<TAggregate, TIdentity>>());
        }

        using (stream.Lock.EnterScope())
        {
            var events = stream.Events;

            if (fromEventSequenceNumber <= 1)
            {
                var snapshot = new IDomainEvent<TAggregate, TIdentity>[events.Count];
                for (var i = 0; i < events.Count; i++)
                {
                    snapshot[i] = (IDomainEvent<TAggregate, TIdentity>)events[i];
                }

                return Task.FromResult<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>>(snapshot);
            }

            var result = new List<IDomainEvent<TAggregate, TIdentity>>(events.Count);
            foreach (var e in events)
            {
                if (e.AggregateSequenceNumber >= fromEventSequenceNumber)
                {
                    result.Add((IDomainEvent<TAggregate, TIdentity>)e);
                }
            }

            return Task.FromResult<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>>(result);
        }
    }

    public Task<IReadOnlyCollection<IDomainEvent<TAggregate, TIdentity>>> LoadEventsAsync<TAggregate, TIdentity>(TIdentity id, int fromEventSequenceNumber, int toEventSequenceNumber,
        CancellationToken cancellationToken) where TAggregate : IAggregateRoot<TIdentity> where TIdentity : IIdentity
    {
        throw new NotImplementedException();
    }

    private sealed class EventStream
    {
        //public List<InMemoryCommittedDomainEvent> Events = new(8);
        public List<IDomainEvent> Events = new();
        public int ExpiresAt = (int)DateTimeOffset.UtcNow.AddSeconds(StreamExpirationSeconds).ToUnixTimeSeconds();
        public readonly Lock Lock = new();
        public int Version;
        public bool Removed;
    }

    private sealed class InMemoryCommittedDomainEvent : ICommittedDomainEvent
    {
        public long GlobalSequenceNumber { get; init; }
        public string AggregateName { get; init; } = string.Empty;
        public string AggregateId { get; init; } = string.Empty;
        public string Data { get; init; } = string.Empty;
        public string Metadata { get; init; } = string.Empty;
        public int AggregateSequenceNumber { get; init; }

        public override string ToString()
        {
            return $"{AggregateName} v{AggregateSequenceNumber}";
        }
    }
}