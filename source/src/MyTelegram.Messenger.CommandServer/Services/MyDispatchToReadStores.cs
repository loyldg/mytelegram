using System.Collections.Concurrent;
using EventFlow.ReadStores;

namespace MyTelegram.Messenger.CommandServer.Services;

/// <summary>
/// Dispatches committed events only to the read store managers whose read model handles one of the event types
/// (<see cref="IAmReadModelFor{TAggregate,TIdentity,TEvent}"/>), instead of calling every registered manager
/// (more than a hundred) for each commit.
/// </summary>
public class MyDispatchToReadStores(
    IEnumerable<IReadStoreManager> readStoreManagers,
    IDispatchToReadStoresResilienceStrategy dispatchToReadStoresResilienceStrategy)
    : IDispatchToReadStores
{
    private readonly IReadStoreManager[] _readStoreManagers = readStoreManagers.ToArray();
    private readonly ConcurrentDictionary<Type, IReadStoreManager[]> _managersByEventType = new();
    private IReadOnlyDictionary<Type, HashSet<Type>>? _eventTypesByManagerReadModel;

    public async Task DispatchAsync(
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        if (domainEvents.Count == 0)
        {
            return;
        }

        var managers = GetManagers(domainEvents);
        if (managers.Count == 0)
        {
            return;
        }

        if (managers.Count == 1)
        {
            await UpdateAsync(managers[0], domainEvents, cancellationToken).ConfigureAwait(false);
            return;
        }

        var tasks = new Task[managers.Count];
        for (var i = 0; i < managers.Count; i++)
        {
            tasks[i] = UpdateAsync(managers[i], domainEvents, cancellationToken);
        }

        await Task.WhenAll(tasks).ConfigureAwait(false);
    }

    private async Task UpdateAsync(IReadStoreManager rsm,
        IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        await dispatchToReadStoresResilienceStrategy.BeforeUpdateAsync(
                rsm,
                domainEvents,
                cancellationToken)
            .ConfigureAwait(false);
        try
        {
            await rsm.UpdateReadStoresAsync(domainEvents, cancellationToken).ConfigureAwait(false);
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
    }

    private IReadOnlyList<IReadStoreManager> GetManagers(IReadOnlyCollection<IDomainEvent> domainEvents)
    {
        IReadStoreManager[]? single = null;
        List<IReadStoreManager>? combined = null;
        foreach (var domainEvent in domainEvents)
        {
            var managers = _managersByEventType.GetOrAdd(domainEvent.EventType, CreateManagersForEventType);
            if (managers.Length == 0)
            {
                continue;
            }

            if (single == null)
            {
                single = managers;
                continue;
            }

            if (ReferenceEquals(single, managers))
            {
                continue;
            }

            combined ??= [.. single];
            foreach (var manager in managers)
            {
                if (!combined.Contains(manager))
                {
                    combined.Add(manager);
                }
            }
        }

        return combined ?? (IReadOnlyList<IReadStoreManager>?)single ?? [];
    }

    private IReadStoreManager[] CreateManagersForEventType(Type eventType)
    {
        var eventTypesByReadModel = _eventTypesByManagerReadModel ??= BuildEventTypesByReadModel();

        // Keeps the registration order. A manager whose read model declares no IAmReadModelFor handles events in
        // its own way and always receives every event (as before).
        return _readStoreManagers
            .Where(m => !eventTypesByReadModel.TryGetValue(m.ReadModelType, out var eventTypes) ||
                        eventTypes.Count == 0 ||
                        eventTypes.Contains(eventType))
            .ToArray();
    }

    private IReadOnlyDictionary<Type, HashSet<Type>> BuildEventTypesByReadModel()
    {
        var result = new Dictionary<Type, HashSet<Type>>();
        foreach (var manager in _readStoreManagers)
        {
            var readModelType = manager.ReadModelType;
            if (result.ContainsKey(readModelType))
            {
                continue;
            }

            result[readModelType] = readModelType
                .GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IAmReadModelFor<,,>))
                .Select(i => i.GetGenericArguments()[2])
                .ToHashSet();
        }

        return result;
    }
}
