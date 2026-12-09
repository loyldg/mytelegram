using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class MTProtoLoggerExtensions
{
    [LoggerMessage(LogLevel.Debug, "Unsupported protocol on the MTProto TCP port. FirstInt: {FirstInt:x8}", EventName = "UnsupportedProtocolOnMtprotoPort")]
    public static partial void UnsupportedProtocolOnMtprotoPort(this Microsoft.Extensions.Logging.ILogger logger, uint firstInt);

    [LoggerMessage(LogLevel.Debug, "Unknown obfuscated protocol tag. ProtocolTag: {ProtocolTag:x8}", EventName = "UnknownObfuscatedProtocolTag")]
    public static partial void UnknownObfuscatedProtocolTag(this Microsoft.Extensions.Logging.ILogger logger, uint protocolTag);

    [LoggerMessage(LogLevel.Debug, "Obfuscated transport detected. ProtocolType: {ProtocolType}, DcId: {DcId}", EventName = "ObfuscatedTransportDetected")]
    public static partial void ObfuscatedTransportDetected(this Microsoft.Extensions.Logging.ILogger logger, ProtocolType protocolType, short dcId);

    [LoggerMessage(LogLevel.Debug, "Unobfuscated transport detected. ProtocolType: {ProtocolType}", EventName = "UnobfuscatedTransportDetected")]
    public static partial void UnobfuscatedTransportDetected(this Microsoft.Extensions.Logging.ILogger logger, ProtocolType protocolType);

    [LoggerMessage(LogLevel.Debug, "Quick ack is not supported by the transport. ConnectionId: {ConnectionId}, ProtocolType: {ProtocolType}", EventName = "QuickAckNotSupported")]
    public static partial void QuickAckNotSupported(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, ProtocolType protocolType);

    [LoggerMessage(LogLevel.Trace, "Frame encoded. ConnectionId: {ConnectionId}, ProtocolType: {ProtocolType}, PayloadLength: {PayloadLength}, FrameLength: {FrameLength}", EventName = "FrameEncoded")]
    public static partial void FrameEncoded(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, ProtocolType protocolType, int payloadLength, int frameLength);

    [LoggerMessage(LogLevel.Debug, "Waiting for more bytes to detect the transport. ConnectionId: {ConnectionId}, Received: {Length}", EventName = "WaitingForTransportDetectionBytes")]
    public static partial void WaitingForTransportDetectionBytes(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, int length);

    [LoggerMessage(LogLevel.Debug, "Transport detected. ConnectionId: {ConnectionId}, ProtocolType: {ProtocolType}, Obfuscation: {Obfuscation}, Bytes: {Bytes}", EventName = "TransportDetected")]
    public static partial void TransportDetected(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, ProtocolType protocolType, bool obfuscation, int bytes);

    [LoggerMessage(LogLevel.Trace, "Partial frame received. ConnectionId: {ConnectionId}, FrameLength: {FrameLength}, Received: {Received}", EventName = "PartialFrameReceived")]
    public static partial void PartialFrameReceived(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, long frameLength, long received);

    [LoggerMessage(LogLevel.Trace, "Frame received. ConnectionId: {ConnectionId}, ProtocolType: {ProtocolType}, FrameLength: {FrameLength}, PayloadLength: {PayloadLength}, QuickAck: {QuickAck}", EventName = "FrameReceived")]
    public static partial void FrameReceived(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, ProtocolType protocolType, long frameLength, int payloadLength, bool quickAck);

    [LoggerMessage(LogLevel.Trace, "Padding removed. ConnectionId: {ConnectionId}, PaddingLength: {PaddingLength}", EventName = "PaddingRemoved")]
    public static partial void PaddingRemoved(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, int paddingLength);

    [LoggerMessage(LogLevel.Debug, "Quick ack requested for an unencrypted payload, ignored. ConnectionId: {ConnectionId}", EventName = "UnencryptedQuickAckIgnored")]
    public static partial void UnencryptedQuickAckIgnored(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId);

    [LoggerMessage(LogLevel.Debug, "Quick ack requested. ConnectionId: {ConnectionId}, ProtocolType: {ProtocolType}", EventName = "QuickAckRequested")]
    public static partial void QuickAckRequested(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, ProtocolType protocolType);

    [LoggerMessage(LogLevel.Information, "Invalid MTProto transport frame. ConnectionId: {ConnectionId}, ProtocolType: {ProtocolType}, Reason: {Reason}", EventName = "InvalidTransportFrame")]
    public static partial void InvalidTransportFrame(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, ProtocolType protocolType, string? reason);

}
