using System.Threading.Channels;
using Microsoft.Extensions.Logging;

namespace MyTelegram.Core;

public class ShardedMessageQueueProcessor<TData> : IShardedMessageQueueProcessor<TData>
{
    private readonly IDataProcessor<TData> _dataProcessor;
    private readonly ILogger<ShardedMessageQueueProcessor<TData>> _logger;
    private readonly Channel<TData>[] _channels;
    private const int QueueCount = 128;
    private const int Mask = QueueCount - 1;

    // Items per shard. The producers include the consumers of the queue (a saga publishes commands whose events
    // are queued again), so a producer never waits: an item that does not fit waits as a pending write (in order)
    // and the overflow is logged, instead of the queues growing without any sign.
    internal const int ShardCapacity = 10_000;
    private static readonly long FullLogIntervalMilliseconds = 10_000;
    private long _waitingWrites;
    private long _lastFullLoggedAt;

    public ShardedMessageQueueProcessor(IDataProcessor<TData> dataProcessor, ILogger<ShardedMessageQueueProcessor<TData>> logger)
    {
        _dataProcessor = dataProcessor;
        _logger = logger;
        _channels = new Channel<TData>[QueueCount];
        for (int i = 0; i < QueueCount; i++)
        {
            _channels[i] = Channel.CreateBounded<TData>(new BoundedChannelOptions(ShardCapacity)
            {
                SingleReader = true,
                SingleWriter = false,
                FullMode = BoundedChannelFullMode.Wait
            });
        }
    }

    public void Enqueue(TData data, long key)
    {
        Write(_channels[GetShard(key)], data);
    }

    public void Enqueue(TData data, string key)
    {
        Write(_channels[GetShard(key)], data);
    }

    /// <summary>
    /// Number of items waiting for space in a full shard.
    /// </summary>
    public long WaitingWriteCount => Interlocked.Read(ref _waitingWrites);

    private void Write(Channel<TData> queue, TData data)
    {
        if (queue.Writer.TryWrite(data))
        {
            return;
        }

        // A bounded channel keeps the blocked writes in order and moves them into the queue before any later write
        var waiting = Interlocked.Increment(ref _waitingWrites);
        LogFullShard(waiting);
        _ = WriteWhenSpaceAvailableAsync(queue, data);
    }

    private async Task WriteWhenSpaceAvailableAsync(Channel<TData> queue, TData data)
    {
        try
        {
            await queue.Writer.WriteAsync(data).ConfigureAwait(false);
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

    private void LogFullShard(long waiting)
    {
        var now = Environment.TickCount64;
        var lastLoggedAt = Interlocked.Read(ref _lastFullLoggedAt);
        if ((lastLoggedAt != 0 && now - lastLoggedAt < FullLogIntervalMilliseconds) ||
            Interlocked.CompareExchange(ref _lastFullLoggedAt, now, lastLoggedAt) != lastLoggedAt)
        {
            return;
        }

        _logger.QueueShardFull(typeof(TData).Name, ShardCapacity, waiting);
    }
    public async Task ProcessAsync(
        CancellationToken cancellationToken = default)
    {
        var tasks = new Task[QueueCount];

        for (var i = 0; i < tasks.Length; i++)
        {
            tasks[i] = ProcessCoreAsync(
                _channels[i],
                cancellationToken);
        }

        await Task.WhenAll(tasks);
    }

    private async Task ProcessCoreAsync(
        Channel<TData> channel,
        CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var item in channel.Reader.ReadAllAsync(
                               cancellationToken))
            {
                try
                {
                    await _dataProcessor.ProcessAsync(
                        item,
                        cancellationToken);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (ex.IsLogged())
                    {
                        _logger.QueuedItemProcessingFailedAlreadyLogged(typeof(TData).Name, null);
                    }
                    else
                    {
                        _logger.QueuedItemProcessingFailed(ex, typeof(TData).Name, null);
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

    private int GetShard(long id)
    {
        unchecked
        {
            ulong x = (ulong)id;

            // MurmurHash3 finalizer
            x ^= x >> 33;
            x *= 0xff51afd7ed558ccdUL;
            x ^= x >> 33;

            return (int)x & Mask;
        }
    }

    private int GetShard(string aggregateId)
    {
        unchecked
        {
            ulong hash = 14695981039346656037UL;

            var span = aggregateId.AsSpan();

            foreach (var c in span)
            {
                hash ^= c;
                hash *= 1099511628211UL;
            }

            hash ^= hash >> 33;
            hash *= 0xff51afd7ed558ccd;
            hash ^= hash >> 33;

            return (int)hash & Mask;
        }
    }
}