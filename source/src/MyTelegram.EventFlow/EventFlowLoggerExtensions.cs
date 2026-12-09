using Microsoft.Extensions.Logging;

namespace MyTelegram.EventFlow;

internal static partial class EventFlowLoggerExtensions
{
    [LoggerMessage(LogLevel.Error,
        "Subscriber failed to handle the domain event. SubscriberType: {SubscriberType}, EventType: {EventType}, EventId: {EventId}, AggregateId: {AggregateId}, ExceptionSwallowed: {ExceptionSwallowed}",
        EventName = "SubscriberDomainEventHandlingFailed")]
    public static partial void SubscriberDomainEventHandlingFailed(this ILogger logger, Exception exception,
        string subscriberType, Type eventType, string eventId, string aggregateId, bool exceptionSwallowed);

    [LoggerMessage(LogLevel.Debug, "No subscribers found for the domain event. EventType: {EventType}",
        EventName = "NoSubscribersFound")]
    public static partial void NoSubscribersFound(this ILogger logger, Type eventType);

    [LoggerMessage(LogLevel.Debug,
        "In-memory event store statistics. AggregateCount: {AggregateCount}, FirstAggregateId: {FirstAggregateId}, FirstAggregateExpiresAt: {FirstAggregateExpiresAt}, FirstAggregateVersion: {FirstAggregateVersion}, FirstAggregateEventCount: {FirstAggregateEventCount}",
        EventName = "InMemoryEventStoreStatistics")]
    public static partial void InMemoryEventStoreStatistics(this ILogger logger, int aggregateCount,
        string? firstAggregateId, long firstAggregateExpiresAt, int firstAggregateVersion, int firstAggregateEventCount);

    [LoggerMessage(LogLevel.Trace, "Deleted in-memory aggregate events. AggregateId: {AggregateId}, EventCount: {EventCount}, AggregateCount: {AggregateCount}",
        EventName = "InMemoryAggregateEventsDeleted")]
    public static partial void InMemoryAggregateEventsDeleted(this ILogger logger, string aggregateId, int eventCount,
        int aggregateCount);

    [LoggerMessage(LogLevel.Debug, "In-memory aggregate snapshot cache statistics. TotalCount: {TotalCount}",
        EventName = "SnapshotCacheStatistics")]
    public static partial void SnapshotCacheStatistics(this ILogger logger, long totalCount);
}
