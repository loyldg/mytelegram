using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using MyTelegram.EventFlow.MongoDB;

namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Update log in the collections <c>update_log</c> (one document per entry, unique by box and pts, removed by a TTL
/// index on <c>ExpireAt</c>) and <c>update_boxes</c> (floor and committed pts of each box, never removed).
/// </summary>
public sealed class MongoDbUpdateLogStore : IUpdateLogStore
{
    private const string EntryCollectionName = "update_log";
    private const string BoxCollectionName = "update_boxes";
    private const string BoxTypeFieldName = "boxType";
    private const string OwnerIdFieldName = "ownerId";
    private const string FloorPtsFieldName = "floorPts";
    private const string CommittedPtsFieldName = "committedPts";
    private const string LastCommitDateFieldName = "lastCommitDate";
    private const string CreatedAtFieldName = "createdAt";

    private readonly IMongoCollection<UpdateLogDocument> _entries;
    private readonly IMongoCollection<BsonDocument> _boxes;
    private readonly Lock _createIndexesLock = new();
    private Task? _createIndexesTask;

    public MongoDbUpdateLogStore(DefaultReadModelMongoDbContext mongoDbContext)
        : this(mongoDbContext.GetDatabase())
    {
    }

    internal MongoDbUpdateLogStore(IMongoDatabase database)
    {
        _entries = database.GetCollection<UpdateLogDocument>(EntryCollectionName);
        _boxes = database.GetCollection<BsonDocument>(BoxCollectionName);
    }

    public async Task<UpdateLogInsertResult> TryInsertAsync(UpdateLogEntry entry, CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        try
        {
            await _entries.InsertOneAsync(UpdateLogDocument.FromEntry(entry), cancellationToken: cancellationToken);
            return UpdateLogInsertResult.Inserted;
        }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        {
            var existing = await _entries.Find(BoxFilter(entry.Box) & Builders<UpdateLogDocument>.Filter.Eq(p => p.Pts, entry.Pts))
                .FirstOrDefaultAsync(cancellationToken);
            if (existing == null)
            {
                // Deleted right after the conflict (a writer backing off), the pts is still not usable for this entry
                return new UpdateLogInsertResult(new UpdateLogEntry
                {
                    Box = entry.Box, Pts = entry.Pts, PtsCount = entry.PtsCount, Type = UpdateLogEntryType.Void
                });
            }

            return new UpdateLogInsertResult(existing.ToEntry());
        }
    }

    public async Task<IReadOnlyList<UpdateLogEntry>> GetEntriesAsync(UpdateBoxKey box, int afterPts, int limit,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var filter = BoxFilter(box) & Builders<UpdateLogDocument>.Filter.Gt(p => p.Pts, afterPts);
        var documents = await _entries.Find(filter)
            .SortBy(p => p.Pts)
            .Limit(limit)
            .ToListAsync(cancellationToken);

        // The TTL monitor removes expired documents with a delay
        var now = DateTime.UtcNow;
        return documents.Where(p => p.ExpireAt > now).Select(p => p.ToEntry()).ToList();
    }

    public async Task<IReadOnlyList<UpdateLogEntry>> GetOverlappingEntriesAsync(UpdateBoxKey box, int ptsStart, int pts,
        int maxPtsCount, CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var filterBuilder = Builders<UpdateLogDocument>.Filter;
        // An entry covers at most maxPtsCount pts, so an overlapping entry ends before pts + maxPtsCount
        var filter = BoxFilter(box) &
                     filterBuilder.Gte(p => p.Pts, ptsStart) &
                     filterBuilder.Lt(p => p.Pts, pts > int.MaxValue - maxPtsCount ? int.MaxValue : pts + maxPtsCount) &
                     filterBuilder.Lte(p => p.PtsStart, pts);
        var documents = await _entries.Find(filter).SortBy(p => p.Pts).ToListAsync(cancellationToken);

        return documents.Select(p => p.ToEntry()).ToList();
    }

    public Task DeleteEntryAsync(UpdateBoxKey box, int pts, UpdateLogEntryType type, string? sourceId,
        CancellationToken cancellationToken = default)
    {
        var filterBuilder = Builders<UpdateLogDocument>.Filter;
        var filter = BoxFilter(box) &
                     filterBuilder.Eq(p => p.Pts, pts) &
                     filterBuilder.Eq(p => p.Type, type) &
                     filterBuilder.Eq(p => p.SourceId, sourceId);

        return _entries.DeleteOneAsync(filter, cancellationToken);
    }

    public async Task<UpdateLogEntry?> FindBySourceIdAsync(UpdateBoxKey box, string sourceId,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var filterBuilder = Builders<UpdateLogDocument>.Filter;
        var document = await _entries
            .Find(BoxFilter(box) & filterBuilder.Eq(p => p.SourceId, sourceId) &
                  filterBuilder.Eq(p => p.Type, UpdateLogEntryType.Updates))
            .FirstOrDefaultAsync(cancellationToken);

        return document?.ToEntry();
    }

    public async Task<UpdateBoxState?> GetBoxAsync(UpdateBoxKey box, CancellationToken cancellationToken = default)
    {
        var document = await _boxes.Find(BoxIdFilter(box)).FirstOrDefaultAsync(cancellationToken);

        return document == null ? null : ToBox(document);
    }

    public async Task<IReadOnlyList<UpdateBoxState>> GetBoxesAsync(IReadOnlyCollection<UpdateBoxKey> boxes,
        CancellationToken cancellationToken = default)
    {
        if (boxes.Count == 0)
        {
            return [];
        }

        var documents = await _boxes.Find(Builders<BsonDocument>.Filter.In("_id", boxes.Select(GetBoxId)))
            .ToListAsync(cancellationToken);

        return documents.Select(ToBox).ToList();
    }

    public async Task<UpdateBoxState> CreateBoxAsync(UpdateBoxKey box, int floorPts, long createdAt,
        CancellationToken cancellationToken = default)
    {
        var update = Builders<BsonDocument>.Update
            .SetOnInsert(BoxTypeFieldName, (int)box.Type)
            .SetOnInsert(OwnerIdFieldName, box.OwnerId)
            .SetOnInsert(FloorPtsFieldName, floorPts)
            .SetOnInsert(CommittedPtsFieldName, floorPts)
            .SetOnInsert(LastCommitDateFieldName, 0)
            .SetOnInsert(CreatedAtFieldName, createdAt);
        var updateOptions = new FindOneAndUpdateOptions<BsonDocument> { IsUpsert = true, ReturnDocument = ReturnDocument.After };

        try
        {
            return ToBox(await _boxes.FindOneAndUpdateAsync(BoxIdFilter(box), update, updateOptions, cancellationToken));
        }
        catch (MongoCommandException ex) when (ex.Code == 11000)
        {
            // A concurrent upsert created the box first
            return ToBox(await _boxes.FindOneAndUpdateAsync(BoxIdFilter(box), update, updateOptions, cancellationToken));
        }
    }

    public Task AdvanceCommittedPtsAsync(UpdateBoxKey box, int committedPts, int lastCommitDate,
        CancellationToken cancellationToken = default)
    {
        return _boxes.UpdateOneAsync(BoxIdFilter(box),
            Builders<BsonDocument>.Update
                .Max(CommittedPtsFieldName, committedPts)
                .Max(LastCommitDateFieldName, lastCommitDate),
            cancellationToken: cancellationToken);
    }

    public Task RaiseFloorAsync(UpdateBoxKey box, int floorPts, CancellationToken cancellationToken = default)
    {
        return _boxes.UpdateOneAsync(BoxIdFilter(box), Builders<BsonDocument>.Update.Max(FloorPtsFieldName, floorPts),
            cancellationToken: cancellationToken);
    }

    public async Task<long> DeleteEntriesUpToAsync(UpdateBoxKey box, int pts, CancellationToken cancellationToken = default)
    {
        var result = await _entries.DeleteManyAsync(BoxFilter(box) & Builders<UpdateLogDocument>.Filter.Lte(p => p.Pts, pts),
            cancellationToken);

        return result.DeletedCount;
    }

    public async Task<long> RedactSnapshotsAsync(UpdateBoxKey box, IReadOnlyCollection<int> messageIds,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var ids = messageIds.ToHashSet();
        var filterBuilder = Builders<UpdateLogDocument>.Filter;
        var filter = BoxFilter(box) &
                     filterBuilder.In(nameof(UpdateLogDocument.SnapshotMessageIds), messageIds);

        var matching = await _entries.Find(filter).ToListAsync(cancellationToken);
        if (matching.Count == 0)
        {
            return 0;
        }

        long modified = 0;
        foreach (var doc in matching)
        {
            var (newUpdates, newSnapshotIds, changed) =
                UpdateLogEntryFactory.RedactEntryUpdates(doc.Updates, doc.SnapshotMessageIds, ids);
            if (!changed)
            {
                continue;
            }

            var docFilter = Builders<UpdateLogDocument>.Filter.Eq(p => p.Id, doc.Id);
            var update = newUpdates == null
                ? Builders<UpdateLogDocument>.Update
                    .Unset(p => p.Updates)
                    .Unset(p => p.SnapshotMessageIds)
                : Builders<UpdateLogDocument>.Update
                    .Set(p => p.Updates, newUpdates)
                    .Set(p => p.SnapshotMessageIds, newSnapshotIds);
            var result = await _entries.UpdateOneAsync(docFilter, update, cancellationToken: cancellationToken);
            modified += result.ModifiedCount;
        }

        return modified;
    }

    public async Task<long> RedactQtsEntriesAsync(UpdateBoxKey box, long permAuthKeyId, int maxQts,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var filterBuilder = Builders<UpdateLogDocument>.Filter;
        var filter = BoxFilter(box) &
                     filterBuilder.Eq(p => p.OnlyVisibleToAuthKeyId, permAuthKeyId) &
                     filterBuilder.Lte(p => p.Pts, maxQts) &
                     filterBuilder.Ne(p => p.Updates, null);
        var update = Builders<UpdateLogDocument>.Update
            .Unset(p => p.Updates)
            .Unset(p => p.SnapshotMessageIds);
        var result = await _entries.UpdateManyAsync(filter, update, cancellationToken: cancellationToken);

        return result.ModifiedCount;
    }

    private static FilterDefinition<UpdateLogDocument> BoxFilter(UpdateBoxKey box)
    {
        return Builders<UpdateLogDocument>.Filter.Eq(p => p.BoxType, box.Type) &
               Builders<UpdateLogDocument>.Filter.Eq(p => p.OwnerId, box.OwnerId);
    }

    private static FilterDefinition<BsonDocument> BoxIdFilter(UpdateBoxKey box)
    {
        return Builders<BsonDocument>.Filter.Eq("_id", GetBoxId(box));
    }

    private static string GetBoxId(UpdateBoxKey box) => $"{(int)box.Type}:{box.OwnerId}";

    private Task EnsureIndexesAsync()
    {
        lock (_createIndexesLock)
        {
            // Created once, a failed attempt is retried by the next call
            if (_createIndexesTask == null || _createIndexesTask.IsFaulted || _createIndexesTask.IsCanceled)
            {
                _createIndexesTask = CreateIndexesAsync();
            }

            return _createIndexesTask;
        }
    }

    private async Task CreateIndexesAsync()
    {
        var keys = Builders<UpdateLogDocument>.IndexKeys;
        await _entries.Indexes.CreateManyAsync([
            new CreateIndexModel<UpdateLogDocument>(
                keys.Ascending(p => p.BoxType).Ascending(p => p.OwnerId).Ascending(p => p.Pts),
                new CreateIndexOptions { Unique = true, Name = "box_pts" }),
            new CreateIndexModel<UpdateLogDocument>(
                keys.Ascending(p => p.BoxType).Ascending(p => p.OwnerId).Ascending(p => p.SourceId),
                new CreateIndexOptions<UpdateLogDocument>
                {
                    Name = "box_sourceId",
                    PartialFilterExpression = Builders<UpdateLogDocument>.Filter.Exists(p => p.SourceId)
                }),
            new CreateIndexModel<UpdateLogDocument>(keys.Ascending(p => p.ExpireAt),
                new CreateIndexOptions { ExpireAfter = TimeSpan.Zero, Name = "expireAt_ttl" }),
            new CreateIndexModel<UpdateLogDocument>(
                keys.Ascending(p => p.BoxType).Ascending(p => p.OwnerId).Ascending(p => p.SnapshotMessageIds),
                new CreateIndexOptions<UpdateLogDocument>
                {
                    Name = "box_snapshotMessageIds",
                    PartialFilterExpression = Builders<UpdateLogDocument>.Filter.Exists(p => p.SnapshotMessageIds)
                })
        ]);
    }

    private static UpdateBoxState ToBox(BsonDocument document)
    {
        return new UpdateBoxState(
            new UpdateBoxKey((UpdateBoxType)document[BoxTypeFieldName].ToInt32(), document[OwnerIdFieldName].ToInt64()),
            document[FloorPtsFieldName].ToInt32(),
            document[CommittedPtsFieldName].ToInt32(),
            document[LastCommitDateFieldName].ToInt32(),
            document[CreatedAtFieldName].ToInt64());
    }

    [BsonIgnoreExtraElements]
    internal sealed class UpdateLogDocument
    {
        [BsonId]
        public ObjectId Id { get; set; }

        [BsonElement(nameof(BoxType))]
        public UpdateBoxType BoxType { get; set; }

        [BsonElement(nameof(OwnerId))]
        public long OwnerId { get; set; }

        [BsonElement(nameof(Pts))]
        public int Pts { get; set; }

        [BsonElement(nameof(PtsStart))]
        public int PtsStart { get; set; }

        public int PtsCount { get; set; }

        public int Date { get; set; }

        public UpdateLogEntryType Type { get; set; }

        [BsonElement(nameof(SourceId))]
        public string? SourceId { get; set; }

        public int Layer { get; set; }

        [BsonIgnoreIfNull]
        public IList<IUpdate>? Updates { get; set; }

        public List<long>? Users { get; set; }

        public List<long>? Chats { get; set; }

        [BsonElement(nameof(SnapshotMessageIds))]
        [BsonIgnoreIfNull]
        public List<int>? SnapshotMessageIds { get; set; }

        public long? OnlyVisibleToUserId { get; set; }

        [BsonIgnoreIfNull]
        public long? OnlyVisibleToAuthKeyId { get; set; }

        [BsonIgnoreIfNull]
        public long? ExcludeAuthKeyId { get; set; }

        public long CreatedAt { get; set; }

        [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
        public DateTime ExpireAt { get; set; }

        public static UpdateLogDocument FromEntry(UpdateLogEntry entry)
        {
            return new UpdateLogDocument
            {
                Id = ObjectId.GenerateNewId(),
                BoxType = entry.Box.Type,
                OwnerId = entry.Box.OwnerId,
                Pts = entry.Pts,
                PtsStart = entry.PtsStart,
                PtsCount = entry.PtsCount,
                Date = entry.Date,
                Type = entry.Type,
                SourceId = entry.SourceId,
                Layer = entry.Layer,
                Updates = entry.Updates,
                Users = entry.Users,
                Chats = entry.Chats,
                SnapshotMessageIds = entry.SnapshotMessageIds is { Count: > 0 } ? entry.SnapshotMessageIds : null,
                OnlyVisibleToUserId = entry.OnlyVisibleToUserId,
                OnlyVisibleToAuthKeyId = entry.OnlyVisibleToAuthKeyId,
                ExcludeAuthKeyId = entry.ExcludeAuthKeyId,
                CreatedAt = entry.CreatedAt,
                ExpireAt = entry.ExpireAt
            };
        }

        public UpdateLogEntry ToEntry()
        {
            return new UpdateLogEntry
            {
                Box = new UpdateBoxKey(BoxType, OwnerId),
                Pts = Pts,
                PtsCount = PtsCount,
                Date = Date,
                Type = Type,
                SourceId = SourceId,
                Layer = Layer,
                Updates = Updates,
                Users = Users,
                Chats = Chats,
                SnapshotMessageIds = SnapshotMessageIds,
                OnlyVisibleToUserId = OnlyVisibleToUserId,
                OnlyVisibleToAuthKeyId = OnlyVisibleToAuthKeyId,
                ExcludeAuthKeyId = ExcludeAuthKeyId,
                CreatedAt = CreatedAt,
                ExpireAt = ExpireAt
            };
        }
    }
}
