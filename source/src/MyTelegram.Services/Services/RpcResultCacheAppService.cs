using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace MyTelegram.Services.Services;

public class RpcResultCacheAppService(ILogger<RpcResultCacheAppService> logger, IScheduleAppService scheduleAppService)
    : IRpcResultCacheAppService, ISingletonDependency
{
    private readonly TimeSpan _cacheExpireTimeSpan =
        TimeSpan.FromSeconds(MyTelegramConsts.MaxTimeDiffSeconds);

    private readonly int _maxRpcResultCacheCount = 200000;
    private readonly ConcurrentDictionary<(long UserId, long ReqMsgId), IObject> _rpcResults = new();
    private long _removedCount;
    private long _totalCount;

    public bool TryGetRpcResult(long userId,
        long reqMsgId,
        [NotNullWhen(true)] out IObject? rpcResult)
    {
        return _rpcResults.TryGetValue((userId, reqMsgId), out rpcResult);
    }

    public bool TryAdd(long userId,
        long reqMsgId,
        IObject rpcResult)
    {
        if (_rpcResults.Count >= _maxRpcResultCacheCount)
        {
            return false;
        }

        var key = (userId, reqMsgId);
        if (!_rpcResults.TryAdd(key, rpcResult))
        {
            return false;
        }

        Interlocked.Increment(ref _totalCount);
        scheduleAppService.Execute(() =>
        {
            if (_rpcResults.TryRemove(new KeyValuePair<(long UserId, long ReqMsgId), IObject>(key, rpcResult)))
            {
                var removed = Interlocked.Increment(ref _removedCount);
                logger.RpcResultCacheEntryRemoved(_rpcResults.Count, _totalCount);
                if (removed % 1000 == 0)
                {
                    logger.RpcResultCacheStatistics(_rpcResults.Count, _totalCount);
                }
            }
        }, _cacheExpireTimeSpan);

        return true;
    }
}