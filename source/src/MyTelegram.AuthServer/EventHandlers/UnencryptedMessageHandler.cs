namespace MyTelegram.AuthServer.EventHandlers;

public class UnencryptedMessageHandler(
    ILogger<UnencryptedMessageHandler> logger,
    IHandlerHelper handlerHelper,
    IEventBus eventBus,
    IOptionsMonitor<MyTelegramAuthServerOptions> options,
    IHandshakeRateLimiter handshakeRateLimiter) : IEventHandler<UnencryptedMessage>, ITransientDependency
{
    // https://core.telegram.org/mtproto/auth_key: an incorrect query is answered with a -404 transport error
    private const int InvalidRequestTransportErrorCode = -404;

    private const uint ReqPqMultiConstructorId = 0xbe7e8ef1;
    private const uint ReqPqConstructorId = 0x60469778;
    private const uint ReqDhParamsConstructorId = 0xd712e4be;
    private const uint SetClientDhParamsConstructorId = 0xf5045f1f;

    // The request is stored with its result: the response must carry the msg_id of the request it answers.
    private static readonly ConcurrentDictionary<string, (UnencryptedMessage Request, IResPQ ResPq)> Step1Results = new();

    public async Task HandleEventAsync(UnencryptedMessage eventData)
    {
        var isHandshakeRequest = false;
        try
        {
            isHandshakeRequest = eventData.ObjectId is ReqPqMultiConstructorId or ReqPqConstructorId
                or ReqDhParamsConstructorId or SetClientDhParamsConstructorId;
            if (!isHandshakeRequest)
            {
                return;
            }

            var rateLimitKey = string.IsNullOrEmpty(eventData.ClientIp) ? eventData.ConnectionId : eventData.ClientIp;
            if (!handshakeRateLimiter.TryAcquire(rateLimitKey))
            {
                // Dropped without a response: answering would let the client retry immediately.
                return;
            }

            if (!handlerHelper.TryGetHandler(eventData.ObjectId, out var handler))
            {
                logger.UnencryptedHandlerNotFound(eventData.ObjectId, eventData.ConnectionId);

                return;
            }

            if (logger.IsEnabled(LogLevel.Trace))
            {
                logger.ProcessingUnencryptedMessage(eventData.ConnectionId, eventData.ObjectId, handler.GetType().Name, eventData.MessageId);
            }

            var obj = eventData.MessageData.ToTObject<IObject>();
            var r = await handler.HandleAsync(
                new RequestInput(
                    eventData.ConnectionId,
                    eventData.ConnectionType,
                    //eventData.DcId,
                    eventData.RequestId,
                    eventData.ObjectId,
                    eventData.MessageId,
                    0,
                    0,
                    eventData.AuthKeyId,
                    eventData.AuthKeyId,
                    0,
                    eventData.Date,
                    DeviceType.Unknown,
                    eventData.ClientIp,
                    0,
                    0,
                    0,
                    eventData.DcId
                ),
                obj
            );

            // After a server restart
            // The Android client then sends two ReqPqMultiHandler requests in a very short time(10ms), causing Nonce verification to fail.
            // This is resolved by delaying the response to ReqPqHandler / ReqPqMultiHandler.If multiple ReqPqHandler/ ReqPqMultiHandler requests
            // arrive on the same TCP connection within a short period(50ms), only the last request will be responded to.
            if (r is IResPQ resPq)
            {
                Step1Results[eventData.ConnectionId] = (eventData, resPq);
                _ = SendStep1ResultDelayedAsync(eventData.ConnectionId);

                return;
            }

            if (r != null!)
            {
                await SendUnencryptResultToClientAsync(eventData, r);
            }
        }
        catch (Exception ex)
        {
            logger.HandshakeRequestFailed(ex, eventData.ConnectionId, eventData.MessageId, eventData.ObjectId);

            if (isHandshakeRequest)
            {
                // The client must restart the handshake; without a response it would wait for a timeout.
                await TrySendTransportErrorAsync(eventData);
            }
        }
        finally
        {
            eventData.MemoryOwner?.Dispose();
        }

        if (logger.IsEnabled(LogLevel.Trace))
        {
            logger.UnencryptedMessageProcessed(eventData.MessageId);
        }
    }

    private async Task SendStep1ResultDelayedAsync(string connectionId)
    {
        try
        {
            await Task.Delay(options.CurrentValue.AuthStep1DelayMs);
            if (Step1Results.TryRemove(connectionId, out var latest))
            {
                await SendUnencryptResultToClientAsync(latest.Request, latest.ResPq);
            }
        }
        catch (Exception ex)
        {
            logger.HandshakeRequestFailed(ex, connectionId, 0, ReqPqMultiConstructorId);
        }
    }

    private async Task TrySendTransportErrorAsync(UnencryptedMessage eventData)
    {
        try
        {
            await eventBus.PublishAsync(new TransportErrorEvent(eventData.AuthKeyId, eventData.ConnectionId,
                InvalidRequestTransportErrorCode));
        }
        catch (Exception ex)
        {
            logger.TransportErrorSendFailed(ex, eventData.ConnectionId);
        }
    }

    private async Task SendUnencryptResultToClientAsync(UnencryptedMessage unencryptedMessage, IObject result)
    {
        using var writer = new ArrayPoolBufferWriter<byte>();
        result.Serialize(writer);
        var unencryptedResponse = new UnencryptedMessageResponse(
            unencryptedMessage.AuthKeyId,
            writer.WrittenMemory,
            unencryptedMessage.ConnectionId,
            unencryptedMessage.MessageId
        );
        await eventBus.PublishAsync(unencryptedResponse);
    }
}