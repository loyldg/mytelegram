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

    [LoggerMessage(LogLevel.Warning,
        "Queued items were dropped because the queue is full. DataType: {DataType}, DroppedCount: {DroppedCount}",
        EventName = "QueuedItemsDropped")]
    public static partial void QueuedItemsDropped(this ILogger logger, string dataType, long droppedCount);

    [LoggerMessage(LogLevel.Warning,
        "A queue shard is full ({Capacity} items), producers wait for the consumer. DataType: {DataType}, Waiting: {WaitingCount}",
        EventName = "QueueShardFull")]
    public static partial void QueueShardFull(this ILogger logger, string dataType, int capacity, long waitingCount);

    [LoggerMessage(LogLevel.Warning,
        "No permit was free within {MaxWait}, the item is dropped. DataType: {DataType}, QueueKey: {QueueKey}",
        EventName = "QueuedItemEnqueueTimedOut")]
    public static partial void QueuedItemEnqueueTimedOut(this ILogger logger, string dataType, string queueKey,
        TimeSpan maxWait);

    [LoggerMessage(LogLevel.Debug,
        "Failed to process the queued item, the exception was logged where it was thrown. DataType: {DataType}, QueueKey: {QueueKey}",
        EventName = "QueuedItemProcessingFailedAlreadyLogged")]
    public static partial void QueuedItemProcessingFailedAlreadyLogged(this ILogger logger, string dataType,
        string? queueKey);
}
