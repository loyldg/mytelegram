using EventFlow.Aggregates.ExecutionResults;
using EventFlow.Commands;
using EventFlow.Exceptions;

namespace MyTelegram.EventFlow;

public abstract class MyInMemoryAggregateSaga<TSaga, TIdentity, TLocator>(TIdentity id, IEventStore eventStore)
    : AggregateSaga<TSaga, TIdentity, TLocator>(id), IInMemoryAggregate, ISagaErrorHandler<TSaga>, IPeekableSaga
    where TSaga : AggregateSaga<TSaga, TIdentity, TLocator>
    where TIdentity : ISagaId
    where TLocator : ISagaLocator
{
    private readonly List<string> _pendingCommandTypes = [];

    protected new void Publish<TCommandAggregate, TCommandAggregateIdentity, TExecutionResult>(
        ICommand<TCommandAggregate, TCommandAggregateIdentity, TExecutionResult> command)
        where TCommandAggregate : IAggregateRoot<TCommandAggregateIdentity>
        where TCommandAggregateIdentity : IIdentity
        where TExecutionResult : IExecutionResult
    {
        _pendingCommandTypes.Add(command.GetType().Name);
        base.Publish(command);
    }

    public IReadOnlyList<string> PeekPendingCommandTypes()
    {
        return _pendingCommandTypes.ToList();
    }

    public override async Task PublishAsync(global::EventFlow.ICommandBus commandBus, CancellationToken cancellationToken)
    {
        _pendingCommandTypes.Clear();
        await base.PublishAsync(commandBus, cancellationToken).ConfigureAwait(false);
    }

    public virtual Task<bool> HandleAsync(ISagaId sagaId,
        SagaDetails sagaDetails,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Never mark an active saga as completed on a transient concurrency conflict;
        // abandoned sagas are cleaned up by the in-memory stream expiration sweep.
        if (exception is OptimisticConcurrencyException)
        {
            return Task.FromResult(false);
        }

        return Task.FromResult(false);
    }

    /// <summary>
    /// Mark the saga as completed and remove this saga from memory
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    protected virtual Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        Complete();
        // Aggregate emit events will not be completed immediately,so delay 3000ms to remove it from memory
        Task.Delay(TimeSpan.FromMilliseconds(3000), cancellationToken).ContinueWith(_ =>
                eventStore.DeleteAggregateAsync<TSaga, TIdentity>(Id, cancellationToken),
            cancellationToken);
        return Task.CompletedTask;
    }
}
