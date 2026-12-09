using EventFlow;
using EventFlow.Aggregates.ExecutionResults;
using EventFlow.Commands;
using EventFlow.Core;
using System.Threading.Channels;

namespace MyTelegram.Services.Services;

public class QueuedCommandExecutor<TAggregate, TIdentity, TExecutionResult>(ICommandBus commandBus, ILogger<QueuedCommandExecutor<TAggregate, TIdentity, TExecutionResult>> logger)
    : IQueuedCommandExecutor<TAggregate, TIdentity, TExecutionResult>
    where TAggregate : IAggregateRoot<TIdentity>
    where TIdentity : IIdentity
    where TExecutionResult : IExecutionResult
{
    private const int ShardCount = 16;
    private readonly Channel<ICommand<TAggregate, TIdentity, TExecutionResult>>[] _shards =
        Enumerable.Range(0, ShardCount)
            .Select(_ => Channel.CreateUnbounded<ICommand<TAggregate, TIdentity, TExecutionResult>>())
            .ToArray();

    public Task ProcessCommandAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.WhenAll(_shards.Select(shard => ProcessShardAsync(shard, cancellationToken)));
    }

    private async Task ProcessShardAsync(
        Channel<ICommand<TAggregate, TIdentity, TExecutionResult>> shard,
        CancellationToken cancellationToken)
    {
        try
        {
            while (await shard.Reader
                       .WaitToReadAsync(cancellationToken)
                       .ConfigureAwait(false))
            {
                while (shard.Reader.TryRead(out var command))
                {
                    try
                    {
                        await commandBus.PublishAsync(
                            command,
                            cancellationToken).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException)
                        when (cancellationToken.IsCancellationRequested)
                    {
                        // Normal shutdown.
                        return;
                    }
                    catch (Exception ex)
                    {
                        var requestInfo = (command as IHasRequestInfo)?.RequestInfo;
                        logger.QueuedCommandFailed(ex, command.GetType().Name, command.AggregateId.Value,
                            requestInfo?.UserId ?? 0, requestInfo?.ReqMsgId ?? 0);
                    }
                }
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    public void Enqueue(
        ICommand<TAggregate, TIdentity, TExecutionResult> command)
    {
        var shardIndex = (uint)StringComparer.Ordinal.GetHashCode(command.AggregateId.Value) % ShardCount;
        _shards[shardIndex].Writer.TryWrite(command);
    }
}