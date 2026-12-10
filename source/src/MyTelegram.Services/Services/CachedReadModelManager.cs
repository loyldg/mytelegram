using System.Reflection;
using EventFlow.Extensions;
using EventFlow.ReadStores;

namespace MyTelegram.Services.Services;

public abstract class CachedReadModelManager<TReadModelInterface, TReadModel, TKey>(
    IReadModelDomainEventApplier readModelDomainEventApplier,
    IServiceProvider serviceProvider,
    IReadModelCacheHelper<TReadModelInterface, TKey> readModelCacheHelper) : ICachedReadModelManager

    where TReadModel : class, IReadModel
    where TReadModelInterface : IReadModel
{
    private static readonly Type StaticReadModelType = typeof(TReadModel);
    private static readonly HashSet<Type> AggregateEventTypes;
    private const int UpdateLockStripeCount = 64;

    // The cached read models are shared instances: events of one read model can be applied by several queues at the
    // same time (for example admin changes of one channel sent by different users). Updates of one read model are
    // serialized, the read models replace their collections instead of changing them so readers see a consistent list.
    private static readonly SemaphoreSlim[] UpdateLocks = Enumerable.Range(0, UpdateLockStripeCount)
        .Select(_ => new SemaphoreSlim(1, 1))
        .ToArray();

    static CachedReadModelManager()
    {
        var iAmReadModelForInterfaceTypes = StaticReadModelType
            .GetTypeInfo()
            .GetInterfaces()
            .Where(IsReadModelFor)
            .ToList();
        if (iAmReadModelForInterfaceTypes.Count == 0)
        {
            throw new ArgumentException(
                $"Read model type '{StaticReadModelType.PrettyPrint()}' does not implement any '{typeof(IAmReadModelFor<,,>).PrettyPrint()}'");
        }

        AggregateEventTypes = [.. iAmReadModelForInterfaceTypes.Select(i => i.GetTypeInfo().GetGenericArguments()[2])];
        if (AggregateEventTypes.Count != iAmReadModelForInterfaceTypes.Count)
        {
            throw new ArgumentException(
                $"Read model type '{StaticReadModelType.PrettyPrint()}' implements ambiguous '{typeof(IAmReadModelFor<,,>).PrettyPrint()}' interfaces");
        }
    }

    private static bool IsReadModelFor(Type i)
    {
        if (!i.GetTypeInfo().IsGenericType)
        {
            return false;
        }

        var typeDefinition = i.GetGenericTypeDefinition();
        return typeDefinition == typeof(IAmReadModelFor<,,>);
    }

    public async Task ApplyUpdatesAsync(IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        var relevantDomainEvents = domainEvents
            .Where(e => AggregateEventTypes.Contains(e.EventType))
            .ToList();

        if (relevantDomainEvents.Count == 0)
        {
            return;
        }

        foreach (var domainEvent in relevantDomainEvents)
        {
            var readModelIds = GetReadModelIds(domainEvent);

            foreach (var readModelId in readModelIds)
            {
                if (!readModelCacheHelper.TryGetReadModelById(readModelId, out _))
                {
                    continue;
                }

                var updateLock = UpdateLocks[(uint)StringComparer.Ordinal.GetHashCode(readModelId) % UpdateLockStripeCount];
                await updateLock.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    // Read again under the lock: the entry may have been replaced or removed meanwhile
                    if (!readModelCacheHelper.TryGetReadModelById(readModelId, out var readModel) || readModel == null)
                    {
                        continue;
                    }

                    var readModelContext = new ReadModelContext(serviceProvider, readModelId, false);
                    await readModelDomainEventApplier.UpdateReadModelAsync(readModel, [domainEvent], readModelContext,
                        cancellationToken).ConfigureAwait(false);
                    if (readModelContext.IsMarkedForDeletion)
                    {
                        readModelCacheHelper.Remove(readModelId);
                    }
                }
                finally
                {
                    updateLock.Release();
                }
            }
        }
    }

    protected abstract IEnumerable<string> GetReadModelIds(IDomainEvent domainEvent);
}