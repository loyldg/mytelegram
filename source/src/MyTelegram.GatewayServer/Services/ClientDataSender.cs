namespace MyTelegram.GatewayServer.Services;

public class ClientDataSender(
    IClientManager clientManager,
    ILogger<ClientDataSender> logger,
    IMessageQueueProcessor<ClientDisconnectedEvent> messageQueueProcessor,
    IMtpMessageEncoder messageEncoder)
    : IClientDataSender, ITransientDependency
{
    public Task SendAsync(UnencryptedMessageResponse data)
    {
        if (!clientManager.TryGetClientData(data.ConnectionId, out var d))
        {
            data.MemoryOwner?.Dispose();
            logger.CachedClientInfoNotFound(data.ConnectionId);
            return Task.CompletedTask;
        }

        if (!d.TryEnqueueOutbound(new OutboundMessageItem(data), out var isOverflow) && isOverflow)
        {
            logger.OutgoingQueueFull(d.ConnectionId);
            d.Abort();
        }

        return Task.CompletedTask;
    }

    public Task SendAsync(EncryptedMessageResponse data)
    {
        // Route strictly by ConnectionId; falling back to another connection of the same AuthKeyId
        // hides dead connections and causes duplicate pushes onto reconnected sockets.
        if (!clientManager.TryGetClientData(data.ConnectionId, out var d))
        {
            data.MemoryOwner?.Dispose();
            logger.CachedClientInfoNotFound2(data.ConnectionId, data.AuthKeyId);
            messageQueueProcessor.Enqueue(new ClientDisconnectedEvent(data.ConnectionId, data.AuthKeyId, 0), data.AuthKeyId);
            return Task.CompletedTask;
        }

        if (!d.TryEnqueueOutbound(new OutboundMessageItem(data), out var isOverflow) && isOverflow)
        {
            logger.OutgoingQueueFullWithAuthKey(d.ConnectionId, data.AuthKeyId);
            d.Abort();
        }

        return Task.CompletedTask;
    }

    public Task SendAsync(QuickAckEvent data)
    {
        // A quick ACK only makes sense on the connection that received the payload, so there is no
        // fallback to another connection of the same auth key.
        if (!clientManager.TryGetClientData(data.ConnectionId, out var d))
        {
            logger.QuickAckDropped(data.QuickAckToken, data.ConnectionId);
            return Task.CompletedTask;
        }

        var result = d.TransportState.QuickAck.TryAccept(data.QuickAckToken);
        if (result != QuickAckAcceptResult.Accepted)
        {
            logger.QuickAckRejected(data.QuickAckToken, result, data.ConnectionId);
            return Task.CompletedTask;
        }

        if (!d.TryEnqueueOutbound(new OutboundMessageItem(data.QuickAckToken), out var isOverflow) && isOverflow)
        {
            logger.OutgoingQueueFull(d.ConnectionId);
            d.Abort();
        }

        return Task.CompletedTask;
    }

    public int EncodeData(EncryptedMessageResponse data, ClientData d, Memory<byte> encodedBytes)
    {
        //if (d.AuthKeyId == 0)
        //{
        //    d.AuthKeyId = data.AuthKeyId;
        //}

        //if (!clientManager.ContainsAuthKey(data.AuthKeyId))
        //{
        //    clientManager.UpdateAuthKeyId(data.AuthKeyId,data.ConnectionId);
        //}

        return messageEncoder.Encode(d, data, encodedBytes.Span);
    }

    public int EncodeData(UnencryptedMessageResponse data, ClientData d, Memory<byte> encodedBytes)
    {
        return messageEncoder.Encode(d, data, encodedBytes.Span);
    }

    public int EncodeQuickAck(uint quickAckToken, ClientData d, Memory<byte> encodedBytes)
    {
        return messageEncoder.EncodeQuickAck(d, quickAckToken, encodedBytes.Span);
    }

    public async Task SendAsync(ReadOnlyMemory<byte> encodedBytes,
        ClientData clientData)
    {
        switch (clientData.ClientType)
        {
            case ClientType.Tcp:
                await clientData.ConnectionContext!.Transport.Output.WriteAsync(encodedBytes);
                await clientData.ConnectionContext!.Transport.Output.FlushAsync();
                break;

            case ClientType.WebSocket:
                await clientData.WebSocket!.SendAsync(encodedBytes, WebSocketMessageType.Binary, true, CancellationToken.None);

                break;
        }
    }

    public int GetEncodedDataMaxLength(int messageDataLength)
    {
        // Transport overhead: Abridged 1/4 | Intermediate 4 | Padded intermediate 4 + (0~15) | Full 12
        // plus the unencrypted header: authKeyId(8), messageId(8), messageDataLength(4), messageData
        return MtpMessageEncoder.MaxTransportOverhead + 8 + 8 + 4 + messageDataLength;
    }
}