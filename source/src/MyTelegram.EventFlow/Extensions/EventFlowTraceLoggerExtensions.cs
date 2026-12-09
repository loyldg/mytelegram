using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class EventFlowTraceLoggerExtensions
{
    [LoggerMessage(LogLevel.Trace, "Storing events for the aggregate. EventCount: {UncommittedDomainEventsCount}, AggregateType: {AggregateType}, AggregateId: {Id}", EventName = "StoringAggregateEvents")]
    public static partial void StoringAggregateEvents(this Microsoft.Extensions.Logging.ILogger logger, int uncommittedDomainEventsCount, string? aggregateType, object? id);

    [LoggerMessage(LogLevel.Trace, "Fetching the snapshot from memory. AggregateType: {AggregateType}, AggregateId: {Id}", EventName = "FetchingSnapshotFromMemory")]
    public static partial void FetchingSnapshotFromMemory(this Microsoft.Extensions.Logging.ILogger logger, string? aggregateType, object? id);

    [LoggerMessage(LogLevel.Trace, "Fetching the snapshot. AggregateType: {AggregateType}, AggregateId: {Id}", EventName = "FetchingSnapshot")]
    public static partial void FetchingSnapshot(this Microsoft.Extensions.Logging.ILogger logger, string? aggregateType, object? id);

    [LoggerMessage(LogLevel.Trace, "No snapshot found. AggregateType: {AggregateType}, AggregateId: {Id}", EventName = "SnapshotNotFound")]
    public static partial void SnapshotNotFound(this Microsoft.Extensions.Logging.ILogger logger, string? aggregateType, object? id);

}
