namespace MyTelegram.GatewayServer.Services;

public enum OutboundMessageKind : byte
{
    Encrypted,
    Unencrypted,
    QuickAck
}

public readonly struct OutboundMessageItem
{
    public OutboundMessageKind Kind { get; }
    public EncryptedMessageResponse? Encrypted { get; }
    public UnencryptedMessageResponse? Unencrypted { get; }
    public uint QuickAckToken { get; }
    public int ByteLength { get; }

    public OutboundMessageItem(EncryptedMessageResponse encrypted)
    {
        Kind = OutboundMessageKind.Encrypted;
        Encrypted = encrypted;
        ByteLength = encrypted.Data.Length;
    }

    public OutboundMessageItem(UnencryptedMessageResponse unencrypted)
    {
        Kind = OutboundMessageKind.Unencrypted;
        Unencrypted = unencrypted;
        ByteLength = unencrypted.Data.Length;
    }

    public OutboundMessageItem(uint quickAckToken)
    {
        Kind = OutboundMessageKind.QuickAck;
        QuickAckToken = quickAckToken;
        ByteLength = sizeof(uint);
    }

    public void DisposeMemoryOwner()
    {
        Encrypted?.MemoryOwner?.Dispose();
        Unencrypted?.MemoryOwner?.Dispose();
    }
}

public class ClientData : IClientData
{
    public ConnectionContext? ConnectionContext { get; set; }
    public WebSocket? WebSocket { get; set; }
    public ClientType ClientType { get; set; }
    public string ClientIp { get; set; } = null!;
    public long Seq { get; set; }

    /// <summary>
    /// Messages waiting to be written to a client that reads too slowly. When the count or byte cap is exceeded,
    /// the connection is closed so the client recovers missed updates with getDifference.
    /// </summary>
    public const int MaxQueuedEncryptedMessages = 1024;
    public const long MaxQueuedOutboundBytes = 16 * 1024 * 1024;

    private long _queuedOutboundBytes;

    /// <summary>
    /// Single outbound channel for all frame types (encrypted, unencrypted, quick ACK) so a single writer task
    /// encodes (advancing AES-CTR obfuscation and full transport seqno) and writes frames strictly in order.
    /// </summary>
    public Channel<OutboundMessageItem> OutboundQueue { get; } =
        Channel.CreateBounded<OutboundMessageItem>(new BoundedChannelOptions(MaxQueuedEncryptedMessages)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true
        });

    public const int MaxInboundAuthKeyIdsPerConnection = 8;

    private readonly Lock _inboundAuthKeyIdsSync = new();
    private HashSet<long>? _inboundAuthKeyIds;

    public ConcurrentDictionary<long, byte> AuthKeyIds { get; } = [];

    /// <summary>
    /// Tracks distinct inbound auth_key_ids seen on this connection
    /// to stop a single connection from spraying arbitrary random auth_key_ids downstream.
    /// </summary>
    /// <remarks>Written by the receive loop and read by the close callback, which may run concurrently.</remarks>
    public bool TryTrackInboundAuthKeyId(long authKeyId)
    {
        if (authKeyId == 0)
        {
            return true;
        }

        lock (_inboundAuthKeyIdsSync)
        {
            _inboundAuthKeyIds ??= new HashSet<long>(2);
            if (_inboundAuthKeyIds.Contains(authKeyId))
            {
                return true;
            }

            if (_inboundAuthKeyIds.Count >= MaxInboundAuthKeyIdsPerConnection)
            {
                return false;
            }

            _inboundAuthKeyIds.Add(authKeyId);
            return true;
        }
    }

    /// <summary>
    /// Auth key ids the session server must be told about when the connection closes: the keys answered on this
    /// connection plus the keys of inbound requests. The session server registers the connection when the first
    /// request arrives, so a connection that closes before any answer was written must still be reported.
    /// </summary>
    public HashSet<long> GetAuthKeyIdsToNotifyOnClose()
    {
        var result = new HashSet<long>();
        foreach (var authKeyId in AuthKeyIds.Keys)
        {
            result.Add(authKeyId);
        }

        if (AuthKeyId != 0)
        {
            result.Add(AuthKeyId);
        }

        lock (_inboundAuthKeyIdsSync)
        {
            if (_inboundAuthKeyIds != null)
            {
                result.UnionWith(_inboundAuthKeyIds);
            }
        }

        return result;
    }

    public bool TryEnqueueOutbound(in OutboundMessageItem item, out bool isOverflow)
    {
        var queuedBytes = Interlocked.Add(ref _queuedOutboundBytes, item.ByteLength);
        if (queuedBytes > MaxQueuedOutboundBytes)
        {
            Interlocked.Add(ref _queuedOutboundBytes, -item.ByteLength);
            item.DisposeMemoryOwner();
            isOverflow = true;
            return false;
        }

        if (!OutboundQueue.Writer.TryWrite(item))
        {
            Interlocked.Add(ref _queuedOutboundBytes, -item.ByteLength);
            item.DisposeMemoryOwner();
            isOverflow = OutboundQueue.Reader.Count >= MaxQueuedEncryptedMessages;
            return false;
        }

        isOverflow = false;
        return true;
    }

    public void ReleaseOutboundBytes(int byteLength)
    {
        Interlocked.Add(ref _queuedOutboundBytes, -byteLength);
    }

    public void CompleteAndDrainOutboundQueue()
    {
        OutboundQueue.Writer.TryComplete();
        while (OutboundQueue.Reader.TryRead(out var item))
        {
            ReleaseOutboundBytes(item.ByteLength);
            item.DisposeMemoryOwner();
        }
    }

    public MtpTransportState TransportState { get; } = new();
    public int DcId { get; set; }
    public ConnectionType ConnectionType { get; set; }
    public ProtocolType MtProtoType { get; set; }
    public bool IsFirstPacketParsed { get; set; }
    public byte[] SendKey { get; set; } = [];
    public byte[] ReceiveKey { get; set; } = [];
    public long AuthKeyId { get; set; }
    public string ConnectionId { get; set; } = null!;

    public void Abort()
    {
        switch (ClientType)
        {
            case ClientType.Tcp:
                ConnectionContext?.Abort();
                break;
            case ClientType.WebSocket:
                WebSocket?.Abort();
                break;
        }
    }
    public bool ObfuscationEnabled { get; set; }
    public byte[] SendIv { get; set; } = [];
    public byte[] ReceiveIv { get; set; } = [];
    public ulong ReceiveCount { get; set; }
    public ulong SendCount { get; set; }
}