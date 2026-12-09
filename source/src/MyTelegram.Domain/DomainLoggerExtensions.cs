namespace MyTelegram.Domain;

internal static partial class DomainLoggerExtensions
{
    [LoggerMessage(LogLevel.Trace, "Saga types to process for domain event {DomainEventType}: {SagaTypes}",
        EventName = "SagaTypesResolved")]
    public static partial void SagaTypesResolved(this ILogger logger, Type domainEventType, string sagaTypes);

    [LoggerMessage(LogLevel.Trace, "Saga locator {SagaLocatorType} returned null", EventName = "SagaNotLocated")]
    public static partial void SagaNotLocated(this ILogger logger, Type sagaLocatorType);

    [LoggerMessage(LogLevel.Trace, "Loading saga {SagaType} with ID {SagaId}", EventName = "SagaLoading")]
    public static partial void SagaLoading(this ILogger logger, Type sagaType, ISagaId sagaId);

    [LoggerMessage(LogLevel.Trace, "Saga {SagaType} is completed, skipping processing of {DomainEventType}",
        EventName = "SagaCompletedSkipped")]
    public static partial void SagaCompletedSkipped(this ILogger logger, Type sagaType, Type domainEventType);

    [LoggerMessage(LogLevel.Trace,
        "Saga {SagaType} isn't started yet and not started by {DomainEventType}, skipping",
        EventName = "SagaNotStartedSkipped")]
    public static partial void SagaNotStartedSkipped(this ILogger logger, Type sagaType, Type domainEventType);

    [LoggerMessage(LogLevel.Error,
        "Failed to process the domain event in the saga. SagaType: {SagaType}, SagaId: {SagaId}, DomainEventType: {DomainEventType}, EventId: {EventId}, AggregateId: {AggregateId}, UserId: {UserId}, ReqMsgId: {ReqMsgId}",
        EventName = "SagaDomainEventProcessingFailed")]
    public static partial void SagaDomainEventProcessingFailed(this ILogger logger, Exception exception, Type sagaType,
        string sagaId, Type domainEventType, string eventId, string aggregateId, long userId, long reqMsgId);

    [LoggerMessage(LogLevel.Warning,
        "Unsupported reply_to type of the channel message. ReplyToType: {ReplyToType}, ChannelId: {ChannelId}, MessageId: {MessageId}",
        EventName = "UnsupportedChannelMessageReplyTo")]
    public static partial void UnsupportedChannelMessageReplyTo(this ILogger logger, string replyToType,
        long channelId, int messageId);
}
