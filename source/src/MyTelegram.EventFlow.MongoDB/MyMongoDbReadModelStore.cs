using EventFlow.Aggregates;
using EventFlow.Core;
using EventFlow.Core.RetryStrategies;
using EventFlow.Exceptions;
using EventFlow.Extensions;
using EventFlow.MongoDB.ReadStores;
using EventFlow.MongoDB.ValueObjects;
using EventFlow.ReadStores;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using System.Linq.Expressions;
using MyTelegram.EventFlow.ReadStores;

namespace MyTelegram.EventFlow.MongoDB;

public class MyMongoDbReadModelStore<TReadModel>(
    ILogger<MongoDbReadModelStore<TReadModel>> logger,
    IReadModelDescriptionProvider readModelDescriptionProvider,
    IEnumerable<IReadModelWriteInterceptor> readModelWriteInterceptors,
    ITransientFaultHandler<IOptimisticConcurrencyRetryStrategy> transientFaultHandler,
    IMongoDbContext mongoDbContext)
    :
        MyMongoDbReadModelStore<TReadModel, IMongoDbContext>(logger, readModelDescriptionProvider,
            readModelWriteInterceptors,
            transientFaultHandler, mongoDbContext)
    where TReadModel : class, IMongoDbReadModel;

public class MyMongoDbReadModelStore<TReadModel, TDbContext>(
    ILogger<MongoDbReadModelStore<TReadModel>> logger,
    IReadModelDescriptionProvider readModelDescriptionProvider,
    IEnumerable<IReadModelWriteInterceptor> readModelWriteInterceptors,
    ITransientFaultHandler<IOptimisticConcurrencyRetryStrategy> transientFaultHandler,
    TDbContext dbContext)
    : MongoDbReadModelStore<TReadModel>(logger, dbContext.GetDatabase(),
        readModelDescriptionProvider, transientFaultHandler), IMyMongoDbReadModelStore<TReadModel>
    where TReadModel : class, IMongoDbReadModel
    where TDbContext : IMongoDbContext
{
    private readonly ILogger<MongoDbReadModelStore<TReadModel>> _logger = logger;
    private readonly IReadModelDescriptionProvider _readModelDescriptionProvider = readModelDescriptionProvider;

    private IMongoDatabase GetDatabase() => dbContext.GetDatabase();

    public override async Task<ReadModelEnvelope<TReadModel>> GetAsync(string id, CancellationToken cancellationToken)
    {
        var readModelDescription = _readModelDescriptionProvider.GetReadModelDescription<TReadModel>();
        var collection = GetDatabase().GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);
        var filter = Builders<TReadModel>.Filter.Eq(readModel => readModel.Id, id);
        var result = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);

        if (result == null)
        {
            return ReadModelEnvelope<TReadModel>.Empty(id);
        }

        // Preserve stored read model version on the envelope so optimistic concurrency and stale-event checks work.
        return ReadModelEnvelope<TReadModel>.With(id, result, result.Version);
    }

    public Task<IAggregateFluent<TResult>> AggregateAsync<TResult, TKey>(
        Expression<Func<TReadModel, bool>> filter,
        Expression<Func<TReadModel, TKey>> id,
        Expression<Func<IGrouping<TKey, TReadModel>, TResult>> group,
        AggregateOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var readModelDescription = _readModelDescriptionProvider.GetReadModelDescription<TReadModel>();
        var collection = GetDatabase().GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);

        return Task.FromResult(collection.Aggregate()
                .Match(filter)
                .Group(id, group))
            ;
    }

    protected override async Task UpdateReadModelAsync(ReadModelDescription readModelDescription, ReadModelUpdate readModelUpdate,
        IReadModelContextFactory readModelContextFactory, Func<IReadModelContext, IReadOnlyCollection<IDomainEvent>, ReadModelEnvelope<TReadModel>, CancellationToken, Task<ReadModelUpdateResult<TReadModel>>> updateReadModel, CancellationToken cancellationToken)
    {
        var collection = GetDatabase().GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);
        var filter = Builders<TReadModel>.Filter.Eq(readModel => readModel.Id, readModelUpdate.ReadModelId);
        var result = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);

        var isNew = result == null;

        var readModelEnvelope = !isNew
            ? ReadModelEnvelope<TReadModel>.With(readModelUpdate.ReadModelId, result!, result!.Version)
            : ReadModelEnvelope<TReadModel>.Empty(readModelUpdate.ReadModelId);

        var readModelContext = readModelContextFactory.Create(readModelUpdate.ReadModelId, isNew);
        var readModelUpdateResult =
            await updateReadModel(readModelContext, readModelUpdate.DomainEvents, readModelEnvelope,
                cancellationToken).ConfigureAwait(false);

        if (!readModelUpdateResult.IsModified)
        {
            return;
        }

        foreach (var readModelWriteInterceptor in readModelWriteInterceptors)
        {
            readModelWriteInterceptor.OnUpdate(readModelContext, readModelUpdateResult.Envelope.ReadModel, readModelUpdate.DomainEvents);
        }

        readModelEnvelope = readModelUpdateResult.Envelope;

        if (readModelContext.IsMarkedForDeletion)
        {
            if (isNew)
            {
                return;
            }

            if (readModelEnvelope.ReadModel is ISoftDelete softDelete)
            {
                softDelete.IsDeleted = true;
            }
            else
            {
                await DeleteAsync(readModelUpdate.ReadModelId, cancellationToken);
                return;
            }
        }
        var originalVersion = readModelEnvelope.ReadModel.Version;
        readModelEnvelope.ReadModel.Version = readModelEnvelope.Version;
        try
        {
            await collection.ReplaceOneAsync(
                x => x.Id == readModelUpdate.ReadModelId && x.Version == originalVersion,
                readModelEnvelope.ReadModel,
                new ReplaceOptions { IsUpsert = true },
                cancellationToken);
        }
        catch (MongoWriteException e)
        {
            throw new OptimisticConcurrencyException(
                $"Read model '{readModelUpdate.ReadModelId}' updated by another",
                e);
        }
    }

    public async Task<IAsyncCursor<TResult>> FindAsync<TResult>(Expression<Func<TReadModel, bool>> filter, FindOptions<TReadModel, TResult>? options = null, CancellationToken cancellationToken = default)
    {
        var readModelDescription = _readModelDescriptionProvider.GetReadModelDescription<TReadModel>();
        var collection = GetDatabase().GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);

        _logger.FindingReadModels(typeof(TReadModel).PrettyPrint(), filter, readModelDescription.RootCollectionName);

        return await collection.FindAsync(filter, options, cancellationToken);
    }

    public Task<long> CountAsync(Expression<Func<TReadModel, bool>>? filter = null, CancellationToken cancellationToken = default)
    {
        var readModelDescription = _readModelDescriptionProvider.GetReadModelDescription<TReadModel>();
        var collection = GetDatabase().GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);

        return collection.CountDocumentsAsync(filter, cancellationToken: cancellationToken);
    }
}

public class MongoDbReadModelStore<TReadModel>(
        ILogger<MongoDbReadModelStore<TReadModel>> logger,
        IMongoDatabase mongoDatabase,
        IReadModelDescriptionProvider readModelDescriptionProvider,
        ITransientFaultHandler<IOptimisticConcurrencyRetryStrategy> transientFaultHandler)
        : IMongoDbReadModelStore<TReadModel>
        where TReadModel : class, IReadModel, IMongoDbReadModel
{
    public virtual async Task DeleteAsync(string id, CancellationToken cancellationToken)
    {
        var readModelDescription = readModelDescriptionProvider.GetReadModelDescription<TReadModel>();

        logger.LogInformation(
            "Deleting '{ReadModelType}' with id '{Id}', from '{@RootCollectionName}'!",
            typeof(TReadModel).PrettyPrint(),
            id,
            readModelDescription.RootCollectionName);

        var collection = mongoDatabase.GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);
        await collection.DeleteOneAsync(x => x.Id == id, cancellationToken);
    }

    public virtual async Task DeleteAllAsync(CancellationToken cancellationToken)
    {
        var readModelDescription = readModelDescriptionProvider.GetReadModelDescription<TReadModel>();

        logger.LogInformation(
            "Deleting ALL '{ReadModelType}' by DROPPING COLLECTION '{@RootCollectionName}'!",
            typeof(TReadModel).PrettyPrint(),
            readModelDescription.RootCollectionName);

        await mongoDatabase.DropCollectionAsync(readModelDescription.RootCollectionName.Value, cancellationToken);
    }

    public virtual async Task<ReadModelEnvelope<TReadModel>> GetAsync(string id, CancellationToken cancellationToken)
    {
        var readModelDescription = readModelDescriptionProvider.GetReadModelDescription<TReadModel>();

        logger.LogTrace(
            "Fetching read model '{ReadModelType}' with _id '{Id}' from collection '{@RootCollectionName}'",
            typeof(TReadModel).PrettyPrint(),
            id,
            readModelDescription.RootCollectionName);

        var collection = mongoDatabase.GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);
        var filter = Builders<TReadModel>.Filter.Eq(readModel => readModel.Id, id);
        var result = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken);

        if (result == null)
        {
            return ReadModelEnvelope<TReadModel>.Empty(id);
        }

        return ReadModelEnvelope<TReadModel>.With(id, result);
    }

    public async Task<IAsyncCursor<TReadModel>> FindAsync(Expression<Func<TReadModel, bool>> filter,
        FindOptions<TReadModel, TReadModel> options = null,
        CancellationToken cancellationToken = new CancellationToken())
    {
        var readModelDescription = readModelDescriptionProvider.GetReadModelDescription<TReadModel>();
        var collection = mongoDatabase.GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);

        logger.LogTrace(
            "Finding read model '{ReadModelType}' with expression '{Filter}' from collection '{RootCollectionName}'",
            typeof(TReadModel).PrettyPrint(),
            filter.ToString(),
            readModelDescription.RootCollectionName.ToString());

        return await collection.FindAsync(filter, options, cancellationToken);
    }

    protected virtual async Task UpdateReadModelAsync(ReadModelDescription readModelDescription,
        ReadModelUpdate readModelUpdate,
        IReadModelContextFactory readModelContextFactory,
        Func<IReadModelContext, IReadOnlyCollection<IDomainEvent>, ReadModelEnvelope<TReadModel>, CancellationToken,
            Task<ReadModelUpdateResult<TReadModel>>> updateReadModel,
        CancellationToken cancellationToken)
    {
        var collection = mongoDatabase.GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);
        var filter = Builders<TReadModel>.Filter.Eq(readmodel => readmodel.Id, readModelUpdate.ReadModelId);
        var result = await collection.Find(filter).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);

        var isNew = result == null;

        var readModelEnvelope = !isNew
            ? ReadModelEnvelope<TReadModel>.With(readModelUpdate.ReadModelId, result)
            : ReadModelEnvelope<TReadModel>.Empty(readModelUpdate.ReadModelId);

        var readModelContext = readModelContextFactory.Create(readModelUpdate.ReadModelId, isNew);
        var readModelUpdateResult =
            await updateReadModel(readModelContext, readModelUpdate.DomainEvents, readModelEnvelope,
                cancellationToken).ConfigureAwait(false);

        if (!readModelUpdateResult.IsModified)
        {
            return;
        }

        if (readModelContext.IsMarkedForDeletion)
        {
            await DeleteAsync(readModelUpdate.ReadModelId, cancellationToken);
            return;
        }

        readModelEnvelope = readModelUpdateResult.Envelope;
        var originalVersion = readModelEnvelope.ReadModel.Version;
        readModelEnvelope.ReadModel.Version = readModelEnvelope.Version;
        try
        {
            await collection.ReplaceOneAsync(
                x => x.Id == readModelUpdate.ReadModelId && x.Version == originalVersion,
                readModelEnvelope.ReadModel,
                new ReplaceOptions { IsUpsert = true },
                cancellationToken);
        }
        catch (MongoWriteException e)
        {
            throw new OptimisticConcurrencyException(
                $"Read model '{readModelUpdate.ReadModelId}' updated by another",
                e);
        }
    }

    public virtual async Task UpdateAsync(IReadOnlyCollection<ReadModelUpdate> readModelUpdates,
        IReadModelContextFactory readModelContextFactory,
        Func<IReadModelContext, IReadOnlyCollection<IDomainEvent>, ReadModelEnvelope<TReadModel>, CancellationToken,
            Task<ReadModelUpdateResult<TReadModel>>> updateReadModel,
        CancellationToken cancellationToken)
    {
        var readModelDescription = readModelDescriptionProvider.GetReadModelDescription<TReadModel>();

        foreach (var readModelUpdate in readModelUpdates)
        {
            await transientFaultHandler.TryAsync(
                    c => UpdateReadModelAsync(readModelDescription, readModelUpdate, readModelContextFactory,
                        updateReadModel, c),
                    Label.Named("mongodb-read-model-update"),
                    cancellationToken)
                .ConfigureAwait(false);
        }
    }

    public IQueryable<TReadModel> AsQueryable()
    {
        var readModelDescription = readModelDescriptionProvider.GetReadModelDescription<TReadModel>();
        var collection = mongoDatabase.GetCollection<TReadModel>(readModelDescription.RootCollectionName.Value);
        return collection.AsQueryable();
    }
}
