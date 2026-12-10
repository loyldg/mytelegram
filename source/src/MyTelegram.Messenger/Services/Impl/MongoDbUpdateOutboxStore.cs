using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using MyTelegram.EventFlow.MongoDB;

namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Update outbox in the collection <c>update_outbox</c>, one document per domain event, removed when it was handled.
/// </summary>
public sealed class MongoDbUpdateOutboxStore : IUpdateOutboxStore
{
    private const string CollectionName = "update_outbox";

    private readonly IMongoCollection<UpdateOutboxDocument> _records;
    private readonly Lock _createIndexesLock = new();
    private Task? _createIndexesTask;

    public MongoDbUpdateOutboxStore(DefaultReadModelMongoDbContext mongoDbContext)
        : this(mongoDbContext.GetDatabase())
    {
    }

    internal MongoDbUpdateOutboxStore(IMongoDatabase database)
    {
        _records = database.GetCollection<UpdateOutboxDocument>(CollectionName);
    }

    public async Task AddAsync(IReadOnlyCollection<UpdateOutboxRecord> records, CancellationToken cancellationToken = default)
    {
        if (records.Count == 0)
        {
            return;
        }

        await EnsureIndexesAsync();
        try
        {
            await _records.InsertManyAsync(records.Select(UpdateOutboxDocument.FromRecord),
                new InsertManyOptions { IsOrdered = false }, cancellationToken);
        }
        catch (MongoBulkWriteException ex) when (ex.WriteErrors.All(p => p.Category == ServerErrorCategory.DuplicateKey))
        {
            // Already added by an earlier attempt
        }
    }

    public Task MarkHandledAsync(string eventId, CancellationToken cancellationToken = default)
    {
        return _records.DeleteOneAsync(p => p.Id == eventId, cancellationToken);
    }

    public async Task<IReadOnlyList<UpdateOutboxRecord>> GetPendingAsync(long createdBefore, int limit,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var documents = await _records
            .Find(p => p.Status == UpdateOutboxStatus.Pending && p.CreatedAt < createdBefore &&
                       (p.LeaseUntil == null || p.LeaseUntil <= now))
            .SortBy(p => p.CreatedAt)
            .Limit(limit)
            .ToListAsync(cancellationToken);

        return documents.Select(p => p.ToRecord()).ToList();
    }

    public async Task<UpdateOutboxRecord?> AddAttemptAsync(string eventId, int maxAttempts,
        CancellationToken cancellationToken = default, TimeSpan? lease = null)
    {
        // Claimed atomically: a record leased by another delivery is not claimed (null is returned)
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var update = Builders<UpdateOutboxDocument>.Update.Inc(p => p.Attempts, 1);
        if (lease.HasValue)
        {
            update = update.Set(p => p.LeaseUntil, now + (long)lease.Value.TotalMilliseconds);
        }

        var document = await _records.FindOneAndUpdateAsync<UpdateOutboxDocument>(
            p => p.Id == eventId && (p.LeaseUntil == null || p.LeaseUntil <= now),
            update,
            new FindOneAndUpdateOptions<UpdateOutboxDocument> { ReturnDocument = ReturnDocument.After },
            cancellationToken);
        if (document == null)
        {
            return null;
        }

        if (document.Attempts > maxAttempts && document.Status != UpdateOutboxStatus.DeadLetter)
        {
            await _records.UpdateOneAsync(p => p.Id == eventId,
                Builders<UpdateOutboxDocument>.Update.Set(p => p.Status, UpdateOutboxStatus.DeadLetter),
                cancellationToken: cancellationToken);
            document.Status = UpdateOutboxStatus.DeadLetter;
        }

        return document.ToRecord();
    }

    public async Task<bool> HasPendingCreatedAtOrBeforeAsync(long createdAt, long? ownerPeerId = null,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        if (ownerPeerId.HasValue)
        {
            var targetPeerId = ownerPeerId.Value;
            return await _records
                .Find(p => p.Status == UpdateOutboxStatus.Pending &&
                           p.CreatedAt <= createdAt &&
                           (p.OwnerPeerId == targetPeerId || p.OwnerPeerId == null))
                .Limit(1)
                .AnyAsync(cancellationToken);
        }

        return await _records.Find(p => p.Status == UpdateOutboxStatus.Pending && p.CreatedAt <= createdAt)
            .Limit(1)
            .AnyAsync(cancellationToken);
    }

    private Task EnsureIndexesAsync()
    {
        lock (_createIndexesLock)
        {
            // Created once, a failed attempt is retried by the next call
            if (_createIndexesTask == null || _createIndexesTask.IsFaulted || _createIndexesTask.IsCanceled)
            {
                _createIndexesTask = _records.Indexes.CreateManyAsync(
                [
                    new CreateIndexModel<UpdateOutboxDocument>(
                        Builders<UpdateOutboxDocument>.IndexKeys.Ascending(p => p.Status).Ascending(p => p.CreatedAt),
                        new CreateIndexOptions { Name = "status_createdAt" }),
                    new CreateIndexModel<UpdateOutboxDocument>(
                        Builders<UpdateOutboxDocument>.IndexKeys
                            .Ascending(p => p.OwnerPeerId)
                            .Ascending(p => p.Status)
                            .Ascending(p => p.CreatedAt),
                        new CreateIndexOptions { Name = "ownerPeerId_status_createdAt" })
                ]);
            }

            return _createIndexesTask;
        }
    }

    [BsonIgnoreExtraElements]
    internal sealed class UpdateOutboxDocument
    {
        [BsonId]
        public string Id { get; set; } = null!;

        public string Message { get; set; } = null!;

        // Header names may contain characters that are not allowed in BSON field names
        public List<string[]> Headers { get; set; } = [];

        public long CreatedAt { get; set; }

        public int Attempts { get; set; }

        public UpdateOutboxStatus Status { get; set; }

        public long? OwnerPeerId { get; set; }

        /// <summary>
        /// Unix time in milliseconds until which a redelivery holds the record.
        /// </summary>
        public long? LeaseUntil { get; set; }

        public static UpdateOutboxDocument FromRecord(UpdateOutboxRecord record)
        {
            return new UpdateOutboxDocument
            {
                Id = record.EventId,
                Message = record.Message.Message,
                Headers = record.Message.Headers.Select(p => new[] { p.Key, p.Value }).ToList(),
                CreatedAt = record.CreatedAt,
                Attempts = record.Attempts,
                Status = record.Status,
                OwnerPeerId = record.OwnerPeerId
            };
        }

        public UpdateOutboxRecord ToRecord()
        {
            var headers = Headers.ToDictionary(p => p[0], p => p[1]);
            return new UpdateOutboxRecord(Id, new DomainEventMessage(Id, Message, headers), CreatedAt, Attempts, Status,
                OwnerPeerId);
        }
    }
}
