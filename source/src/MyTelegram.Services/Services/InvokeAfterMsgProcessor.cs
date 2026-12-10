using System.Collections.Concurrent;
using System.Threading.Channels;

namespace MyTelegram.Services.Services;

public class InvokeAfterMsgProcessor(
    IHandlerHelper handlerHelper,
    IObjectMessageSender objectMessageSender,
    IExceptionProcessor exceptionProcessor,
    ILogger<InvokeAfterMsgProcessor> logger) : IInvokeAfterMsgProcessor
    , ISingletonDependency
{
    private const int MaxRecentMessageIds = 100_000;
    private const int MaxConcurrentHandlers = 64;
    private static readonly long PendingRequestTtlMs = (long)TimeSpan.FromMinutes(5).TotalMilliseconds;
    // Striped by key: every completed RPC is added, one lock for all of them was a contention point
    private const int RecentStripeCount = 16;
    private const int MaxRecentMessageIdsPerStripe = MaxRecentMessageIds / RecentStripeCount;
    private readonly RecentStripe[] _recentStripes =
        [.. Enumerable.Range(0, RecentStripeCount).Select(_ => new RecentStripe())];
    private readonly ConcurrentDictionary<(long AuthKeyId, long MessageId), ConcurrentQueue<InvokeAfterMsgItem>> _pendingRequests = new();
    private readonly Channel<(long AuthKeyId, long MessageId)> _completedReqMsgIds = Channel.CreateBounded<(long AuthKeyId, long MessageId)>(
        new BoundedChannelOptions(MaxRecentMessageIds)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });
    private readonly SemaphoreSlim _concurrencyLimiter = new(MaxConcurrentHandlers, MaxConcurrentHandlers);
    private int _enqueueCounter;

    public void AddToRecentMessageIdList(long authKeyId, long messageId)
    {
        var key = (authKeyId, messageId);
        var stripe = GetStripe(key);
        lock (stripe.Sync)
        {
            if (stripe.Set.Add(key))
            {
                stripe.Queue.Enqueue(key);
                while (stripe.Queue.Count > MaxRecentMessageIdsPerStripe)
                {
                    var evicted = stripe.Queue.Dequeue();
                    stripe.Set.Remove(evicted);
                }
            }
        }
    }

    public bool ExistsInRecentMessageId(long authKeyId, long messageId)
    {
        var key = (authKeyId, messageId);
        var stripe = GetStripe(key);
        lock (stripe.Sync)
        {
            return stripe.Set.Contains(key);
        }
    }

    private RecentStripe GetStripe((long AuthKeyId, long MessageId) key) =>
        _recentStripes[(int)((uint)key.GetHashCode() % RecentStripeCount)];

    private sealed class RecentStripe
    {
        public readonly Lock Sync = new();
        public readonly Queue<(long AuthKeyId, long MessageId)> Queue = new(256);
        public readonly HashSet<(long AuthKeyId, long MessageId)> Set = new(256);
    }

    public void Enqueue(long invokeAfterMsgId,
        IRequestInput input,
        IObject query)
    {
        var now = Environment.TickCount64;
        var key = (input.AuthKeyId, invokeAfterMsgId);
        var queue = _pendingRequests.GetOrAdd(key, static _ => new ConcurrentQueue<InvokeAfterMsgItem>());
        queue.Enqueue(new InvokeAfterMsgItem(input, query, now));

        // If the predecessor completed right before Enqueue, trigger execution immediately.
        if (ExistsInRecentMessageId(input.AuthKeyId, invokeAfterMsgId))
        {
            _completedReqMsgIds.Writer.TryWrite(key);
        }

        if ((Interlocked.Increment(ref _enqueueCounter) & 255) == 0)
        {
            SweepExpiredPendingRequests(now);
        }
    }

    public ValueTask AddCompletedReqMsgIdAsync(long authKeyId, long reqMsgId)
    {
        AddToRecentMessageIdList(authKeyId, reqMsgId);
        _completedReqMsgIds.Writer.TryWrite((authKeyId, reqMsgId));
        return ValueTask.CompletedTask;
    }

    public async Task ProcessAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            while (await _completedReqMsgIds.Reader
                       .WaitToReadAsync(cancellationToken)
                       .ConfigureAwait(false))
            {
                while (_completedReqMsgIds.Reader.TryRead(
                           out var key))
                {
                    await _concurrencyLimiter.WaitAsync(cancellationToken).ConfigureAwait(false);
                    _ = DispatchHandleAsync(key.AuthKeyId, key.MessageId);
                }
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    private async Task DispatchHandleAsync(long authKeyId, long reqMsgId)
    {
        try
        {
            await HandleAsync(authKeyId, reqMsgId).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.InvokeAfterMsgFailed(ex, reqMsgId);
        }
        finally
        {
            _concurrencyLimiter.Release();
        }
    }

    public async Task HandleAsync(long authKeyId, long reqMsgId)
    {
        if (!_pendingRequests.TryRemove((authKeyId, reqMsgId), out var queue))
        {
            return;
        }

        while (queue.TryDequeue(out var item))
        {
            IObjectHandler? handler = null;
            try
            {
                if (!handlerHelper.TryGetHandler(item.Query.ConstructorId, out handler))
                {
                    throw new NotImplementedException($"Not supported query: {item.Query.ConstructorId:x2}");
                }

                var result = await handler.HandleAsync(item.Input, item.Query).ConfigureAwait(false);
                if (result != null!)
                {
                    await objectMessageSender.SendMessageToPeerAsync(item.Input.ToRequestInfo(), result)
                        .ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                await exceptionProcessor.HandleExceptionAsync(
                    ex,
                    item.Input,
                    item.Query,
                    handler?.GetType().Name).ConfigureAwait(false);
            }
            finally
            {
                await AddCompletedReqMsgIdAsync(item.Input.AuthKeyId, item.Input.ReqMsgId).ConfigureAwait(false);
            }
        }
    }

    public Task<IObject> HandleAsync(IRequestInput input,
        IObject query)
    {
        if (!handlerHelper.TryGetHandler(query.ConstructorId, out var handler))
        {
            throw new NotSupportedException($"Not supported query:{query.ConstructorId:x2}");
        }

        return handler.HandleAsync(input, query);
    }

    private void SweepExpiredPendingRequests(long nowTicks)
    {
        foreach (var kv in _pendingRequests)
        {
            while (kv.Value.TryPeek(out var item) && nowTicks - item.CreatedAtTicks > PendingRequestTtlMs)
            {
                kv.Value.TryDequeue(out _);
            }

            if (kv.Value.IsEmpty)
            {
                _pendingRequests.TryRemove(kv.Key, out _);
            }
        }
    }
}