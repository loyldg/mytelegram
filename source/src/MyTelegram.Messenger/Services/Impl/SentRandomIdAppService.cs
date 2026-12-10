using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;

namespace MyTelegram.Messenger.Services.Impl;

/// <summary>
/// Tracks sent and in-flight random ids per sender using an atomic in-process pending map backed by
/// the distributed cache, preventing concurrent identical sends from both charging or creating duplicate messages.
/// </summary>
public sealed class SentRandomIdAppService(
    IDistributedCache distributedCache,
    ILogger<SentRandomIdAppService> logger) : ISentRandomIdAppService, ISingletonDependency
{
    // Clients resend the pending messages after reconnecting, usually within minutes.
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromDays(1);
    private static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(2);
    private static readonly long PendingLifetimeMs = (long)PendingLifetime.TotalMilliseconds;
    private static readonly byte[] PendingValue = [0];
    private static readonly byte[] CompletedValue = [1];

    private readonly ConcurrentDictionary<(long SenderUserId, long RandomId), long> _pendingRandomIds = new();
    private int _checkCounter;

    public async Task CheckRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds)
    {
        if (randomIds.Count == 0)
        {
            return;
        }

        var now = Environment.TickCount64;
        if ((Interlocked.Increment(ref _checkCounter) & 255) == 0)
        {
            SweepExpiredPending(now);
        }

        var reservedInThisCall = new List<long>(randomIds.Count);
        var pendingSetInThisCall = false;
        try
        {
            foreach (var randomId in randomIds)
            {
                if (randomId == 0)
                {
                    continue;
                }

                if (!TryReserveLocalPending((senderUserId, randomId), now))
                {
                    RpcErrors.RpcErrors500.RandomIdDuplicate.ThrowRpcError();
                }

                reservedInThisCall.Add(randomId);
            }

            if (reservedInThisCall.Count == 0)
            {
                return;
            }

            // One concurrent round trip per id instead of 2N sequential ones (a forward has up to 100 ids)
            var existing = await Task.WhenAll(reservedInThisCall.Select(async randomId =>
            {
                try
                {
                    return await distributedCache.GetAsync(GetCacheKey(senderUserId, randomId)).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    logger.GetSentRandomIdFailed(ex, senderUserId, randomId);
                    return null;
                }
            })).ConfigureAwait(false);

            if (existing.Any(p => p != null))
            {
                RpcErrors.RpcErrors500.RandomIdDuplicate.ThrowRpcError();
            }

            pendingSetInThisCall = true;
            var pendingOptions = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = PendingLifetime };
            await Task.WhenAll(reservedInThisCall.Select(async randomId =>
            {
                try
                {
                    await distributedCache.SetAsync(GetCacheKey(senderUserId, randomId), PendingValue, pendingOptions)
                        .ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    logger.ReservePendingRandomIdFailed(ex, senderUserId, randomId);
                }
            })).ConfigureAwait(false);
        }
        catch
        {
            // Roll back the reservations of this call so a failed batch does not poison its ids: the local ones, and
            // the pending markers in the distributed cache (a retry would otherwise get RANDOM_ID_DUPLICATE).
            foreach (var reservedId in reservedInThisCall)
            {
                _pendingRandomIds.TryRemove((senderUserId, reservedId), out _);
            }

            if (pendingSetInThisCall)
            {
                await ReleaseDistributedPendingAsync(senderUserId, reservedInThisCall).ConfigureAwait(false);
            }

            throw;
        }
    }

    private Task ReleaseDistributedPendingAsync(long senderUserId, IReadOnlyCollection<long> randomIds)
    {
        return Task.WhenAll(randomIds.Select(async randomId =>
        {
            try
            {
                await distributedCache.RemoveAsync(GetCacheKey(senderUserId, randomId)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.ReleasePendingRandomIdFailed(ex, senderUserId, randomId);
            }
        }));
    }

    public async Task SaveRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds)
    {
        var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheLifetime };
        await Task.WhenAll(randomIds.Where(p => p != 0).Select(async randomId =>
        {
            try
            {
                await distributedCache.SetAsync(GetCacheKey(senderUserId, randomId), CompletedValue, options).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.SaveSentRandomIdFailed(ex, senderUserId, randomId);
            }
            finally
            {
                _pendingRandomIds.TryRemove((senderUserId, randomId), out _);
            }
        })).ConfigureAwait(false);
    }

    public async Task ReleaseRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds)
    {
        var ids = randomIds.Where(p => p != 0).ToList();
        foreach (var randomId in ids)
        {
            _pendingRandomIds.TryRemove((senderUserId, randomId), out _);
        }

        await ReleaseDistributedPendingAsync(senderUserId, ids).ConfigureAwait(false);
    }

    private bool TryReserveLocalPending((long SenderUserId, long RandomId) key, long now)
    {
        if (_pendingRandomIds.TryAdd(key, now))
        {
            return true;
        }

        if (_pendingRandomIds.TryGetValue(key, out var existingTicks) &&
            now - existingTicks > PendingLifetimeMs &&
            _pendingRandomIds.TryUpdate(key, now, existingTicks))
        {
            return true;
        }

        return false;
    }

    private void SweepExpiredPending(long now)
    {
        foreach (var kv in _pendingRandomIds)
        {
            if (now - kv.Value > PendingLifetimeMs)
            {
                _pendingRandomIds.TryRemove(kv);
            }
        }
    }

    private static string GetCacheKey(long senderUserId, long randomId) =>
        MyCacheKey.With("sent_random_id", senderUserId.ToString(), randomId.ToString());
}
