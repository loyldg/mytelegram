using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.BackgroundServices;

/// <summary>
/// Periodically advances boxes whose commit horizon is paused at a hole once <see cref="UpdateLogOptions.HoleTimeout"/>
/// has elapsed, so channels with expired holes still emit updateChannelTooLong without waiting for a direct read.
/// </summary>
public class UpdateLogHoleSweeperBackgroundService(
    IUpdateLogService updateLogService,
    IObjectMessageSender objectMessageSender,
    IOptions<UpdateLogOptions> options,
    ILogger<UpdateLogHoleSweeperBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var intervalSeconds = Math.Clamp(options.Value.HoleTimeout.TotalSeconds / 3, 1, 5);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(intervalSeconds));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                var advancedBoxes = await updateLogService.SweepPendingHolesAsync(stoppingToken);
                await NotifyAdvancedChannelsAsync(advancedBoxes);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.UpdateLogHoleSweepFailed(ex);
            }
        }
    }

    private async Task NotifyAdvancedChannelsAsync(IReadOnlyList<UpdateBoxState> advancedBoxes)
    {
        if (advancedBoxes.Count == 0)
        {
            return;
        }

        var date = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        foreach (var boxState in advancedBoxes)
        {
            if (boxState.Box.Type == UpdateBoxType.Channel)
            {
                try
                {
                    var updates = new TUpdateShort
                    {
                        Date = date,
                        Update = new TUpdateChannelTooLong
                        {
                            ChannelId = boxState.Box.OwnerId,
                            Pts = boxState.CommittedPts
                        }
                    };
                    await objectMessageSender.PushMessageToPeerAsync(
                        new Peer(PeerType.Channel, boxState.Box.OwnerId),
                        updates,
                        pts: boxState.CommittedPts);
                }
                catch (Exception ex)
                {
                    logger.UpdateLogHoleChannelNotifyFailed(ex, boxState.Box.OwnerId, boxState.CommittedPts);
                }
            }
            else if (boxState.Box.Type is UpdateBoxType.UserCommon or UpdateBoxType.Qts)
            {
                try
                {
                    await objectMessageSender.PushMessageToPeerAsync(
                        new Peer(PeerType.User, boxState.Box.OwnerId),
                        new TUpdatesTooLong(),
                        pts: boxState.Box.Type == UpdateBoxType.UserCommon ? boxState.CommittedPts : 0,
                        qts: boxState.Box.Type == UpdateBoxType.Qts ? boxState.CommittedPts : null);
                }
                catch (Exception ex)
                {
                    logger.UpdateLogHoleUserNotifyFailed(ex, boxState.Box.OwnerId, boxState.Box.Type, boxState.CommittedPts);
                }
            }
        }
    }
}
