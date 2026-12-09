using Microsoft.Extensions.Logging;

#nullable enable

namespace MyTelegram;

internal static partial class EventFlowMongoDbLoggerExtensions
{
    [LoggerMessage(LogLevel.Trace, "Finding read models. ReadModel: {ReadModel}, Filter: {Filter}, Collection: {RootCollectionName}", EventName = "FindingReadModels")]
    public static partial void FindingReadModels(this Microsoft.Extensions.Logging.ILogger logger, string? readModel, object? filter, global::EventFlow.MongoDB.ValueObjects.RootCollectionName? rootCollectionName);

}
