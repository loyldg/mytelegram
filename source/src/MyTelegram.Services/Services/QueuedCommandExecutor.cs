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

    // Commands per shard. The commands are enqueued by domain event handlers of the commands executed here, so
    // Enqueue never waits: a command that does not fit waits as a pending write (in order) and the overflow is logged.
    private const int ShardCapacity = 10_000;
    private static readonly long FullLogIntervalMilliseconds = 10_000;
    private long _waitingWrites;
    private long _lastFullLoggedAt;

    private readonly Channel<ICommand<TAggregate, TIdentity, TExecutionResult>>[] _shards =
        Enumerable.Range(0, ShardCount)
            .Select(_ => Channel.CreateBounded<ICommand<TAggregate, TIdentity, TExecutionResult>>(
                new BoundedChannelOptions(ShardCapacity)
                {
                    SingleReader = true,
                    SingleWriter = false,
                    FullMode = BoundedChannelFullMode.Wait
                }))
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
        var shard = _shards[shardIndex];
        if (shard.Writer.TryWrite(command))
        {
            return;
        }

        var waiting = Interlocked.Increment(ref _waitingWrites);
        var now = Environment.TickCount64;
        var lastLoggedAt = Interlocked.Read(ref _lastFullLoggedAt);
        if ((lastLoggedAt == 0 || now - lastLoggedAt >= FullLogIntervalMilliseconds) &&
            Interlocked.CompareExchange(ref _lastFullLoggedAt, now, lastLoggedAt) == lastLoggedAt)
        {
            logger.QueuedCommandShardFull(typeof(TAggregate).Name, ShardCapacity, waiting);
        }

        _ = WriteWhenSpaceAvailableAsync(shard, command);
    }

    private async Task WriteWhenSpaceAvailableAsync(
        Channel<ICommand<TAggregate, TIdentity, TExecutionResult>> shard,
        ICommand<TAggregate, TIdentity, TExecutionResult> command)
    {
        try
        {
            await shard.Writer.WriteAsync(command).ConfigureAwait(false);
        }
        catch (ChannelClosedException)
        {
            // Shutting down
        }
        finally
        {
            Interlocked.Decrement(ref _waitingWrites);
        }
    }
}