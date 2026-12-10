namespace MyTelegram.GatewayServer;

public class WebSocketMiddleware(
    IMtpMessageParser messageParser,
    IMtpMessageDispatcher messageDispatcher,
    IClientManager clientManager,
    IClientDataSender clientDataSender,
    ILogger<WebSocketMiddleware> logger,
    IHostApplicationLifetime applicationLifetime,
    IMessageQueueProcessor<ClientDisconnectedEvent> messageQueueProcessor)
    : IMiddleware, ITransientDependency
{
    private readonly string[] _allowedWsPaths = ["/apiws", "/apiw1", "/apiws_premium", "/apiws_test"];
    private static readonly TimeSpan FirstPacketTimeout = TimeSpan.FromSeconds(20);
    private readonly string _subProtocol = "binary";
    private volatile bool _isWebSocketConnected;

    public async Task InvokeAsync(HttpContext context,
        RequestDelegate next)
    {
        if (context.WebSockets.IsWebSocketRequest)
        {
            if (_allowedWsPaths.Contains(context.Request.Path.Value ?? string.Empty))
            {
                using var webSocket = await context.WebSockets.AcceptWebSocketAsync(_subProtocol);
                _isWebSocketConnected = true;

                var proxyProtocolFeature = context.Features.Get<ProxyProtocolFeature>();
                var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
                if (proxyProtocolFeature != null)
                {
                    clientIp = proxyProtocolFeature.SourceIp.ToString();
                }

                var connectionTypeFeature = context.Features.Get<ConnectionTypeFeature>();

                var clientData = new ClientData
                {
                    ConnectionId = context.Connection.Id,
                    WebSocket = webSocket,
                    ClientType = ClientType.WebSocket,
                    ClientIp = clientIp,
                    ConnectionType = connectionTypeFeature?.ConnectionType ?? ConnectionType.Generic,
                    DcId = connectionTypeFeature?.DcId ?? 0
                };
                clientManager.AddClient(context.Connection.Id, clientData);

                using var cts = CancellationTokenSource.CreateLinkedTokenSource(
                    context.RequestAborted,
                    applicationLifetime.ApplicationStopping);
                await ProcessWebSocketAsync(webSocket, clientData, cts.Token);
            }
            else
            {
                logger.RequestPathNotAllowed(context.Request.Path);
                context.Response.StatusCode = StatusCodes.Status404NotFound;
            }
        }
        else
        {
            await next(context);
        }
    }

    private Task ProcessDataAsync(IMtpMessage mtpMessage,
        ClientData clientData,
        CancellationToken cancellationToken)
    {
        if (mtpMessage is EncryptedMessage encryptedMessage)
        {
            if (!clientData.TryTrackInboundAuthKeyId(encryptedMessage.AuthKeyId))
            {
                encryptedMessage.MemoryOwner?.Dispose();
                throw new MtpTransportException("Too many distinct auth key IDs on a single connection.");
            }

            if (encryptedMessage.QuickAckRequested &&
                !clientData.TransportState.QuickAck.OnRequested())
            {
                // Too many unanswered requests: process the payload but do not acknowledge it.
                encryptedMessage.QuickAckRequested = false;
                logger.TooManyPendingQuickAcks(clientData.ConnectionId);
            }
        }

        if (clientData.IsFirstPacketParsed)
        {
            mtpMessage.ConnectionId = clientData.ConnectionId;
            mtpMessage.ClientIp = clientData.ClientIp;
            mtpMessage.DcId = clientData.DcId;
            mtpMessage.ConnectionType = clientData.ConnectionType;

            return messageDispatcher.DispatchAsync(mtpMessage, cancellationToken);
        }

        return Task.CompletedTask;
    }

    private async Task ProcessWebSocketAsync(WebSocket webSocket,
        ClientData clientData,
        CancellationToken cancellationToken)
    {
        using var localCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var linkedToken = localCts.Token;

        // The reader only consumes complete frames. With the default pause threshold (64 KB) a single larger frame
        // (for example a 512 KB upload part) would pause the writer forever while the reader waits for the rest of it.
        var pipe = new Pipe(new PipeOptions(
            pauseWriterThreshold: MtpMessageParser.MaxBufferedFrameBytes,
            resumeWriterThreshold: MtpMessageParser.MaxBufferedFrameBytes / 2,
            useSynchronizationContext: false));
        var writeTask = WritePipeAsync(webSocket, pipe.Writer, linkedToken);
        var readTask = ReadPipeAsync(pipe.Reader, clientData, linkedToken);
        var processOutboundTask = ProcessOutboundQueueAsync(clientData, linkedToken);
        _ = AbortIfFirstPacketNotReceivedAsync(webSocket, clientData, linkedToken);

        try
        {
            // The receive side ends when the client disconnects or sends invalid data. If the send loop stops
            // (for example the socket failed while sending), the connection is closed as well instead of
            // accepting requests whose responses can never be delivered.
            var receiveTask = Task.WhenAll(writeTask, readTask);
            var completedTask = await Task.WhenAny(receiveTask, processOutboundTask);
            if (completedTask == processOutboundTask)
            {
                webSocket.Abort();
            }

            await receiveTask;
        }
        catch (Exception ex)
        {
            logger.WebSocketReceiveLoopFailed(ex, clientData.ConnectionId);
        }

        _isWebSocketConnected = false;
        await localCts.CancelAsync();
        clientData.OutboundQueue.Writer.TryComplete();

        try
        {
            await processOutboundTask;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            logger.WebSocketSendLoopFailed(ex, clientData.ConnectionId);
        }
        finally
        {
            clientData.CompleteAndDrainOutboundQueue();
        }

        // Removed only after the send loop stopped: the send loop registers auth key ids of responses, a mapping
        // added after the removal would point to this closed connection forever.
        clientManager.RemoveClient(clientData.ConnectionId);
        clientData.TransportState.QuickAck.Reset();
        // Connections that never sent an encrypted message are unknown to the session server and are not reported.
        foreach (var authKeyId in clientData.GetAuthKeyIdsToNotifyOnClose())
        {
            messageQueueProcessor.Enqueue(new ClientDisconnectedEvent(clientData.ConnectionId, authKeyId, 0),
                authKeyId);
        }
    }

    private async Task AbortIfFirstPacketNotReceivedAsync(WebSocket webSocket,
        ClientData clientData,
        CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(FirstPacketTimeout, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (!clientData.IsFirstPacketParsed)
        {
            // Same limit as the TCP transport: idle connections without a transport header are not kept open.
            logger.WebSocketClosedOnTransportError(clientData.ConnectionId, "The first packet was not received in time.");
            webSocket.Abort();
        }
    }

    private async Task ProcessOutboundQueueAsync(ClientData clientData, CancellationToken cancellationToken)
    {
        var queue = clientData.OutboundQueue;
        var quickAckBuffer = new byte[MtpMessageEncoder.MaxQuickAckLength];

        while (await queue.Reader.WaitToReadAsync(cancellationToken) && _isWebSocketConnected)
        {
            while (queue.Reader.TryRead(out var item))
            {
                clientData.ReleaseOutboundBytes(item.ByteLength);
                try
                {
                    switch (item.Kind)
                    {
                        case OutboundMessageKind.Encrypted:
                        {
                            var response = item.Encrypted!;
                            var encodedBytes =
                                ArrayPool<byte>.Shared.Rent(clientDataSender.GetEncodedDataMaxLength(response.Data.Length));
                            try
                            {
                                clientManager.UpdateAuthKeyId(clientData, response.AuthKeyId, clientData.ConnectionId);
                                var totalCount = clientDataSender.EncodeData(response, clientData, encodedBytes);
                                await clientData.WebSocket!.SendAsync(encodedBytes.AsMemory()[..totalCount],
                                    WebSocketMessageType.Binary, true, cancellationToken);
                            }
                            finally
                            {
                                ArrayPool<byte>.Shared.Return(encodedBytes);
                            }

                            break;
                        }
                        case OutboundMessageKind.Unencrypted:
                        {
                            var response = item.Unencrypted!;
                            var encodedBytes =
                                ArrayPool<byte>.Shared.Rent(clientDataSender.GetEncodedDataMaxLength(response.Data.Length));
                            try
                            {
                                var totalCount = clientDataSender.EncodeData(response, clientData, encodedBytes);
                                await clientData.WebSocket!.SendAsync(encodedBytes.AsMemory()[..totalCount],
                                    WebSocketMessageType.Binary, true, cancellationToken);
                            }
                            finally
                            {
                                ArrayPool<byte>.Shared.Return(encodedBytes);
                            }

                            break;
                        }
                        case OutboundMessageKind.QuickAck:
                        {
                            var totalCount = clientDataSender.EncodeQuickAck(item.QuickAckToken, clientData, quickAckBuffer);
                            if (totalCount > 0)
                            {
                                await clientData.WebSocket!.SendAsync(quickAckBuffer.AsMemory()[..totalCount],
                                    WebSocketMessageType.Binary, true, cancellationToken);
                            }

                            break;
                        }
                    }
                }
                finally
                {
                    item.DisposeMemoryOwner();
                }
            }
        }
    }

    private async Task ReadPipeAsync(PipeReader reader,
        ClientData clientData,
        CancellationToken cancellationToken)
    {
        try
        {
            while (_isWebSocketConnected && !cancellationToken.IsCancellationRequested)
            {
                var result = await reader.ReadAsync(cancellationToken);
                var buffer = result.Buffer;
                if (result.IsCanceled)
                {
                    break;
                }

                try
                {
                    if (!buffer.IsEmpty)
                    {
                        if (!clientData.IsFirstPacketParsed)
                        {
                            messageParser.ProcessFirstUnencryptedPacket(ref buffer, clientData);
                        }

                        while (messageParser.TryParse(ref buffer, clientData, out var mtpMessage))
                        {
                            await ProcessDataAsync(mtpMessage, clientData, cancellationToken);
                        }
                    }
                }
                finally
                {
                    reader.AdvanceTo(buffer.Start, buffer.End);
                }

                if (result.IsCompleted)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (MtpTransportException ex)
        {
            logger.WebSocketClosedOnTransportError(clientData.ConnectionId, ex.Message);
            // Stops WritePipeAsync (ReceiveAsync fails once the socket is aborted).
            clientData.WebSocket?.Abort();
        }
        catch (Exception ex)
        {
            logger.WebSocketDataProcessingFailed(ex, clientData.ConnectionId);
            clientData.WebSocket?.Abort();
        }
        finally
        {
            await reader.CompleteAsync();
        }
    }

    private async Task WritePipeAsync(WebSocket webSocket,
        PipeWriter writer,
        CancellationToken cancellationToken)
    {
        const int minimumBufferSize = 8192 * 2;
        // Same idle limit as the TCP transport, restarted before every receive.
        using var idleCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            while (webSocket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var memory = writer.GetMemory(minimumBufferSize);
                idleCts.CancelAfter(MtpConnectionHandler.IdleReadTimeout);
                var receiveResult = await webSocket.ReceiveAsync(memory, idleCts.Token);
                if (receiveResult.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }

                if (receiveResult.MessageType == WebSocketMessageType.Binary)
                {
                    writer.Advance(receiveResult.Count);
                    var flushResult = await writer.FlushAsync(cancellationToken);
                    if (flushResult.IsCompleted || flushResult.IsCanceled)
                    {
                        break;
                    }
                }
            }
        }
        catch (WebSocketException)
        {
            // The client disconnected without a close handshake, or the socket was aborted.
        }
        catch (OperationCanceledException)
        {
            // The socket was aborted or cancelled.
        }
        finally
        {
            await writer.CompleteAsync();
            _isWebSocketConnected = false;
        }
    }
}
