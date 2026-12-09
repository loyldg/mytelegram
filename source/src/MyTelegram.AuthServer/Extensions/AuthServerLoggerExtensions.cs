using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class AuthServerLoggerExtensions
{
    [LoggerMessage(LogLevel.Information, "MyTelegram auth server started", EventName = "AuthServerStarted")]
    public static partial void AuthServerStarted(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Warning, "Cannot find a handler for the unencrypted message. ObjectId: {ObjectId:x8}, ConnectionId: {ConnectionId}", EventName = "UnencryptedHandlerNotFound")]
    public static partial void UnencryptedHandlerNotFound(this Microsoft.Extensions.Logging.ILogger logger, uint objectId, string? connectionId);

    [LoggerMessage(LogLevel.Trace, "Processing unencrypted message. ConnectionId: {ConnectionId}, ObjectId: {ObjectId:x8}, Handler: {Handler}, ReqMsgId: {ReqMsgId}", EventName = "ProcessingUnencryptedMessage")]
    public static partial void ProcessingUnencryptedMessage(this Microsoft.Extensions.Logging.ILogger logger, string? connectionId, uint objectId, string? handler, long reqMsgId);

    [LoggerMessage(LogLevel.Warning, "Failed to process the handshake request. ConnectionId: {ConnectionId}, ReqMsgId: {ReqMsgId}, ObjectId: {ObjectId:x8}", EventName = "HandshakeRequestFailed")]
    public static partial void HandshakeRequestFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? connectionId, long reqMsgId, uint objectId);

    [LoggerMessage(LogLevel.Trace, "Unencrypted message processed. ReqMsgId: {ReqMsgId}", EventName = "UnencryptedMessageProcessed")]
    public static partial void UnencryptedMessageProcessed(this Microsoft.Extensions.Logging.ILogger logger, long reqMsgId);

    [LoggerMessage(LogLevel.Warning, "Failed to send the transport error. ConnectionId: {ConnectionId}", EventName = "TransportErrorSendFailed")]
    public static partial void TransportErrorSendFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? connectionId);

    [LoggerMessage(LogLevel.Warning, "Handshake rate limit exceeded, requests are dropped. ClientKey: {ClientKey}", EventName = "HandshakeRateLimitExceeded")]
    public static partial void HandshakeRateLimitExceeded(this Microsoft.Extensions.Logging.ILogger logger, string? clientKey);

    [LoggerMessage(LogLevel.Debug, "Legacy (non RSA_PAD) p_q_inner_data accepted", EventName = "LegacyPqInnerDataAccepted")]
    public static partial void LegacyPqInnerDataAccepted(this Microsoft.Extensions.Logging.ILogger logger);

}
