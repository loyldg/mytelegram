using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class RabbitMqLoggerExtensions
{
    [LoggerMessage(LogLevel.Trace, "Publishing the event to RabbitMQ. EventName: {EventName}", EventName = "RabbitMqEventPublishing")]
    public static partial void RabbitMqEventPublishing(this Microsoft.Extensions.Logging.ILogger logger, string? eventName);

    [LoggerMessage(LogLevel.Warning, "Failed to process the RabbitMQ message, retrying. EventName: {EventName}, Attempt: {Attempt}, MaxRetries: {MaxRetries}", EventName = "RabbitMqMessageRetrying")]
    public static partial void RabbitMqMessageRetrying(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? eventName, int attempt, int maxRetries);

    [LoggerMessage(LogLevel.Error, "Failed to process the RabbitMQ message after all retries, the message is nacked. EventName: {EventName}, MaxRetries: {MaxRetries}, DeliveryTag: {DeliveryTag}", EventName = "RabbitMqMessageFailed")]
    public static partial void RabbitMqMessageFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? eventName, int maxRetries, ulong deliveryTag);

    [LoggerMessage(LogLevel.Warning, "Failed to {Action} the RabbitMQ delivery. DeliveryTag: {DeliveryTag}", EventName = "RabbitMqDeliveryActionFailed")]
    public static partial void RabbitMqDeliveryActionFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception, string? action, ulong deliveryTag);

    [LoggerMessage(LogLevel.Trace, "Processing the RabbitMQ event. EventName: {EventName}", EventName = "RabbitMqEventProcessing")]
    public static partial void RabbitMqEventProcessing(this Microsoft.Extensions.Logging.ILogger logger, string? eventName);

    [LoggerMessage(LogLevel.Error, "Unable to resolve the event type, the message is dropped. EventName: {EventName}, Count: {Count}", EventName = "RabbitMqEventTypeNotResolved")]
    public static partial void RabbitMqEventTypeNotResolved(this Microsoft.Extensions.Logging.ILogger logger, string? eventName, int count);

    [LoggerMessage(LogLevel.Information, "Starting the RabbitMQ connection", EventName = "RabbitMqConnectionStarting")]
    public static partial void RabbitMqConnectionStarting(this Microsoft.Extensions.Logging.ILogger logger);

    [LoggerMessage(LogLevel.Warning, "RabbitMQ consumer channel error", EventName = "RabbitMqConsumerChannelError")]
    public static partial void RabbitMqConsumerChannelError(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Information, "RabbitMQ connection created. Queue: {QueueName}, Bindings: {Bindings}, Prefetch: {Prefetch}, Concurrency: {Concurrency}", EventName = "RabbitMqConnectionCreated")]
    public static partial void RabbitMqConnectionCreated(this Microsoft.Extensions.Logging.ILogger logger, string? queueName, int bindings, ushort prefetch, int concurrency);

    [LoggerMessage(LogLevel.Warning, "Failed to start the RabbitMQ connection, retrying in 2s", EventName = "RabbitMqConnectionStartFailed")]
    public static partial void RabbitMqConnectionStartFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Warning, "Failed to cancel the RabbitMQ consumer during shutdown", EventName = "RabbitMqConsumerCancelFailed")]
    public static partial void RabbitMqConsumerCancelFailed(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Warning, "Timed out waiting for RabbitMQ delivery workers to drain", EventName = "RabbitMqDeliveryWorkersDrainTimedOut")]
    public static partial void RabbitMqDeliveryWorkersDrainTimedOut(this Microsoft.Extensions.Logging.ILogger logger, global::System.Exception exception);

    [LoggerMessage(LogLevel.Error, "Cannot find the event data serializer. Type: {Type}", EventName = "RabbitMqEventSerializerNotFound")]
    public static partial void RabbitMqEventSerializerNotFound(this Microsoft.Extensions.Logging.ILogger logger, string? type);

}
