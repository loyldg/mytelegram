namespace MyTelegram.Services.Extensions;

public static partial class LoggerExtensions
{
    private static readonly Func<ILogger, long, long, long, string, IDisposable?> RequestScope =
        LoggerMessage.DefineScope<long, long, long, string>(
            "UserId: {UserId}, ReqMsgId: {ReqMsgId}, AuthKeyId: {AuthKeyId}, ConnectionId: {ConnectionId}");

    /// <summary>
    /// Attaches the request identifiers to every log entry written while the request is processed.
    /// </summary>
    public static IDisposable? BeginRequestScope(this ILogger logger, long userId, long reqMsgId, long authKeyId,
        string connectionId)
    {
        return RequestScope(logger, userId, reqMsgId, authKeyId, connectionId);
    }

    [LoggerMessage(
        LogLevel.Information,
        "UserId: {UserId}, ReqMsgId: {ReqMsgId}, Handler: {HandlerName}, DeviceType: {DeviceType}, Layer: {Layer}, ElapsedMs: {ElapsedMs}",
        EventName = "UserRequestHandled")]
    public static partial void UserRequestHandled(
        this ILogger logger,
        long userId,
        long reqMsgId,
        string handlerName,
        DeviceType deviceType,
        int layer,
        double elapsedMs);

    [LoggerMessage(
        LogLevel.Debug,
        "Request details. UserId: {UserId}, ReqMsgId: {ReqMsgId}, Handler: {HandlerName}, ElapsedMs: {ElapsedMs}, Request: {@Request}, Response: {@Response}",
        EventName = "UserRequestDetails")]
    public static partial void UserRequestDetails(
        this ILogger logger,
        long userId,
        long reqMsgId,
        string handlerName,
        double elapsedMs,
        IObject request,
        IObject? response);

    [LoggerMessage(
        LogLevel.Information,
        "RPC error returned. Error: {ErrorCode} {ErrorMessage}, Handler: {HandlerName}, RequestType: {RequestType}, Request: {@Request}, RequestData: {@RequestData}",
        EventName = "RpcErrorReturnedToClient")]
    public static partial void RpcErrorReturnedToClient(
        this ILogger logger,
        int errorCode,
        string errorMessage,
        string? handlerName,
        string? requestType,
        IRequestInput request,
        IObject? requestData);

    [LoggerMessage(
        LogLevel.Error,
        "RPC error returned because of a server error. Error: {ErrorCode} {ErrorMessage}, Handler: {HandlerName}, RequestType: {RequestType}, Request: {@Request}   , RequestData: {@RequestData}",
        EventName = "ServerRpcErrorReturned")]
    public static partial void ServerRpcErrorReturned(
        this ILogger logger,
        Exception exception,
        int errorCode,
        string errorMessage,
        string? handlerName,
        string? requestType,
        IRequestInput request,
        IObject? requestData);

    [LoggerMessage(
        LogLevel.Debug,
        "Duplicate request ignored. Handler: {HandlerName}, UserId: {UserId}, ReqMsgId: {ReqMsgId}",
        EventName = "DuplicateRequestIgnored")]
    public static partial void DuplicateRequestIgnored(this ILogger logger, string? handlerName, long userId,
        long reqMsgId);

    [LoggerMessage(
        LogLevel.Warning,
        "Unsupported request. RequestType: {RequestType}, Handler: {HandlerName}, UserId: {UserId}, ReqMsgId: {ReqMsgId}, Error: {ErrorMessage}, RequestData: {@RequestData}",
        EventName = "UnsupportedRequest")]
    public static partial void UnsupportedRequest(this ILogger logger, string? requestType, string? handlerName,
        long userId, long reqMsgId, string errorMessage, IObject? requestData);

    [LoggerMessage(
        LogLevel.Warning,
        "Request failed with a domain error. Handler: {HandlerName}, RequestType: {RequestType}, UserId: {UserId}, ReqMsgId: {ReqMsgId}, AuthKeyId: {AuthKeyId}, RequestData: {@RequestData}",
        EventName = "RequestDomainError")]
    public static partial void RequestDomainError(this ILogger logger, Exception exception, string? handlerName,
        string? requestType, long userId, long reqMsgId, long authKeyId, IObject? requestData);

    [LoggerMessage(
        LogLevel.Error,
        "Failed to send the RPC error to the client. UserId: {UserId}, ReqMsgId: {ReqMsgId}, AuthKeyId: {AuthKeyId}",
        EventName = "RpcErrorSendFailed")]
    public static partial void RpcErrorSendFailed(this ILogger logger, Exception exception, long userId,
        long reqMsgId, long authKeyId);

    [LoggerMessage(LogLevel.Information, "All handlers created. Count: {Count}, Elapsed: {Elapsed}",
        EventName = "AllHandlersCreated")]
    public static partial void AllHandlersCreated(this ILogger logger, int count, TimeSpan elapsed);

    [LoggerMessage(LogLevel.Debug, "No handler is registered for the object. ObjectId: {ObjectId:x8}",
        EventName = "HandlerNotRegistered")]
    public static partial void HandlerNotRegistered(this ILogger logger, uint objectId);

    [LoggerMessage(LogLevel.Information,
        "New id block allocated. IdType: {IdType}, Key: {Key}, HighValue: {HighValue}",
        EventName = "IdBlockAllocated")]
    public static partial void IdBlockAllocated(this ILogger logger, IdType idType, long key, long highValue);

    [LoggerMessage(LogLevel.Error, "Failed to process the request queued by invokeAfterMsg. ReqMsgId: {ReqMsgId}",
        EventName = "InvokeAfterMsgFailed")]
    public static partial void InvokeAfterMsgFailed(this ILogger logger, Exception exception, long reqMsgId);

    [LoggerMessage(LogLevel.Error,
        "Serialized message data exceeds the allocated length. AllocatedLength: {AllocatedLength}, WrittenLength: {WrittenLength}, DataType: {DataType}, AuthKeyId: {AuthKeyId}, MessageId: {MessageId}",
        EventName = "SerializedDataLengthExceeded")]
    public static partial void SerializedDataLengthExceeded(this ILogger logger, int allocatedLength,
        int writtenLength, string dataType, long authKeyId, long messageId);

    [LoggerMessage(LogLevel.Warning,
        "A command queue shard is full ({Capacity} commands), commands wait for the executor. AggregateType: {AggregateType}, Waiting: {WaitingCount}",
        EventName = "QueuedCommandShardFull")]
    public static partial void QueuedCommandShardFull(this ILogger logger, string aggregateType, int capacity,
        long waitingCount);

    [LoggerMessage(LogLevel.Error,
        "Failed to execute the queued command. CommandType: {CommandType}, AggregateId: {AggregateId}, UserId: {UserId}, ReqMsgId: {ReqMsgId}",
        EventName = "QueuedCommandFailed")]
    public static partial void QueuedCommandFailed(this ILogger logger, Exception exception, string commandType,
        string aggregateId, long userId, long reqMsgId);

    [LoggerMessage(LogLevel.Debug,
        "RPC result cache entry removed. CacheCount: {CacheCount}, TotalCachedCount: {TotalCachedCount}",
        EventName = "RpcResultCacheEntryRemoved")]
    public static partial void RpcResultCacheEntryRemoved(this ILogger logger, int cacheCount, long totalCachedCount);

    [LoggerMessage(LogLevel.Information,
        "RPC result cache statistics. CacheCount: {CacheCount}, TotalCachedCount: {TotalCachedCount}",
        EventName = "RpcResultCacheStatistics")]
    public static partial void RpcResultCacheStatistics(this ILogger logger, int cacheCount, long totalCachedCount);

    [LoggerMessage(LogLevel.Error,
        "Failed to serialize the RPC result, an internal error is returned instead. ReqMsgId: {ReqMsgId}, ResultType: {ResultType}",
        EventName = "RpcResultSerializationFailed")]
    public static partial void RpcResultSerializationFailed(this ILogger logger, Exception exception, long reqMsgId,
        string? resultType);

    [LoggerMessage(LogLevel.Information, "Queue processor started. DataType: {DataType}",
        EventName = "QueueProcessorStarted")]
    public static partial void QueueProcessorStarted(this ILogger logger, string dataType);

    [LoggerMessage(LogLevel.Information, "Failed to fetch the web resource. Host: {Host}, Error: {Error}",
        EventName = "WebResourceFetchFailed")]
    public static partial void WebResourceFetchFailed(this ILogger logger, string? host, string error);
}
