using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using MyTelegram.Abstractions;

namespace MyTelegram.Core;

/// <summary>
/// Processes items one at a time per key, different keys run in parallel.
/// <para>
/// Backpressure: an item holds a global permit (at most <c>maxInFlightItems</c>) and a permit of its key
/// (at most <c>maxInFlightItemsPerKey</c>) until it is processed. A slow key can therefore hold only a part of the
/// global permits, producers of that key wait (<see cref="EnqueueAsync"/>) without blocking the other keys.
/// </para>
/// </summary>
public class MessageQueueProcessor<TData> : IMessageQueueProcessor<TData>, IDisposable
{
    private const int DefaultMaxInFlightItems = 1024;
    private const int MinPerKeyItems = 8;
    private const int UnpermittedItemsFactor = 64;
    private const int UnpermittedItemsPerKeyFactor = 8;
    private static readonly TimeSpan IdleTimeSpan = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan IdleCheckInterval = TimeSpan.FromMinutes(1);

    private readonly IDataProcessor<TData> _dataProcessor;
    private readonly ILogger<MessageQueueProcessor<TData>> _logger;
    private readonly ConcurrentDictionary<long, QueueItem> _queues = [];
    private readonly SemaphoreSlim _inFlightLimiter;
    private readonly CancellationTokenSource _stoppingCts = new();
    private readonly int _perKeyLimit;
    private readonly TimeSpan? _maxEnqueueWait;
    private readonly int _maxUnpermittedItems;
    private readonly int _maxUnpermittedItemsPerKey;
    private volatile bool _isStopping;
    private int _unpermittedItems;
    private long _droppedItems;

    private CancellationToken _cancellationToken = CancellationToken.None;

    public MessageQueueProcessor(IDataProcessor<TData> dataProcessor,
        ILogger<MessageQueueProcessor<TData>> logger)
        : this(dataProcessor, logger, DefaultMaxInFlightItems)
    {
    }

    /// <param name="maxInFlightItems">Items enqueued and not processed yet, over all keys.</param>
    /// <param name="maxInFlightItemsPerKey">
    /// Global permits one key can hold, defaults to a quarter of <paramref name="maxInFlightItems"/> (at least 8).
    /// </param>
    /// <param name="maxEnqueueWait">
    /// How long <see cref="EnqueueAsync"/> waits for a permit before the item is dropped. Null waits until a permit
    /// is free. Set it when the producers are shared workers (for example event bus consumers) that must not be
    /// held by one slow key.
    /// </param>
    public MessageQueueProcessor(IDataProcessor<TData> dataProcessor,
        ILogger<MessageQueueProcessor<TData>> logger,
        int maxInFlightItems,
        int? maxInFlightItemsPerKey = null,
        TimeSpan? maxEnqueueWait = null)
    {
        _dataProcessor = dataProcessor;
        _logger = logger;
        var limit = Math.Max(maxInFlightItems, 1);
        _inFlightLimiter = new SemaphoreSlim(limit, limit);
        _perKeyLimit = Math.Clamp(maxInFlightItemsPerKey ?? Math.Max(limit / 4, MinPerKeyItems), 1, limit);
        _maxEnqueueWait = maxEnqueueWait is { } wait && wait > TimeSpan.Zero ? wait : null;
        _maxUnpermittedItems = limit * UnpermittedItemsFactor;
        _maxUnpermittedItemsPerKey = Math.Max(_perKeyLimit * UnpermittedItemsPerKeyFactor, 1);
        // One timer releases idle queues, instead of one timer per enqueued message
        _ = ReleaseIdleQueuesLoopAsync();
    }

    public void Enqueue(TData data, long key)
    {
        while (true)
        {
            if (_isStopping)
            {
                DisposeData(data);
                return;
            }

            var queue = GetOrCreateQueue(key);
            lock (queue.Sync)
            {
                if (queue.Closed)
                {
                    // Released concurrently, retry with a new queue
                    continue;
                }

                // The synchronous path can not wait for a permit: without one the item is still accepted up to a
                // bounded number of items (per key and in total), beyond that it is dropped so memory stays bounded.
                var permit = PermitKind.None;
                if (queue.KeyLimiter.Wait(0))
                {
                    if (_inFlightLimiter.Wait(0))
                    {
                        permit = PermitKind.Permitted;
                    }
                    else
                    {
                        queue.KeyLimiter.Release();
                    }
                }

                if (permit == PermitKind.None)
                {
                    if (!TryReserveUnpermitted(queue))
                    {
                        Drop(data);
                        return;
                    }

                    permit = PermitKind.Unpermitted;
                }

                WriteLocked(queue, key, new QueuedItem(data, permit));
                return;
            }
        }
    }

    public async ValueTask EnqueueAsync(TData data, long key, CancellationToken cancellationToken = default)
    {
        if (_isStopping)
        {
            DisposeData(data);
            return;
        }

        using var waitCts = CreateWaitTokenSource(cancellationToken);
        var waitToken = waitCts?.Token ?? _stoppingCts.Token;

        while (true)
        {
            var queue = GetOrCreateQueue(key);
            var hasKeyPermit = false;
            var hasPermit = false;
            try
            {
                // The key permit first: a saturated key waits here and does not take global permits from other keys.
                await queue.KeyLimiter.WaitAsync(waitToken).ConfigureAwait(false);
                hasKeyPermit = true;
                await _inFlightLimiter.WaitAsync(waitToken).ConfigureAwait(false);
                hasPermit = true;
            }
            catch (OperationCanceledException)
            {
                if (hasKeyPermit)
                {
                    queue.KeyLimiter.Release();
                }

                if (!_isStopping && !_stoppingCts.IsCancellationRequested &&
                    !_cancellationToken.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                {
                    // maxEnqueueWait elapsed: the item is dropped instead of holding the producer
                    _logger.QueuedItemEnqueueTimedOut(typeof(TData).Name, key.ToString(), _maxEnqueueWait ?? TimeSpan.Zero);
                    Drop(data);
                    return;
                }

                DisposeData(data);
                return;
            }

            lock (queue.Sync)
            {
                if (!queue.Closed && !_isStopping)
                {
                    WriteLocked(queue, key, new QueuedItem(data, PermitKind.Permitted));
                    return;
                }
            }

            // The queue was released while waiting (or the processor is stopping): give the permits back.
            queue.KeyLimiter.Release();
            if (hasPermit)
            {
                _inFlightLimiter.Release();
            }

            if (_isStopping)
            {
                DisposeData(data);
                return;
            }
        }
    }

    public Task ProcessAsync(CancellationToken cancellationToken = default)
    {
        _cancellationToken = cancellationToken;
        return Task.CompletedTask;
    }

    public async Task CompleteAndDrainAsync(CancellationToken cancellationToken = default)
    {
        _isStopping = true;
        await _stoppingCts.CancelAsync().ConfigureAwait(false);
        var tasks = new List<Task>();
        foreach (var kv in _queues)
        {
            lock (kv.Value.Sync)
            {
                kv.Value.Closed = true;
                kv.Value.Channel.Writer.TryComplete();
            }

            if (kv.Value.RunnerTask != null)
            {
                tasks.Add(kv.Value.RunnerTask);
            }
        }

        if (tasks.Count > 0)
        {
            await Task.WhenAll(tasks).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        _isStopping = true;
        _stoppingCts.Cancel();
        _stoppingCts.Dispose();
        _inFlightLimiter.Dispose();
    }

    private CancellationTokenSource? CreateWaitTokenSource(CancellationToken cancellationToken)
    {
        if (!cancellationToken.CanBeCanceled && !_cancellationToken.CanBeCanceled && _maxEnqueueWait == null)
        {
            return null;
        }

        var cts = CancellationTokenSource.CreateLinkedTokenSource(_stoppingCts.Token, _cancellationToken,
            cancellationToken);
        if (_maxEnqueueWait is { } maxWait)
        {
            cts.CancelAfter(maxWait);
        }

        return cts;
    }

    private QueueItem GetOrCreateQueue(long key)
    {
        return _queues.GetOrAdd(key,
            static (_, perKeyLimit) => new QueueItem(Channel.CreateUnbounded<QueuedItem>(new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = false
            }), perKeyLimit),
            _perKeyLimit);
    }

    /// <summary>
    /// Must be called with <see cref="QueueItem.Sync"/> held and the queue not closed.
    /// </summary>
    private void WriteLocked(QueueItem queue, long key, QueuedItem item)
    {
        queue.Pending++;
        queue.Touch();
        if (!queue.Started)
        {
            queue.Started = true;
            queue.RunnerTask = ProcessAsync(queue, key);
        }

        // Unbounded and not completed (completion happens under the same lock): always succeeds
        queue.Channel.Writer.TryWrite(item);
    }

    private bool TryReserveUnpermitted(QueueItem queue)
    {
        if (queue.Unpermitted >= _maxUnpermittedItemsPerKey)
        {
            return false;
        }

        if (Interlocked.Increment(ref _unpermittedItems) > _maxUnpermittedItems)
        {
            Interlocked.Decrement(ref _unpermittedItems);
            return false;
        }

        queue.Unpermitted++;
        return true;
    }

    private void Release(QueueItem queue, PermitKind permit)
    {
        switch (permit)
        {
            case PermitKind.Permitted:
                queue.KeyLimiter.Release();
                _inFlightLimiter.Release();
                break;
            case PermitKind.Unpermitted:
                Interlocked.Decrement(ref _unpermittedItems);
                break;
        }

        lock (queue.Sync)
        {
            if (permit == PermitKind.Unpermitted)
            {
                queue.Unpermitted--;
            }

            queue.Pending--;
            queue.Touch();
        }
    }

    private void Drop(TData data)
    {
        DisposeData(data);
        var droppedCount = Interlocked.Increment(ref _droppedItems);
        if (droppedCount % 1000 == 1)
        {
            _logger.QueuedItemsDropped(typeof(TData).Name, droppedCount);
        }
    }

    private static void DisposeData(TData data)
    {
        if (data is IMayHaveMemoryOwner mayHaveMemoryOwner)
        {
            mayHaveMemoryOwner.MemoryOwner?.Dispose();
        }
    }

    private async Task ReleaseIdleQueuesLoopAsync()
    {
        using var timer = new PeriodicTimer(IdleCheckInterval);
        while (await WaitForNextIdleCheckAsync(timer).ConfigureAwait(false))
        {
            try
            {
                var now = Environment.TickCount64;
                var idleMilliseconds = (long)IdleTimeSpan.TotalMilliseconds;
                foreach (var kv in _queues)
                {
                    var queue = kv.Value;
                    if (now - queue.LastActivityTimestamp <= idleMilliseconds)
                    {
                        continue;
                    }

                    lock (queue.Sync)
                    {
                        // Only a queue without pending items is released: its runner has finished every item, so a
                        // new queue for the same key can never run in parallel with it.
                        if (queue.Closed || queue.Pending != 0 ||
                            now - queue.LastActivityTimestamp <= idleMilliseconds)
                        {
                            continue;
                        }

                        queue.Closed = true;
                        _queues.TryRemove(kv);
                        queue.Channel.Writer.TryComplete();
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.IdleQueueReleaseFailed(ex, typeof(TData).Name);
            }
        }
    }

    private async ValueTask<bool> WaitForNextIdleCheckAsync(PeriodicTimer timer)
    {
        try
        {
            return await timer.WaitForNextTickAsync(_stoppingCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Stopped by CompleteAndDrainAsync.
            return false;
        }
    }

    private async Task ProcessAsync(QueueItem queue, long queueKey)
    {
        // Runs the loop on the thread pool: the producer that started the runner continues immediately.
        await Task.Yield();
        var reader = queue.Channel.Reader;
        try
        {
            await foreach (var item in reader.ReadAllAsync(_cancellationToken).ConfigureAwait(false))
            {
                try
                {
                    await _dataProcessor.ProcessAsync(
                        item.Data,
                        _cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                    when (_cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    if (ex.IsLogged())
                    {
                        _logger.QueuedItemProcessingFailedAlreadyLogged(typeof(TData).Name, queueKey.ToString());
                    }
                    else
                    {
                        _logger.QueuedItemProcessingFailed(ex, typeof(TData).Name, queueKey.ToString());
                    }
                }
                finally
                {
                    Release(queue, item.Permit);
                }
            }
        }
        catch (OperationCanceledException)
            when (_cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }

        // Shutdown: items that were not processed still own pooled buffers.
        while (reader.TryRead(out var remaining))
        {
            DisposeData(remaining.Data);
            Release(queue, remaining.Permit);
        }
    }

    public enum PermitKind : byte
    {
        None,
        Permitted,
        Unpermitted
    }

    public readonly record struct QueuedItem(TData Data, PermitKind Permit);

    public sealed class QueueItem(Channel<QueuedItem> channel, int perKeyLimit)
    {
        private long _lastActivityTimestamp = Environment.TickCount64;

        /// <summary>
        /// Guards <see cref="Closed"/>, <see cref="Pending"/>, <see cref="Unpermitted"/> and writes to the channel.
        /// </summary>
        public Lock Sync { get; } = new();

        public bool Started;
        public bool Closed;
        public int Pending;
        public int Unpermitted;

        public SemaphoreSlim KeyLimiter { get; } = new(perKeyLimit, perKeyLimit);

        public Channel<QueuedItem> Channel { get; } = channel;

        public Task? RunnerTask { get; set; }

        public long LastActivityTimestamp => Volatile.Read(ref _lastActivityTimestamp);

        public void Touch() => Volatile.Write(ref _lastActivityTimestamp, Environment.TickCount64);
    }
}
