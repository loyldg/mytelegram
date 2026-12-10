namespace MyTelegram.GatewayServer.Services;

public sealed class MtpConnectionHandler(
    IClientManager clientManager,
    IMtpMessageParser messageParser,
    IMtpMessageDispatcher messageDispatcher,
    ILogger<MtpConnectionHandler> logger,
    IClientDataSender clientDataSender,
    IHostApplicationLifetime applicationLifetime,
    IMessageQueueProcessor<ClientDisconnectedEvent> messageQueueProcessor)
    : ConnectionHandler
{
    private static readonly TimeSpan FirstPacketTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan HalfCloseDrainTimeout = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan WorkerStopTimeout = TimeSpan.FromSeconds(5);

    /// <summary>
    /// MTProto clients send pings (ping_delay_disconnect is at most a few minutes), a connection without any
    /// received byte for this long is considered dead.
    /// </summary>
    internal static readonly TimeSpan IdleReadTimeout = TimeSpan.FromMinutes(5);
    private const int OutboundFlushBatchThresholdBytes = 64 * 1024;

    public override async Task OnConnectedAsync(
        ConnectionContext connection)
    {
        var remoteEndPoint = connection.RemoteEndPoint;

        var proxyProtocolFeature =
            connection.Features.Get<ProxyProtocolFeature>();

        var connectionTypeFeature =
            connection.Features.Get<ConnectionTypeFeature>();

        var clientIp =
            (connection.RemoteEndPoint as IPEndPoint)
            ?.Address
            .ToString()
            ?? string.Empty;

        if (proxyProtocolFeature != null)
        {
            remoteEndPoint = new IPEndPoint(
                proxyProtocolFeature.SourceIp,
                proxyProtocolFeature.SourcePort);

            clientIp = proxyProtocolFeature.SourceIp.ToString();

            logger.NewClientConnectedUsingProxyProtocolV2(
                connection.ConnectionId,
                connectionTypeFeature?.DcId,
                (connection.LocalEndPoint as IPEndPoint)?.Port,
                connectionTypeFeature?.ConnectionType,
                remoteEndPoint,
                connection.RemoteEndPoint,
                clientManager.GetOnlineCount());
        }
        else
        {
            logger.NewClientConnected(
                connection.ConnectionId,
                connectionTypeFeature?.DcId,
                (connection.LocalEndPoint as IPEndPoint)?.Port,
                connectionTypeFeature?.ConnectionType,
                remoteEndPoint,
                clientManager.GetOnlineCount());
        }

        var clientData = new ClientData
        {
            ConnectionContext = connection,
            ConnectionId = connection.ConnectionId,
            ClientType = ClientType.Tcp,
            ClientIp = clientIp,
            ConnectionType =
                connectionTypeFeature?.ConnectionType
                ?? ConnectionType.Generic,
            DcId = connectionTypeFeature?.DcId ?? 0
        };

        clientManager.AddClient(
            connection.ConnectionId,
            clientData);

        // ConnectionClosed only cancels the workers (linked token below). The client is removed after the workers
        // stopped: removing it from the ConnectionClosed callback raced with the receive loop, which could still
        // register an auth key id that was then never reported as disconnected.
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(
                connection.ConnectionClosed,
                applicationLifetime.ApplicationStopping);

            var cancellationToken = cts.Token;

            var processSendOutboundTask =
                ProcessSendOutboundAsync(
                    clientData,
                    connection,
                    cancellationToken);

            var processReceiveDataTask =
                ProcessReceiveDataAsync(
                    clientData,
                    connection,
                    cancellationToken);

            var tasks = new[]
            {
                processSendOutboundTask,
                processReceiveDataTask
            };

            // If any worker exits, stop the other workers.
            var completedTask = await Task.WhenAny(tasks)
                .ConfigureAwait(false);

            if (completedTask == processReceiveDataTask &&
                processReceiveDataTask.IsCompletedSuccessfully &&
                processReceiveDataTask.Result)
            {
                // The client closed its sending side (half-close): give the responses already queued a short
                // time to be written before the connection is torn down.
                await Task.WhenAny(processSendOutboundTask, Task.Delay(HalfCloseDrainTimeout, cancellationToken))
                    .ConfigureAwait(false);
            }

            // Stop the remaining workers deterministically (for example after a transport error the
            // send loops would otherwise wait until Kestrel reports the connection as closed).
            await cts.CancelAsync()
                .ConfigureAwait(false);
                
            await StopConnectionAsync(
                    connection,
                    clientData,
                    tasks)
                .ConfigureAwait(false);
        }
        finally
        {
            OnConnectionClosed(
                connection,
                clientData,
                connectionTypeFeature,
                remoteEndPoint);
        }
    }

    private void OnConnectionClosed(
        ConnectionContext connection,
        ClientData clientData,
        ConnectionTypeFeature? connectionTypeFeature,
        EndPoint? remoteEndPoint)
    {
        if (!clientManager.TryRemoveClient(
                connection.ConnectionId,
                out _))
        {
            return;
        }

        // Connections that never sent an encrypted message are unknown to the session server and are not reported.
        foreach (var authKeyId in clientData.GetAuthKeyIdsToNotifyOnClose())
        {
            messageQueueProcessor.Enqueue(
                new ClientDisconnectedEvent(
                    clientData.ConnectionId,
                    authKeyId,
                    0),
                authKeyId);
        }

        var pendingQuickAckCount = clientData.TransportState.QuickAck.Reset();
        if (pendingQuickAckCount > 0)
        {
            logger.PendingQuickAcksDiscarded(connection.ConnectionId, pendingQuickAckCount);
        }

        logger.ClientDisconnected(
            connection.ConnectionId,
            connectionTypeFeature?.DcId,
            remoteEndPoint,
            clientData.AuthKeyId);
    }

    private async Task StopConnectionAsync(
        ConnectionContext connection,
        ClientData clientData,
        Task[] tasks)
    {
        // The workers are cancelled already. The pipes are completed only after they stopped: a PipeReader/PipeWriter
        // must not be completed while another thread is still reading from or writing to it.
        var workersStopped = false;
        try
        {
            await Task.WhenAll(tasks)
                .WaitAsync(WorkerStopTimeout)
                .ConfigureAwait(false);
            workersStopped = true;
        }
        catch (TimeoutException)
        {
            logger.ConnectionWorkerFailed(new TimeoutException("Connection workers did not stop in time."),
                clientData.ConnectionId);
        }
        catch (OperationCanceledException)
        {
            // Expected when the connection is closed.
        }
        catch (IOException)
        {
            // Expected when the TCP connection is closed.
        }
        catch (ObjectDisposedException)
        {
            // Expected when the transport is already disposed.
        }
        catch (Exception ex)
        {
            logger.ConnectionWorkerFailed(ex, clientData.ConnectionId);
        }
        finally
        {
            workersStopped |= tasks.All(t => t.IsCompleted);
            if (workersStopped)
            {
                await CompletePipesAsync(connection).ConfigureAwait(false);
                clientData.CompleteAndDrainOutboundQueue();
            }
            else
            {
                // The outbound queue has a single reader (the send loop) and the pipes must not be completed while
                // a worker still uses them: no new items are accepted now, the rest is cleaned up once they stopped.
                clientData.OutboundQueue.Writer.TryComplete();
                connection.Abort();
                _ = Task.WhenAll(tasks).ContinueWith(async _ =>
                {
                    await CompletePipesAsync(connection).ConfigureAwait(false);
                    clientData.CompleteAndDrainOutboundQueue();
                }, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default).Unwrap();
            }
        }
    }

    private static async Task CompletePipesAsync(ConnectionContext connection)
    {
        try
        {
            await connection.Transport.Input
                .CompleteAsync()
                .ConfigureAwait(false);
        }
        catch
        {
            // The transport may already be completed.
        }

        try
        {
            await connection.Transport.Output
                .CompleteAsync()
                .ConfigureAwait(false);
        }
        catch
        {
            // The transport may already be completed.
        }
    }

    /// <returns>true when the client closed its sending side.</returns>
    private async Task<bool> ProcessReceiveDataAsync(
        ClientData clientData,
        ConnectionContext connection,
        CancellationToken cancellationToken)
    {
        var input = connection.Transport.Input;
        var firstPacketDeadlineTicks = Environment.TickCount64 + (long)FirstPacketTimeout.TotalMilliseconds;
        var peerCompleted = false;
        // One token for all reads: CancelAfter restarts the timer before each read.
        using var readTimeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                ReadResult result;

                try
                {
                    if (!clientData.IsFirstPacketParsed)
                    {
                        var remainingMs = firstPacketDeadlineTicks - Environment.TickCount64;
                        if (remainingMs <= 0)
                        {
                            break;
                        }

                        readTimeoutCts.CancelAfter(TimeSpan.FromMilliseconds(remainingMs));
                    }
                    else
                    {
                        // A connection that sends nothing (not even pings) for this long is closed: it would otherwise
                        // keep its socket and client data forever, for example after sending only the transport header.
                        readTimeoutCts.CancelAfter(IdleReadTimeout);
                    }

                    result = await input.ReadAsync(readTimeoutCts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                var buffer = result.Buffer;

                try
                {
                    if (result.IsCanceled)
                    {
                        break;
                    }

                    if (buffer.Length == 0)
                    {
                        if (result.IsCompleted)
                        {
                            peerCompleted = true;
                            break;
                        }

                        continue;
                    }

                    if (!clientManager.TryGetClientData(
                            connection.ConnectionId,
                            out _))
                    {
                        break;
                    }

                    if (!clientData.IsFirstPacketParsed)
                    {
                        // Waits (consumes nothing) until enough bytes are received to detect the transport.
                        messageParser.ProcessFirstUnencryptedPacket(
                            ref buffer,
                            clientData);
                    }

                    // A single read may contain several frames (sticky packets) or only a part of one;
                    // the parser returns false and leaves the remaining bytes in the pipe until more data arrives.
                    while (messageParser.TryParse(
                               ref buffer,
                               clientData,
                               out var mtpMessage))
                    {
                        await ProcessDataAsync(
                                mtpMessage,
                                clientData,
                                cancellationToken)
                            .ConfigureAwait(false);
                    }

                    if (result.IsCompleted)
                    {
                        if (!buffer.IsEmpty)
                        {
                            logger.ConnectionClosedWithUnprocessedBytes(clientData.ConnectionId, buffer.Length);
                        }

                        peerCompleted = true;
                        break;
                    }
                }
                finally
                {
                    input.AdvanceTo(
                        buffer.Start,
                        buffer.End);
                }
            }
        }
        catch (MtpTransportException ex)
        {
            // The byte stream cannot be resynchronized: close the connection.
            logger.ConnectionClosedOnTransportError(clientData.ConnectionId, ex.Message);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (IOException)
            when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException)
            when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.ReceivedDataProcessingFailed(ex, clientData.ConnectionId);
        }
        finally
        {
            try
            {
                await input.CompleteAsync()
                    .ConfigureAwait(false);
            }
            catch
            {
                // The transport may already be completed.
            }
        }

        return peerCompleted;
    }

    private async Task ProcessSendOutboundAsync(
        ClientData clientData,
        ConnectionContext connection,
        CancellationToken cancellationToken)
    {
        var queue = clientData.OutboundQueue;
        var output = connection.Transport.Output;

        try
        {
            while (await queue.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var pendingBytes = 0;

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
                                clientManager.UpdateAuthKeyId(clientData, response.AuthKeyId, clientData.ConnectionId);
                                var maxLength = clientDataSender.GetEncodedDataMaxLength(response.Data.Length);
                                var memory = output.GetMemory(maxLength);
                                var totalCount = clientDataSender.EncodeData(response, clientData, memory);
                                output.Advance(totalCount);
                                pendingBytes += totalCount;
                                break;
                            }
                            case OutboundMessageKind.Unencrypted:
                            {
                                var response = item.Unencrypted!;
                                var maxLength = clientDataSender.GetEncodedDataMaxLength(response.Data.Length);
                                var memory = output.GetMemory(maxLength);
                                var totalCount = clientDataSender.EncodeData(response, clientData, memory);
                                output.Advance(totalCount);
                                pendingBytes += totalCount;
                                break;
                            }
                            case OutboundMessageKind.QuickAck:
                            {
                                var memory = output.GetMemory(MtpMessageEncoder.MaxQuickAckLength);
                                var totalCount = clientDataSender.EncodeQuickAck(item.QuickAckToken, clientData, memory);
                                if (totalCount > 0)
                                {
                                    output.Advance(totalCount);
                                    pendingBytes += totalCount;
                                    logger.QuickAckSent(clientData.ConnectionId, item.QuickAckToken);
                                }

                                break;
                            }
                        }
                    }
                    finally
                    {
                        item.DisposeMemoryOwner();
                    }

                    if (pendingBytes >= OutboundFlushBatchThresholdBytes)
                    {
                        var flushResult = await output.FlushAsync(cancellationToken).ConfigureAwait(false);
                        pendingBytes = 0;
                        if (flushResult.IsCanceled || flushResult.IsCompleted)
                        {
                            return;
                        }
                    }
                }

                if (pendingBytes > 0)
                {
                    var flushResult = await output.FlushAsync(cancellationToken).ConfigureAwait(false);
                    if (flushResult.IsCanceled || flushResult.IsCompleted)
                    {
                        return;
                    }
                }
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (IOException)
            when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (ObjectDisposedException)
            when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private Task ProcessDataAsync(
        IMtpMessage mtpMessage,
        ClientData clientData,
        CancellationToken cancellationToken)
    {
        mtpMessage.ConnectionType =
            clientData.ConnectionType;

        mtpMessage.DcId =
            clientData.DcId;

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
            mtpMessage.ConnectionId =
                clientData.ConnectionId;

            mtpMessage.ClientIp =
                clientData.ClientIp;

            return messageDispatcher.DispatchAsync(
                mtpMessage,
                cancellationToken);
        }

        return Task.CompletedTask;
    }
}