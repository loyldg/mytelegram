using EventFlow.Exceptions;
using MyTelegram.EventFlow;
using MyTelegram.EventFlow.ReadStores;
using System.Collections.Concurrent;
using System.Linq.Expressions;

namespace MyTelegram.ReadModel.InMemory;

public class MyInMemoryReadStore<TReadModel>(ILogger<MyInMemoryReadStore<TReadModel>> logger)
    : ReadModelStore<TReadModel>(logger), IMyInMemoryReadStore<TReadModel>
    where TReadModel : class, IReadModel
{
    private readonly ConcurrentDictionary<string, ReadModelEnvelope<TReadModel>> _readModels = new();

    public override Task<ReadModelEnvelope<TReadModel>> GetAsync(string id, CancellationToken cancellationToken)
    {
        if (_readModels.TryGetValue(id, out var readModelEnvelope))
        {
            return Task.FromResult(readModelEnvelope);
        }

        return Task.FromResult(ReadModelEnvelope<TReadModel>.Empty(id));
    }

    public override async Task UpdateAsync(IReadOnlyCollection<ReadModelUpdate> readModelUpdates, IReadModelContextFactory readModelContextFactory,
        Func<IReadModelContext, IReadOnlyCollection<IDomainEvent>, ReadModelEnvelope<TReadModel>, CancellationToken, Task<ReadModelUpdateResult<TReadModel>>> updateReadModel, CancellationToken cancellationToken)
    {
        foreach (var readModelUpdate in readModelUpdates)
        {
            var readModelId = readModelUpdate.ReadModelId;
            var isNew = !_readModels.TryGetValue(readModelId, out var readModelEnvelope);

            if (isNew || readModelEnvelope == null)
            {
                readModelEnvelope = ReadModelEnvelope<TReadModel>.Empty(readModelId);
            }

            var readModelContext = readModelContextFactory.Create(readModelId, isNew);

            var readModelUpdateResult = await updateReadModel(
                    readModelContext,
                    readModelUpdate.DomainEvents,
                    readModelEnvelope,
                    cancellationToken)
                .ConfigureAwait(false);
            if (!readModelUpdateResult.IsModified)
            {
                continue;
            }

            var oldReadModelEnvelope = readModelEnvelope;
            readModelEnvelope = readModelUpdateResult.Envelope;

            if (readModelContext.IsMarkedForDeletion)
            {
                if (readModelEnvelope.ReadModel is ISoftDelete softDelete)
                {
                    softDelete.IsDeleted = true;
                }
                else
                {
                    _readModels.TryRemove(readModelId, out _);
                    continue;
                }
            }

            if (isNew)
            {
                if (!_readModels.TryAdd(readModelId, readModelEnvelope))
                {
                    throw new OptimisticConcurrencyException($"In-memory read model '{readModelId}' was concurrently inserted.");
                }
            }
            else
            {
                if (!_readModels.TryUpdate(readModelId, readModelEnvelope, oldReadModelEnvelope))
                {
                    throw new OptimisticConcurrencyException($"In-memory read model '{readModelId}' was concurrently updated.");
                }
            }
        }
    }

    public Task<IReadOnlyCollection<TReadModel>> FindAsync(Predicate<TReadModel> predicate, CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyCollection<TReadModel>>([.. GetVisibleReadModels()
            .Where(p => predicate(p))
            .ToList()]);
    }

    public Task<IQueryable<TReadModel>> AsQueryable(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(GetVisibleReadModels());
    }

    public void Add(string id, TReadModel readModel, long? version)
    {
        _readModels.TryAdd(id, ReadModelEnvelope<TReadModel>.With(id, readModel, version));
    }

    public override Task DeleteAsync(string id, CancellationToken cancellationToken)
    {
        _readModels.TryRemove(id, out _);

        return Task.CompletedTask;
    }

    public override Task DeleteAllAsync(CancellationToken cancellationToken)
    {
        _readModels.Clear();

        return Task.CompletedTask;
    }

    #region IQueryOnlyReadModelStore

    public IQueryable<TReadModel> GetAll()
    {
        return GetVisibleReadModels();
    }

    public Task<IReadOnlyCollection<TReadModel>> FindAsync(Expression<Func<TReadModel, bool>> filter, int skip = 0, int limit = 0, SortOptions<TReadModel>? sort = null,
        CancellationToken cancellationToken = default)
    {
        return FindAsync(filter, p => p, skip, limit, sort, cancellationToken);
    }

    public Task<IReadOnlyCollection<TResult>> FindAsync<TResult>(Expression<Func<TReadModel, bool>> filter, Expression<Func<TReadModel, TResult>> createResult, int skip = 0, int limit = 0,
        SortOptions<TReadModel>? sort = null, CancellationToken cancellationToken = default)
    {
        var query = GetVisibleReadModels().Where(filter);
        var query2 = CreateQuery(query, createResult, skip, limit, sort);

        return Task.FromResult<IReadOnlyCollection<TResult>>([.. query2.ToList()]);
    }

    public Task<TReadModel?> FirstOrDefaultAsync(Expression<Func<TReadModel, bool>> filter, CancellationToken cancellationToken = default)
    {
        return FirstOrDefaultAsync(filter, p => p, cancellationToken: cancellationToken);
    }

    public Task<TResult?> FirstOrDefaultAsync<TResult>(Expression<Func<TReadModel, bool>> filter, Expression<Func<TReadModel, TResult>> createResult, SortOptions<TReadModel>? sort = null,
        CancellationToken cancellationToken = default)
    {
        var query = GetVisibleReadModels().Where(filter);
        var query2 = CreateQuery(query, createResult, 0, 0, sort);

        return Task.FromResult(query2.FirstOrDefault());
    }

    public Task<long> CountAsync(Expression<Func<TReadModel, bool>> filter, CancellationToken cancellationToken = default)
    {
        var query = GetVisibleReadModels().Where(filter);

        return Task.FromResult<long>(query.Count());
    }

    public Task<List<TResult>> GroupByAsync<TKey, TResult>(Expression<Func<TReadModel, bool>>? filter,
        Expression<Func<TReadModel, TKey>> keySelector,
        Expression<Func<IGrouping<TKey, TReadModel>, TResult>> resultSelector)
    {
        var query = GetVisibleReadModels();
        if (filter != null)
        {
            query = query.Where(filter);
        }

        return Task.FromResult(query.GroupBy(keySelector).Select(resultSelector).ToList());
    }

    public Task<double> AverageAsync<TKey>(Expression<Func<TReadModel, bool>>? filter, Expression<Func<TReadModel, TKey>> keySelector, Expression<Func<TReadModel, double>> valueSelector,
        CancellationToken cancellationToken = default)
    {
        var query = GetVisibleReadModels();
        if (filter != null)
        {
            query = query.Where(filter);
        }

        var values = query.Select(valueSelector).ToList();
        return Task.FromResult(values.Count == 0 ? 0d : values.Average());
    }

    private IQueryable<TReadModel> GetVisibleReadModels()
    {
        var query = _readModels.Values.Select(p => p.ReadModel).AsQueryable();
        if (!QueryFilterScope.Current.IgnoreSoftDelete &&
            typeof(ISoftDelete).IsAssignableFrom(typeof(TReadModel)))
        {
            query = query.Where(x => !((ISoftDelete)x).IsDeleted);
        }

        return query;
    }

    private static IQueryable<T2> CreateQuery<T1, T2>(IQueryable<T1> query, Expression<Func<T1, T2>> createResult, int skip = 0, int limit = 0, SortOptions<T1>? sort = null)
    {
        if (sort != null)
        {
            // Apply the secondary sorts (ThenBy) as well, consistent with the MongoDB store
            IOrderedQueryable<T1>? orderedQuery = null;
            foreach (var sortOptions in sort.GetAll())
            {
                orderedQuery = sortOptions.SortType switch
                {
                    SortType.None => orderedQuery,
                    SortType.Ascending => orderedQuery == null ? query.OrderBy(sortOptions.Sort) : orderedQuery.ThenBy(sortOptions.Sort),
                    SortType.Descending => orderedQuery == null ? query.OrderByDescending(sortOptions.Sort) : orderedQuery.ThenByDescending(sortOptions.Sort),
                    _ => throw new ArgumentOutOfRangeException(nameof(sort))
                };
            }

            if (orderedQuery != null)
            {
                query = orderedQuery;
            }
        }

        if (skip > 0)
        {
            query = query.Skip(skip);
        }

        if (limit > 0)
        {
            query = query.Take(limit);
        }

        return query.Select(createResult);
    }
    #endregion
}
