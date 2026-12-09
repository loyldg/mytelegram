using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using MyTelegram.EventFlow.MongoDB;

namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Persists lightweight <see cref="MyTelegram.EventFlow.IDurableSaga"/> checkpoints in the <c>saga_states</c>
/// MongoDB collection for crash visibility and recovery.
/// </summary>
public sealed class MongoDbDurableSagaStore : IDurableSagaStore
{
    private const string CollectionName = "saga_states";

    private readonly IMongoCollection<DurableSagaDocument> _records;
    private readonly Lock _createIndexesLock = new();
    private Task? _createIndexesTask;

    public MongoDbDurableSagaStore(DefaultReadModelMongoDbContext mongoDbContext)
        : this(mongoDbContext.GetDatabase())
    {
    }

    internal MongoDbDurableSagaStore(IMongoDatabase database)
    {
        _records = database.GetCollection<DurableSagaDocument>(CollectionName);
    }

    public async Task UpsertInFlightAsync(DurableSagaRecord record, CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var update = Builders<DurableSagaDocument>.Update
            .Set(p => p.SagaType, record.SagaType)
            .Set(p => p.Status, record.Status)
            .Set(p => p.Version, record.Version)
            .Set(p => p.PendingCommandTypes, record.PendingCommandTypes.ToList())
            .Set(p => p.UpdatedAt, record.UpdatedAt)
            .Set(p => p.LastError, record.LastError)
            .Set(p => p.ExpireAt, record.ExpireAt)
            .SetOnInsert(p => p.CreatedAt, record.CreatedAt)
            .SetOnInsert(p => p.RecoveryAttempts, record.RecoveryAttempts);

        await _records.UpdateOneAsync(
            p => p.Id == record.SagaId,
            update,
            new UpdateOptions { IsUpsert = true },
            cancellationToken);
    }

    public async Task MarkCompletedAsync(string sagaId, long completedAtMs, DateTime expireAt,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var update = Builders<DurableSagaDocument>.Update
            .Set(p => p.Status, DurableSagaStatus.Completed)
            .Set(p => p.PendingCommandTypes, [])
            .Set(p => p.UpdatedAt, completedAtMs)
            .Set(p => p.LastError, null)
            .Set(p => p.ExpireAt, expireAt);

        await _records.UpdateOneAsync(p => p.Id == sagaId, update, cancellationToken: cancellationToken);
    }

    public async Task MarkPublishFailedAsync(string sagaId, string error, long updatedAtMs,
        CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var update = Builders<DurableSagaDocument>.Update
            .Set(p => p.Status, DurableSagaStatus.InFlight)
            .Set(p => p.LastError, error)
            .Set(p => p.UpdatedAt, updatedAtMs);

        await _records.UpdateOneAsync(p => p.Id == sagaId, update, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<DurableSagaRecord>> GetStaleInFlightAsync(long updatedBeforeMs, int maxAttempts,
        int limit, CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var docs = await _records
            .Find(p => p.Status == DurableSagaStatus.InFlight &&
                       p.UpdatedAt <= updatedBeforeMs &&
                       p.RecoveryAttempts < maxAttempts)
            .SortBy(p => p.UpdatedAt)
            .Limit(Math.Max(limit, 1))
            .ToListAsync(cancellationToken);

        return docs.Select(p => p.ToRecord()).ToList();
    }

    public async Task RecordRecoveryAttemptAsync(string sagaId, int attempts, DurableSagaStatus status, string? error,
        long updatedAtMs, DateTime? expireAt = null, CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var update = Builders<DurableSagaDocument>.Update
            .Set(p => p.RecoveryAttempts, attempts)
            .Set(p => p.Status, status)
            .Set(p => p.LastError, error)
            .Set(p => p.UpdatedAt, updatedAtMs);

        if (expireAt.HasValue)
        {
            update = update.Set(p => p.ExpireAt, expireAt.Value);
        }

        await _records.UpdateOneAsync(p => p.Id == sagaId, update, cancellationToken: cancellationToken);
    }

    public async Task<DurableSagaRecord?> GetAsync(string sagaId, CancellationToken cancellationToken = default)
    {
        await EnsureIndexesAsync();
        var doc = await _records.Find(p => p.Id == sagaId).FirstOrDefaultAsync(cancellationToken);
        return doc?.ToRecord();
    }

    private Task EnsureIndexesAsync()
    {
        lock (_createIndexesLock)
        {
            _createIndexesTask ??= CreateIndexesAsync();
            return _createIndexesTask;
        }
    }

    private async Task CreateIndexesAsync()
    {
        try
        {
            var statusUpdatedIndex = new CreateIndexModel<DurableSagaDocument>(
                Builders<DurableSagaDocument>.IndexKeys
                    .Ascending(p => p.Status)
                    .Ascending(p => p.UpdatedAt),
                new CreateIndexOptions { Name = "status_updatedAt" });

            var expireAtIndex = new CreateIndexModel<DurableSagaDocument>(
                Builders<DurableSagaDocument>.IndexKeys.Ascending(p => p.ExpireAt),
                new CreateIndexOptions
                {
                    Name = "expireAt_ttl",
                    ExpireAfter = TimeSpan.Zero
                });

            await _records.Indexes.CreateManyAsync([statusUpdatedIndex, expireAtIndex]);
        }
        catch
        {
            lock (_createIndexesLock)
            {
                _createIndexesTask = null;
            }

            throw;
        }
    }

    [BsonIgnoreExtraElements]
    private sealed class DurableSagaDocument
    {
        [BsonId]
        public string Id { get; set; } = string.Empty;

        public string SagaType { get; set; } = string.Empty;

        public DurableSagaStatus Status { get; set; }

        public int Version { get; set; }

        public List<string> PendingCommandTypes { get; set; } = [];

        public long CreatedAt { get; set; }

        public long UpdatedAt { get; set; }

        public int RecoveryAttempts { get; set; }

        public string? LastError { get; set; }

        public DateTime? ExpireAt { get; set; }

        public DurableSagaRecord ToRecord() => new(
            Id,
            SagaType,
            Status,
            Version,
            PendingCommandTypes,
            CreatedAt,
            UpdatedAt,
            RecoveryAttempts,
            LastError,
            ExpireAt);
    }
}
