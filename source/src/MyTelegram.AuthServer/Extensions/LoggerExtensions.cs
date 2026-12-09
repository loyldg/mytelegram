using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace MyTelegram.AuthServer.Extensions;

public static partial class LoggerExtensions
{
    [LoggerMessage(LogLevel.Debug, "Handshake step 1 (req_pq) handled. ConnectionId: {ConnectionId}, ReqMsgId: {ReqMsgId}", EventName = "ReqPqHandlerStep1")]
    public static partial void HandshakeStep1(this ILogger logger, string connectionId, long reqMsgId);

    [LoggerMessage(
        LogLevel.Debug,
        "Handshake step 1 (req_pq_multi) handled. ConnectionId: {ConnectionId}, ReqMsgId: {ReqMsgId}, ElapsedMs: {ElapsedMs}",
        EventName = "ReqPqMultiHandlerStep1")]
    public static partial void HandshakeReqMultiStep1(
        this ILogger logger,
        string connectionId,
        long reqMsgId,
        double elapsedMs);


    [LoggerMessage(LogLevel.Debug, "Handshake step 2 (req_DH_params) handled. ConnectionId: {ConnectionId}, ReqMsgId: {ReqMsgId}", EventName = "ReqDhParamsHandlerStep2")]
    public static partial void HandshakeStep2(this ILogger logger, string connectionId, long reqMsgId);

    [LoggerMessage(
        LogLevel.Information,
        "Handshake completed, auth key created. AuthKeyType: {AuthKeyType}, ConnectionId: {ConnectionId}, AuthKeyId: {AuthKeyId}, ReqMsgId: {ReqMsgId}, MediaOnly: {MediaOnly}",
        EventName = "AuthKeyCreatedStep3")]
    public static partial void HandshakeStep3(
        this ILogger logger,
        string authKeyType,
        string connectionId,
        long authKeyId,
        long reqMsgId,
        bool mediaOnly);

    [LoggerMessage(LogLevel.Warning, "The default private key is being used. The default key is publicly available in the MyTelegram open-source project. For security reasons, configure your own private key and replace the client's public key.", EventName = "DefaultPrivateKeyDetected")]
    public static partial void DefaultPrivateKeyDetected(this ILogger logger);

    // The handshake request fails afterwards and is logged with the connection id by UnencryptedMessageHandler
    [LoggerMessage(LogLevel.Debug, "p_q_inner_data SHA-1 hash mismatch", EventName = "PQInnerDataSha1HashMismatch")] public static partial void PqInnerDataSha1HashMismatch(this ILogger logger);

    [LoggerMessage(LogLevel.Debug, "client_DH_inner_data SHA-1 hash mismatch", EventName = "AnswerSha1HashMismatch")] public static partial void AnswerSha1HashMismatch(this ILogger logger);
    [LoggerMessage(LogLevel.Debug, "Failed to deserialize p_q_inner_data", EventName = "PqInnerDataDeserializationFailed")]
    public static partial void PqInnerDataDeserializationFailed(this ILogger logger, Exception exception);
}
