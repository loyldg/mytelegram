using EventFlow.Aggregates.ExecutionResults;
using EventFlow.Core;
using EventFlow.EventStores;
using MyTelegram.Domain.Aggregates.RpcResult;
using MyTelegram.Domain.Aggregates.Temp;
using MyTelegram.Domain.Aggregates.Updates;

namespace MyTelegram.Messenger.CommandServer.Services;

/// <summary>
/// Lightweight resilience strategy for <see cref="IAggregateStore"/>:
/// 1) Logs non-concurrency storage commit failures for observability.
/// 2) When post-commit event publishing fails, attempts to persist the committed domain events into
///    <see cref="IUpdateOutboxStore"/> so downstream QueryServer consumers still receive them and
///    upstream callers do not mistakenly roll back already-committed state.
/// </summary>
public sealed class MyAggregateStoreResilienceStrategy(
    IUpdateOutboxStore updateOutboxStore,
    IDomainEventMessageFactory domainEventMessageFactory,
    ILogger<MyAggregateStoreResilienceStrategy> logger) : IAggregateStoreResilienceStrategy
{
    public Task BeforeAggregateUpdate<TAggregate, TIdentity, TExecutionResult>(
        TIdentity id, CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult => Task.CompletedTask;

    public Task BeforeCommitAsync<TAggregate, TIdentity, TExecutionResult>(
        TAggregate aggregate, TExecutionResult executionResult, CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult => Task.CompletedTask;

    public Task<(bool, IAggregateUpdateResult<TExecutionResult>)> HandleCommitFailedAsync<TAggregate, TIdentity, TExecutionResult>(
        TAggregate aggregate, TExecutionResult executionResult, Exception exception, CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult
    {
        logger.AggregateCommitFailed(exception, typeof(TAggregate).Name, aggregate.Id.Value, aggregate.Version);
        return Task.FromResult<(bool, IAggregateUpdateResult<TExecutionResult>)>((false, null!));
    }

    public Task CommitSucceededAsync<TAggregate, TIdentity, TExecutionResult>(
        TAggregate aggregate, TExecutionResult executionResult, CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult => Task.CompletedTask;

    public Task EventPublishSkippedAsync<TAggregate, TIdentity, TExecutionResult>(
        TIdentity id, TExecutionResult executionResult, IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult => Task.CompletedTask;

    public Task BeforeEventPublishAsync<TAggregate, TIdentity, TExecutionResult>(
        TIdentity id, TExecutionResult executionResult, IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult => Task.CompletedTask;

    public async Task<bool> HandleEventPublishFailedAsync<TAggregate, TIdentity, TExecutionResult>(
        TIdentity id, TExecutionResult executionResult, IReadOnlyCollection<IDomainEvent> domainEvents,
        Exception exception, CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult
    {
        logger.PostCommitEventPublishFailed(exception, typeof(TAggregate).Name, id.Value, domainEvents.Count);

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var records = new List<UpdateOutboxRecord>(domainEvents.Count);
        foreach (var domainEvent in domainEvents)
        {
            if (domainEvent.AggregateType == typeof(RpcResultAggregate) ||
                domainEvent.AggregateType == typeof(UpdatesAggregate) ||
                domainEvent.AggregateType == typeof(TempAggregate))
            {
                continue;
            }

            var message = domainEventMessageFactory.CreateDomainEventMessage(domainEvent);
            var ownerPeerId = DomainEventsDataProcessor.ResolveOutboxOwnerPeerId(domainEvent);
            records.Add(new UpdateOutboxRecord(message.EventId, message, now, OwnerPeerId: ownerPeerId));
        }

        if (records.Count == 0)
        {
            return true;
        }

        try
        {
            await updateOutboxStore.AddAsync(records, CancellationToken.None).ConfigureAwait(false);
            logger.CommittedEventsPersistedToOutbox(records.Count, typeof(TAggregate).Name, id.Value);
            return true;
        }
        catch (Exception fallbackEx)
        {
            logger.FallbackOutboxPersistFailed(fallbackEx, typeof(TAggregate).Name, id.Value);
            return false;
        }
    }

    public Task EventPublishSucceededAsync<TAggregate, TIdentity, TExecutionResult>(
        TIdentity id, TExecutionResult executionResult, IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TExecutionResult : IExecutionResult => Task.CompletedTask;
}
