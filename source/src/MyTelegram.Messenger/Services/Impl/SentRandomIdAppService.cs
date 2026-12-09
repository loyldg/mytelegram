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
        try
        {
            foreach (var randomId in randomIds)
            {
                if (randomId == 0)
                {
                    continue;
                }

                var key = (senderUserId, randomId);
                if (!TryReserveLocalPending(key, now))
                {
                    RpcErrors.RpcErrors500.RandomIdDuplicate.ThrowRpcError();
                }

                reservedInThisCall.Add(randomId);

                byte[]? value;
                try
                {
                    value = await distributedCache.GetAsync(GetCacheKey(senderUserId, randomId)).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    logger.GetSentRandomIdFailed(ex, senderUserId, randomId);
                    continue;
                }

                if (value != null)
                {
                    RpcErrors.RpcErrors500.RandomIdDuplicate.ThrowRpcError();
                }

                try
                {
                    await distributedCache.SetAsync(
                        GetCacheKey(senderUserId, randomId),
                        PendingValue,
                        new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = PendingLifetime }).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    logger.ReservePendingRandomIdFailed(ex, senderUserId, randomId);
                }
            }
        }
        catch
        {
            // Roll back any reservations acquired in this call so a partial batch failure does not poison unused ids.
            foreach (var reservedId in reservedInThisCall)
            {
                _pendingRandomIds.TryRemove((senderUserId, reservedId), out _);
            }

            throw;
        }
    }

    public async Task SaveRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds)
    {
        var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheLifetime };
        foreach (var randomId in randomIds)
        {
            if (randomId == 0)
            {
                continue;
            }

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
        }
    }

    public async Task ReleaseRandomIdsAsync(long senderUserId, IReadOnlyCollection<long> randomIds)
    {
        foreach (var randomId in randomIds)
        {
            if (randomId == 0)
            {
                continue;
            }

            _pendingRandomIds.TryRemove((senderUserId, randomId), out _);
            try
            {
                await distributedCache.RemoveAsync(GetCacheKey(senderUserId, randomId)).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.ReleasePendingRandomIdFailed(ex, senderUserId, randomId);
            }
        }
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
