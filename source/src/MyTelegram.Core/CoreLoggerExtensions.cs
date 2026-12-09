using Microsoft.Extensions.Logging;

namespace MyTelegram.Core;

internal static partial class CoreLoggerExtensions
{
    [LoggerMessage(LogLevel.Error, "Failed to release idle queues. DataType: {DataType}",
        EventName = "IdleQueueReleaseFailed")]
    public static partial void IdleQueueReleaseFailed(this ILogger logger, Exception exception, string dataType);

    [LoggerMessage(LogLevel.Error, "Failed to process the queued item. DataType: {DataType}, QueueKey: {QueueKey}",
        EventName = "QueuedItemProcessingFailed")]
    public static partial void QueuedItemProcessingFailed(this ILogger logger, Exception exception, string dataType,
        string? queueKey);

    [LoggerMessage(LogLevel.Debug,
        "Failed to process the queued item, the exception was logged where it was thrown. DataType: {DataType}, QueueKey: {QueueKey}",
        EventName = "QueuedItemProcessingFailedAlreadyLogged")]
    public static partial void QueuedItemProcessingFailedAlreadyLogged(this ILogger logger, string dataType,
        string? queueKey);
}
