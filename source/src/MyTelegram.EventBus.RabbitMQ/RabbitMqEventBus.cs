using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Frozen;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using CommunityToolkit.HighPerformance.Buffers;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Polly.Retry;

namespace MyTelegram.EventBus.RabbitMQ;

public sealed class RabbitMqEventBus(
    ILogger<RabbitMqEventBus> logger,
    IServiceProvider serviceProvider,
    IOptions<EventBusOptions> options,
    IOptionsMonitor<RabbitMqOptions> rabbitmqOptions,
    IRabbitMqSerializer rabbitMqSerializer,
    IOptions<EventBusSubscriptionInfo> subscriptionOptions) : IEventBus,
    IDisposable, IHostedService
{
    private const int MaxPooledPublishChannels = 32;
    private static readonly CreateChannelOptions PublishChannelOptions = new(
        publisherConfirmationsEnabled: true,
        publisherConfirmationTrackingEnabled: true);

    // Transient messages (requests, responses, file chunks) are not persisted either: waiting for the broker
    // confirmation of each of them only adds a round trip while a pooled channel is held.
    private static readonly CreateChannelOptions TransientPublishChannelOptions = new(
        publisherConfirmationsEnabled: false,
        publisherConfirmationTrackingEnabled: false);
    private static readonly BasicProperties PersistentProperties = new()
    {
        DeliveryMode = DeliveryModes.Persistent
    };
    private static readonly BasicProperties TransientProperties = new()
    {
        DeliveryMode = DeliveryModes.Transient
    };
    private static readonly FrozenSet<string> TransientRoutingKeys = FrozenSet.ToFrozenSet(
    [
        "EncryptedMessage",
        "EncryptedMessageResponse",
        "UnencryptedMessage",
        "UnencryptedMessageResponse",
        "FileDataResultResponseReceivedEvent",
        "DataResultResponseReceivedEvent",
        "DataResultResponseWithUserIdReceivedEvent",
        "QuickAckEvent",
        "PingTimeoutEvent",
        "TransportErrorEvent",
        "AuthKeyNotFoundEvent",
        "DownloadDataReceivedEvent",
        "UploadDataReceivedEvent"
    ], StringComparer.Ordinal);

    private readonly PublishChannelPool _confirmedPool = new(PublishChannelOptions);
    private readonly PublishChannelPool _transientPool = new(TransientPublishChannelOptions);
    private readonly SemaphoreSlim _consumerAckLock = new(1, 1);

    private readonly ResiliencePipeline _pipeline = CreateResiliencePipeline(Math.Max(options.Value.RetryCount, 3));
    private readonly string _queueName = options.Value.ClientName;
    private readonly EventBusSubscriptionInfo _subscriptionInfo = subscriptionOptions.Value;
    private IConnection? _rabbitMQConnection;
    private IChannel? _consumerChannel;
    private string? _consumerTag;
    private Channel<DeliveryWorkItem>? _deliveryChannel;
    private Task[] _workerTasks = [];
    private CancellationTokenSource? _startupCts;

    // The exchange name is read from EventBusOptions only, so all servers of a deployment (including the
    // pro session/file servers used by the free edition) resolve the same exchange from EventBus:ExchangeName.
    private string ExchangeName => string.IsNullOrWhiteSpace(options.Value.ExchangeName)
        ? "mytelegram_exchange"
        : options.Value.ExchangeName;

    public async Task PublishAsync<TEventData>(TEventData eventData, string? eventType = null)
        where TEventData : class
    {
        var routingKey = eventType ?? eventData.GetType().Name;

        using var writer = new ArrayPoolBufferWriter<byte>();
        rabbitMqSerializer.Serialize(writer, eventData);
        var body = writer.WrittenMemory;

        var isTransient = TransientRoutingKeys.Contains(routingKey);
        var properties = isTransient
            ? TransientProperties
            : PersistentProperties;
        var pool = isTransient ? _transientPool : _confirmedPool;

        await _pipeline.ExecuteAsync(async ct =>
        {
            var channel = await RentPublishChannelAsync(pool, ct).ConfigureAwait(false);
            var channelUsable = false;
            try
            {
                if (logger.IsEnabled(LogLevel.Trace))
                {
                    logger.RabbitMqEventPublishing(routingKey);
                }

                await channel.BasicPublishAsync(
                    exchange: ExchangeName,
                    routingKey: routingKey,
                    mandatory: false,
                    basicProperties: properties,
                    body: body,
                    cancellationToken: ct).ConfigureAwait(false);

                channelUsable = true;
            }
            finally
            {
                await ReturnPublishChannelAsync(pool, channel, channelUsable).ConfigureAwait(false);
            }
        }).ConfigureAwait(false);
    }

    private async Task<IChannel> RentPublishChannelAsync(PublishChannelPool pool, CancellationToken cancellationToken)
    {
        await pool.Limiter.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            while (pool.Channels.TryTake(out var pooledChannel))
            {
                if (pooledChannel.IsOpen)
                {
                    return pooledChannel;
                }

                await pooledChannel.DisposeAsync().ConfigureAwait(false);
            }

            var connection = _rabbitMQConnection;
            if (connection == null || !connection.IsOpen)
            {
                throw new BrokerUnreachableException(new InvalidOperationException("RabbitMQ connection is not open"));
            }

            var channel = await connection.CreateChannelAsync(pool.Options, cancellationToken).ConfigureAwait(false);
            await channel.ExchangeDeclareAsync(
                exchange: ExchangeName,
                type: "direct",
                durable: rabbitmqOptions.CurrentValue.ExchangeDurable,
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return channel;
        }
        catch
        {
            pool.Limiter.Release();
            throw;
        }
    }

    private static async Task ReturnPublishChannelAsync(PublishChannelPool pool, IChannel channel, bool usable)
    {
        try
        {
            // A channel is not thread safe; it is used by one publish at a time and returned afterwards.
            if (usable && channel.IsOpen)
            {
                pool.Channels.Add(channel);
                return;
            }

            await channel.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            pool.Limiter.Release();
        }
    }

    private sealed class PublishChannelPool(CreateChannelOptions options)
    {
        public CreateChannelOptions Options { get; } = options;
        public ConcurrentBag<IChannel> Channels { get; } = new();
        public SemaphoreSlim Limiter { get; } = new(MaxPooledPublishChannels, MaxPooledPublishChannels);
    }

    public void Dispose()
    {
        _startupCts?.Cancel();
        _startupCts?.Dispose();
        _consumerChannel?.Dispose();
        foreach (var pool in new[] { _confirmedPool, _transientPool })
        {
            while (pool.Channels.TryTake(out var ch))
            {
                ch.Dispose();
            }

            pool.Limiter.Dispose();
        }

        _rabbitMQConnection?.Dispose();
        _consumerAckLock.Dispose();
    }

    private async Task OnMessageReceived(object sender, BasicDeliverEventArgs eventArgs)
    {
        var deliveryChannel = _deliveryChannel;
        if (deliveryChannel == null)
        {
            return;
        }

        // Copy delivery body into a pooled buffer before returning from callback so RabbitMQ client can safely reuse buffers.
        var bodySpan = eventArgs.Body.Span;
        var length = bodySpan.Length;
        var buffer = length > 0 ? ArrayPool<byte>.Shared.Rent(length) : [];
        if (length > 0)
        {
            bodySpan.CopyTo(buffer);
        }

        var item = new DeliveryWorkItem(eventArgs.DeliveryTag, Volatile.Read(ref _channelGeneration), eventArgs.RoutingKey, buffer, length);
        try
        {
            await deliveryChannel.Writer.WriteAsync(item).ConfigureAwait(false);
        }
        catch
        {
            if (length > 0)
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }

            throw;
        }
    }

    private async Task RunDeliveryWorkerAsync(ChannelReader<DeliveryWorkItem> reader)
    {
        var maxRetries = Math.Max(rabbitmqOptions.CurrentValue.ConsumerMaxRetries, 1);
        await foreach (var item in reader.ReadAllAsync().ConfigureAwait(false))
        {
            var handled = false;
            try
            {
                var body = item.Length > 0 ? item.Buffer.AsMemory(0, item.Length) : ReadOnlyMemory<byte>.Empty;
                for (var attempt = 1; attempt <= maxRetries; attempt++)
                {
                    try
                    {
                        await ProcessEvent(item.RoutingKey, body).ConfigureAwait(false);
                        handled = true;
                        break;
                    }
                    catch (Exception ex)
                    {
                        if (attempt < maxRetries)
                        {
                            logger.RabbitMqMessageRetrying(ex, item.RoutingKey, attempt, maxRetries);
                            await Task.Delay(TimeSpan.FromMilliseconds(100 * attempt)).ConfigureAwait(false);
                        }
                        else
                        {
                            logger.RabbitMqMessageFailed(ex, item.RoutingKey, maxRetries, item.DeliveryTag);
                        }
                    }
                }
            }
            finally
            {
                if (item.Length > 0)
                {
                    ArrayPool<byte>.Shared.Return(item.Buffer);
                }
            }

            await AcknowledgeDeliveryAsync(item.DeliveryTag, item.ChannelGeneration, handled).ConfigureAwait(false);
        }
    }

    private async Task AcknowledgeDeliveryAsync(ulong deliveryTag, long channelGeneration, bool ack)
    {
        if (Volatile.Read(ref _channelGeneration) != channelGeneration)
        {
            return;
        }

        var channel = _consumerChannel;
        if (channel == null || !channel.IsOpen)
        {
            return;
        }

        await _consumerAckLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (Volatile.Read(ref _channelGeneration) != channelGeneration || !channel.IsOpen)
            {
                return;
            }

            if (ack)
            {
                await channel.BasicAckAsync(deliveryTag, multiple: false).ConfigureAwait(false);
            }
            else
            {
                await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: false).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            logger.RabbitMqDeliveryActionFailed(ex, ack ? "ACK" : "NACK", deliveryTag);
        }
        finally
        {
            _consumerAckLock.Release();
        }
    }

    private async Task ProcessEvent(string eventName, ReadOnlyMemory<byte> body)
    {
        if (logger.IsEnabled(LogLevel.Trace))
        {
            logger.RabbitMqEventProcessing(eventName);
        }

        if (!_subscriptionInfo.EventTypes.TryGetValue(eventName, out var eventType))
        {
            logger.RabbitMqEventTypeNotResolved(eventName, _subscriptionInfo.EventTypes.Count);
            return;
        }

        var eventData = rabbitMqSerializer.Deserialize(eventType, body);
        if (_subscriptionInfo.TryGetHandlers(eventType, out var handlers))
        {
            foreach (var handler in handlers ?? [])
            {
                await handler(eventData, serviceProvider).ConfigureAwait(false);
            }
        }
    }

    private long _channelGeneration;
    private Task? _connectTask;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _startupCts = new CancellationTokenSource();
        _connectTask = Task.Run(() => ConnectAndStartConsumingAsync(_startupCts.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    private async Task ConnectAndStartConsumingAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                logger.RabbitMqConnectionStarting();
                var opts = rabbitmqOptions.CurrentValue;
                var connectionFactory = new ConnectionFactory
                {
                    HostName = opts.HostName,
                    Port = opts.Port,
                    UserName = opts.UserName,
                    Password = opts.Password,
                    AutomaticRecoveryEnabled = true
                };
                _rabbitMQConnection = await connectionFactory.CreateConnectionAsync(ct).ConfigureAwait(false);
                if (!_rabbitMQConnection.IsOpen)
                {
                    await CleanupFailedStartAsync().ConfigureAwait(false);
                    await Task.Delay(2000, ct).ConfigureAwait(false);
                    continue;
                }

                _rabbitMQConnection.RecoverySucceededAsync += (_, _) =>
                {
                    Interlocked.Increment(ref _channelGeneration);
                    return Task.CompletedTask;
                };

                _consumerChannel = await _rabbitMQConnection.CreateChannelAsync(cancellationToken: ct).ConfigureAwait(false);
                Interlocked.Increment(ref _channelGeneration);
                _consumerChannel.CallbackExceptionAsync += (_, ea) =>
                {
                    logger.RabbitMqConsumerChannelError(ea.Exception);
                    return Task.CompletedTask;
                };

                await _consumerChannel.ExchangeDeclareAsync(
                    exchange: ExchangeName,
                    type: "direct",
                    durable: opts.ExchangeDurable,
                    cancellationToken: ct).ConfigureAwait(false);

                Dictionary<string, object?>? queueArgs = null;
                if (opts.EnableDeadLetterExchange)
                {
                    var dlxExchange = $"{ExchangeName}_dlx";
                    var dlxQueue = $"{_queueName}.dlq";
                    await _consumerChannel.ExchangeDeclareAsync(
                        exchange: dlxExchange,
                        type: "direct",
                        durable: true,
                        cancellationToken: ct).ConfigureAwait(false);
                    await _consumerChannel.QueueDeclareAsync(
                        queue: dlxQueue,
                        durable: true,
                        exclusive: false,
                        autoDelete: false,
                        arguments: null,
                        cancellationToken: ct).ConfigureAwait(false);
                    await _consumerChannel.QueueBindAsync(
                        queue: dlxQueue,
                        exchange: dlxExchange,
                        routingKey: _queueName,
                        cancellationToken: ct).ConfigureAwait(false);
                    queueArgs = new Dictionary<string, object?>
                    {
                        ["x-dead-letter-exchange"] = dlxExchange,
                        ["x-dead-letter-routing-key"] = _queueName
                    };
                }

                await _consumerChannel.QueueDeclareAsync(
                    queue: _queueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: queueArgs,
                    cancellationToken: ct).ConfigureAwait(false);

                // Bind every subscribed routing key before starting consumption so startup traffic is not lost.
                foreach (var (eventName, _) in _subscriptionInfo.EventTypes)
                {
                    await _consumerChannel.QueueBindAsync(
                        queue: _queueName,
                        exchange: ExchangeName,
                        routingKey: eventName,
                        cancellationToken: ct).ConfigureAwait(false);
                }

                var prefetchCount = opts.PrefetchCount > 0 ? opts.PrefetchCount : (ushort)256;
                await _consumerChannel.BasicQosAsync(0, prefetchCount, global: false, cancellationToken: ct)
                    .ConfigureAwait(false);

                var concurrency = Math.Clamp(opts.ConsumerConcurrency, 1, 64);
                _deliveryChannel = Channel.CreateBounded<DeliveryWorkItem>(new BoundedChannelOptions(prefetchCount)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleWriter = false,
                    SingleReader = concurrency == 1
                });
                _workerTasks = Enumerable.Range(0, concurrency)
                    .Select(_ => Task.Run(() => RunDeliveryWorkerAsync(_deliveryChannel.Reader)))
                    .ToArray();

                var consumer = new AsyncEventingBasicConsumer(_consumerChannel);
                consumer.ReceivedAsync += OnMessageReceived;

                _consumerTag = await _consumerChannel.BasicConsumeAsync(
                    queue: _queueName,
                    autoAck: false,
                    consumer: consumer,
                    cancellationToken: ct).ConfigureAwait(false);

                logger.RabbitMqConnectionCreated(_queueName, _subscriptionInfo.EventTypes.Count, prefetchCount, concurrency);
                return;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.RabbitMqConnectionStartFailed(ex);
                // The next attempt creates a new connection: release what this attempt created, otherwise every
                // retry leaks a connection, a channel and the delivery workers waiting on the old queue.
                await CleanupFailedStartAsync().ConfigureAwait(false);
                await Task.Delay(2000, ct).ConfigureAwait(false);
            }
        }
    }

    private async Task CleanupFailedStartAsync()
    {
        _deliveryChannel?.Writer.TryComplete();
        _deliveryChannel = null;
        _workerTasks = [];
        _consumerTag = null;

        var consumerChannel = _consumerChannel;
        _consumerChannel = null;
        if (consumerChannel != null)
        {
            try
            {
                await consumerChannel.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.RabbitMqConsumerChannelError(ex);
            }
        }

        var connection = _rabbitMQConnection;
        _rabbitMQConnection = null;
        if (connection != null)
        {
            try
            {
                await connection.DisposeAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.RabbitMqConsumerChannelError(ex);
            }
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _startupCts?.Cancel();

        if (_consumerChannel is { IsOpen: true } && !string.IsNullOrEmpty(_consumerTag))
        {
            try
            {
                await _consumerChannel.BasicCancelAsync(_consumerTag, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.RabbitMqConsumerCancelFailed(ex);
            }
        }

        _deliveryChannel?.Writer.TryComplete();

        if (_workerTasks.Length > 0)
        {
            try
            {
                await Task.WhenAll(_workerTasks).WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.RabbitMqDeliveryWorkersDrainTimedOut(ex);
            }
        }
    }

    private static ResiliencePipeline CreateResiliencePipeline(int retryCount)
    {
        // See https://www.pollydocs.org/strategies/retry.html
        var retryOptions = new RetryStrategyOptions
        {
            ShouldHandle = new PredicateBuilder()
                .Handle<BrokerUnreachableException>()
                .Handle<SocketException>()
                .Handle<AlreadyClosedException>()
                .Handle<OperationInterruptedException>()
                .Handle<IOException>(),
            MaxRetryAttempts = retryCount,
            DelayGenerator = context => ValueTask.FromResult(GenerateDelay(context.AttemptNumber))
        };

        return new ResiliencePipelineBuilder()
            .AddRetry(retryOptions)
            .Build();

        static TimeSpan? GenerateDelay(int attempt)
        {
            return TimeSpan.FromMilliseconds(Math.Min(5000, 200 * Math.Pow(2, attempt)));
        }
    }

    private readonly record struct DeliveryWorkItem(ulong DeliveryTag, long ChannelGeneration, string RoutingKey, byte[] Buffer, int Length);
}