using Microsoft.Extensions.Hosting;

namespace MyTelegram.Messenger.CommandServer.BackgroundServices;

public class ChannelViewsBackgroundService(IChannelMessageViewsAppService channelMessageViewsAppService,
    ILogger<ChannelViewsBackgroundService> logger) : BackgroundService
{
    // Rotation is checked and the filters are saved periodically, so that a crash only loses a few minutes of data
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        channelMessageViewsAppService.LoadViewsFilters();

        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                channelMessageViewsAppService.RotateDaily();
                channelMessageViewsAppService.SaveViewsFilters();
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);

        logger.SavingChannelMessageViewsFilterData();
        channelMessageViewsAppService.SaveViewsFilters();
        logger.ChannelMessageViewsFilterDataSaved();
    }
}
