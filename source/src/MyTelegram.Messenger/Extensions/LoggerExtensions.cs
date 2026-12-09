namespace MyTelegram.Messenger.Extensions;

public static partial class LoggerExtensions
{
    [LoggerMessage(LogLevel.Warning, "No handler was found to process the request. Skipping the request. Elapsed: {Elapsed}, CurrentCount: {CurrentCount}, Count: {Count}, HandlerName: {HandlerName}, UserId: {UserId}, AuthKeyId: {AuthKeyId}", EventName = "RequestHandlerNotFound")] public static partial void RequestHandlerNotFound(this ILogger logger, TimeSpan elapsed, int currentCount, int count, string handlerName, long userId, long authKeyId);

    [LoggerMessage(LogLevel.Warning, "Response is taking too long. Elapsed: {Elapsed}, UserId: {UserId}, Handler: {HandlerName}, Container: MsgContainer, CurrentCount: {CurrentCount}, Count: {Count}", EventName = "SlowRequestHandlerResponse")] public static partial void SlowRequestHandlerResponse(this ILogger logger, TimeSpan elapsed, long userId, int currentCount, int count, string? handlerName);

    [LoggerMessage(LogLevel.Information, "Request handler completed. Elapsed: {Elapsed}, UserId: {UserId}, Container: MsgContainer, CurrentCount: {CurrentCount}, Count: {Count}, Handler: {HandlerName}", EventName = "RequestHandlerCompleted")] public static partial void RequestHandlerCompleted(this ILogger logger, TimeSpan elapsed, long userId, int currentCount, int count, string? handlerName);

























}
