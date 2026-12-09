using MongoDB.Bson;
using MongoDB.Driver;
using MyTelegram.EventFlow.MongoDB;

namespace MyTelegram.IdGenerator;

/// <summary>
/// Id counters in the collection <c>id_counters</c>: one document per (id type, key) holding the max reserved value.
/// A new counter also takes the values handed out by the legacy HiLo generator (<c>eventflow.counter</c>) into account,
/// so ids issued before the migration are never issued again.
/// </summary>
public sealed class MongoDbIdRangeStore : IIdRangeStore
{
    private const string CollectionName = "id_counters";
    private const string LegacyCollectionName = "eventflow.counter";
    private const string MaxFieldName = "max";
    private const string LegacySeqFieldName = "seq";
    private const int DuplicateKeyErrorCode = 11000;
    private const int LegacyBlockSize = 1000;

    private readonly IMongoCollection<BsonDocument> _counters;
    private readonly IMongoCollection<BsonDocument> _legacyCounters;
    private readonly IMongoCollection<BsonDocument>? _legacyEventStoreCounters;
    private readonly ILogger<MongoDbIdRangeStore> _logger;

    public MongoDbIdRangeStore(
        DefaultReadModelMongoDbContext readModelMongoDbContext,
        ILogger<MongoDbIdRangeStore> logger,
        DefaultEventStoreMongoDbContext? eventStoreMongoDbContext = null)
        : this(readModelMongoDbContext.GetDatabase(), logger, eventStoreMongoDbContext?.GetDatabase())
    {
    }

    internal MongoDbIdRangeStore(
        IMongoDatabase database,
        ILogger<MongoDbIdRangeStore> logger,
        IMongoDatabase? legacyEventStoreDatabase = null)
    {
        _counters = database.GetCollection<BsonDocument>(CollectionName);
        _legacyCounters = database.GetCollection<BsonDocument>(LegacyCollectionName);
        _legacyEventStoreCounters = legacyEventStoreDatabase != null &&
                                    !string.Equals(legacyEventStoreDatabase.DatabaseNamespace.DatabaseName,
                                        database.DatabaseNamespace.DatabaseName,
                                        StringComparison.Ordinal)
            ? legacyEventStoreDatabase.GetCollection<BsonDocument>(LegacyCollectionName)
            : null;
        _logger = logger;
    }

    public async Task<IdRange?> TryReserveAsync(IdType idType, long key, int count, CancellationToken cancellationToken = default)
    {
        var document = await _counters.FindOneAndUpdateAsync(
            GetIdFilter(idType, key),
            Builders<BsonDocument>.Update.Inc(MaxFieldName, (long)count),
            new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = false, ReturnDocument = ReturnDocument.After },
            cancellationToken);

        return document == null ? null : ToRange(document, count);
    }

    public async Task<IdRange> ReserveAsync(IdType idType, long key, int count, long floor, CancellationToken cancellationToken = default)
    {
        floor = Math.Max(floor, await GetLegacyMaxAsync(idType, key, floor, cancellationToken));

        // max = max(ifNull(max, 0), floor) + count, in one atomic update
        var stage = new BsonDocument("$set", new BsonDocument(MaxFieldName, new BsonDocument("$add", new BsonArray
        {
            new BsonDocument("$max", new BsonArray
            {
                new BsonDocument("$ifNull", new BsonArray { "$" + MaxFieldName, 0L }),
                floor
            }),
            (long)count
        })));
        var update = Builders<BsonDocument>.Update.Pipeline(PipelineDefinition<BsonDocument, BsonDocument>.Create(stage));
        var updateOptions = new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After };

        try
        {
            var document = await _counters.FindOneAndUpdateAsync(GetIdFilter(idType, key), update, updateOptions, cancellationToken);
            return ToRange(document, count);
        }
        catch (MongoCommandException ex) when (ex.Code == DuplicateKeyErrorCode)
        {
            // A concurrent upsert created the document first, the update now applies to it
            var document = await _counters.FindOneAndUpdateAsync(GetIdFilter(idType, key), update, updateOptions, cancellationToken);
            return ToRange(document, count);
        }
    }

    public async Task<bool> TryReleaseAsync(IdType idType, long key, long expectedMax, long newMax, CancellationToken cancellationToken = default)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            GetIdFilter(idType, key),
            Builders<BsonDocument>.Filter.Eq(MaxFieldName, expectedMax));
        var result = await _counters.UpdateOneAsync(filter,
            Builders<BsonDocument>.Update.Set(MaxFieldName, newMax),
            cancellationToken: cancellationToken);

        return result.ModifiedCount == 1;
    }

    /// <summary>
    /// Upper bound of the raw values handed out by the legacy generator for this key, 0 when it never issued any.
    /// </summary>
    private async Task<long> GetLegacyMaxAsync(IdType idType, long key, long readModelFloor, CancellationToken cancellationToken)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("_id", $"{idType}-{key}");
        var blockSize = LegacyBlockSize;
        var legacyMax = await ReadLegacyCounterMaxAsync(_legacyCounters, filter, blockSize, cancellationToken);
        if (_legacyEventStoreCounters != null)
        {
            legacyMax = Math.Max(legacyMax,
                await ReadLegacyCounterMaxAsync(_legacyEventStoreCounters, filter, blockSize, cancellationToken));
        }

        // The legacy generator started these types from the read model max without reserving that block in the counter,
        // it could hand out values up to the next block boundary
        if (readModelFloor > 0 && idType is IdType.MessageId or IdType.UserId or IdType.UserSequence or IdType.ChannelId
                or IdType.ChannelSequence)
        {
            legacyMax = Math.Max(legacyMax, (readModelFloor / blockSize + 1) * blockSize + 1);
        }

        if (legacyMax > 0)
        {
            _logger.LegacyIdCounterFound(idType, key, legacyMax);
        }

        return legacyMax;
    }

    private static async Task<long> ReadLegacyCounterMaxAsync(
        IMongoCollection<BsonDocument> collection,
        FilterDefinition<BsonDocument> filter,
        int blockSize,
        CancellationToken cancellationToken)
    {
        var legacyCounter = await collection
            .Find(filter)
            .FirstOrDefaultAsync(cancellationToken);

        if (legacyCounter != null && legacyCounter.TryGetValue(LegacySeqFieldName, out var seq))
        {
            // The block of the high value n covered [(n - 1) * blockSize + 1, n * blockSize]
            return seq.ToInt64() * blockSize;
        }

        return 0L;
    }

    private static FilterDefinition<BsonDocument> GetIdFilter(IdType idType, long key)
    {
        return Builders<BsonDocument>.Filter.Eq("_id", $"{idType}:{key}");
    }

    private static IdRange ToRange(BsonDocument document, int count)
    {
        var max = document[MaxFieldName].ToInt64();
        return new IdRange(max - count + 1, max);
    }
}
