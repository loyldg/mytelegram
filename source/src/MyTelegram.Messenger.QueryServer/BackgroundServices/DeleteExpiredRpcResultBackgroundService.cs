using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MyTelegram.Messenger.QueryServer.BackgroundServices;

public class DeleteExpiredRpcResultBackgroundService(ICommandBus commandBus,
    IOptionsMonitor<MyTelegramMessengerServerOptions> options,
    IQueryProcessor queryProcessor,
    ILogger<DeleteExpiredRpcResultBackgroundService> logger) : BackgroundService
{
    private readonly int _pageSize = 5000;
    private static readonly int IntervalSeconds = 300;
    private const int MaxConcurrentDeletes = 16;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(IntervalSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await DeleteExpiredRpcResultAsync(stoppingToken);
        }
    }

    private async Task DeleteExpiredRpcResultAsync(CancellationToken cancellationToken)
    {
        try
        {
            var minDate = DateTime.UtcNow.AddMinutes(-options.CurrentValue.RpcResultExpirationMinutes).ToTimestamp();
            var items = await queryProcessor.ProcessAsync(new GetRpcResultListQuery(minDate, _pageSize), cancellationToken);
            // Concurrent commands (each one is an aggregate of its own): 5000 sequential commands took minutes and
            // delayed the shutdown
            await Parallel.ForEachAsync(items,
                new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentDeletes, CancellationToken = cancellationToken },
                async (item, ct) =>
                {
                    var command = new DeleteRpcResultCommand(RpcResultId.Create(item.UserId, item.ReqMsgId));
                    await commandBus.PublishAsync(command, ct);
                });

            if (items.Count > 0)
            {
                logger.ExpiredRpcResultsDeleted(items.Count);
            }
        }
        catch (Exception ex)
        {
            logger.ExpiredRpcResultsDeleteFailed(ex);
        }
    }
}