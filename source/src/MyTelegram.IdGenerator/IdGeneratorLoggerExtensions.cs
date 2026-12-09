namespace MyTelegram.IdGenerator;

internal static partial class IdGeneratorLoggerExtensions
{
    [LoggerMessage(LogLevel.Error, "Failed to release idle id segments", EventName = "ReleaseIdleIdSegmentsFailed")]
    public static partial void ReleaseIdleIdSegmentsFailed(this ILogger logger, Exception exception);

    [LoggerMessage(LogLevel.Information, "Id segments released", EventName = "IdSegmentsReleased")]
    public static partial void IdSegmentsReleased(this ILogger logger);

    [LoggerMessage(LogLevel.Information, "Id counter created, idType={IdType} key={Key} floor={Floor} range=[{Start},{End}]", EventName = "IdCounterCreated")]
    public static partial void IdCounterCreated(this ILogger logger, IdType idType, long key, long floor, long start, long end);

    [LoggerMessage(LogLevel.Warning, "Reserve id segment is too slow, elapsed={Elapsed}ms idType={IdType} key={Key}", EventName = "ReserveIdSegmentIsTooSlow")]
    public static partial void ReserveIdSegmentIsTooSlow(this ILogger logger, long elapsed, IdType idType, long key);

    [LoggerMessage(LogLevel.Debug, "Release id segment, idType={IdType} key={Key} range=[{Start},{End}] released={Released}", EventName = "ReleaseIdSegment")]
    public static partial void ReleaseIdSegment(this ILogger logger, IdType idType, long key, long start, long end, bool released);

    [LoggerMessage(LogLevel.Warning, "Release id segment failed, idType={IdType} key={Key}", EventName = "ReleaseIdSegmentFailed")]
    public static partial void ReleaseIdSegmentFailed(this ILogger logger, Exception exception, IdType idType, long key);

    [LoggerMessage(LogLevel.Warning, "Notify abandoned id segment tail failed, idType={IdType} key={Key} range=[{Start},{End}]", EventName = "SegmentTailAbandonedNotifyFailed")]
    public static partial void SegmentTailAbandonedNotifyFailed(this ILogger logger, Exception exception, IdType idType, long key, long start, long end);

    [LoggerMessage(LogLevel.Information, "Legacy id counter found, idType={IdType} key={Key} legacyMax={LegacyMax}", EventName = "LegacyIdCounterFound")]
    public static partial void LegacyIdCounterFound(this ILogger logger, IdType idType, long key, long legacyMax);
}
