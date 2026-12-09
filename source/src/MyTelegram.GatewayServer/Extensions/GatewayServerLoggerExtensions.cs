using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class GatewayServerLoggerExtensions
{
    [LoggerMessage(LogLevel.Warning, "Outgoing queue of the connection is full, closing the connection. ConnectionId: {ConnectionId}", EventName = "OutgoingQueueFull")]
    public static partial void OutgoingQueueFull(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId);

    [LoggerMessage(LogLevel.Warning, "Outgoing queue of the connection is full, closing the connection. ConnectionId: {ConnectionId}, AuthKeyId: {AuthKeyId}", EventName = "OutgoingQueueFullWithAuthKey")]
    public static partial void OutgoingQueueFullWithAuthKey(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, long authKeyId);

    [LoggerMessage(LogLevel.Debug, "Quick ack dropped, the connection is closed. ConnectionId: {ConnectionId}, QuickAckToken: {QuickAckToken:x8}", EventName = "QuickAckDropped")]
    public static partial void QuickAckDropped(this Microsoft.Extensions.Logging.ILogger logger, uint quickAckToken, string? connectionId);

    [LoggerMessage(LogLevel.Debug, "Quick ack dropped. ConnectionId: {ConnectionId}, QuickAckToken: {QuickAckToken:x8}, Reason: {Reason}", EventName = "QuickAckRejected")]
    public static partial void QuickAckRejected(this Microsoft.Extensions.Logging.ILogger logger, uint quickAckToken, QuickAckAcceptResult reason, string? connectionId);

    [LoggerMessage(LogLevel.Debug, "Pending quick ack requests discarded on close. ConnectionId: {ConnectionId}, Count: {Count}", EventName = "PendingQuickAcksDiscarded")]
    public static partial void PendingQuickAcksDiscarded(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, int count);

    [LoggerMessage(LogLevel.Error, "Connection worker failed. ConnectionId: {ConnectionId}", EventName = "ConnectionWorkerFailed")]
    public static partial void ConnectionWorkerFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? connectionId);

    [LoggerMessage(LogLevel.Debug, "Connection closed by the client with unprocessed bytes. ConnectionId: {ConnectionId}, Count: {Count}", EventName = "ConnectionClosedWithUnprocessedBytes")]
    public static partial void ConnectionClosedWithUnprocessedBytes(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, long count);

    [LoggerMessage(LogLevel.Information, "Closing the connection because of an MTProto transport error. ConnectionId: {ConnectionId}, Error: {Message}", EventName = "ConnectionClosedOnTransportError")]
    public static partial void ConnectionClosedOnTransportError(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, string? message);

    [LoggerMessage(LogLevel.Error, "Failed to process received data, closing the connection. ConnectionId: {ConnectionId}", EventName = "ReceivedDataProcessingFailed")]
    public static partial void ReceivedDataProcessingFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? connectionId);

    [LoggerMessage(LogLevel.Debug, "Quick ack sent. ConnectionId: {ConnectionId}, QuickAckToken: {QuickAckToken:x8}", EventName = "QuickAckSent")]
    public static partial void QuickAckSent(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, uint quickAckToken);

    [LoggerMessage(LogLevel.Debug, "Too many pending quick ack requests, the request is ignored. ConnectionId: {ConnectionId}", EventName = "TooManyPendingQuickAcks")]
    public static partial void TooManyPendingQuickAcks(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId);

    [LoggerMessage(LogLevel.Debug, "WebSocket receive loop ended with an error. ConnectionId: {ConnectionId}", EventName = "WebSocketReceiveLoopFailed")]
    public static partial void WebSocketReceiveLoopFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? connectionId);

    [LoggerMessage(LogLevel.Debug, "WebSocket send loop ended with an error. ConnectionId: {ConnectionId}", EventName = "WebSocketSendLoopFailed")]
    public static partial void WebSocketSendLoopFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? connectionId);

    [LoggerMessage(LogLevel.Information, "Closing the WebSocket because of an MTProto transport error. ConnectionId: {ConnectionId}, Error: {Message}", EventName = "WebSocketClosedOnTransportError")]
    public static partial void WebSocketClosedOnTransportError(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, string? message);

    [LoggerMessage(LogLevel.Error, "Failed to process WebSocket data, closing the connection. ConnectionId: {ConnectionId}", EventName = "WebSocketDataProcessingFailed")]
    public static partial void WebSocketDataProcessingFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? connectionId);

}
