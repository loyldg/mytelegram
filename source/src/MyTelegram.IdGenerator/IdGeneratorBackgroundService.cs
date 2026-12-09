using Microsoft.Extensions.Hosting;

namespace MyTelegram.IdGenerator;

/// <summary>
/// Gives back the unused part of idle id segments periodically, and of all segments when the server stops,
/// so that a planned restart does not leave gaps.
/// </summary>
public class IdGeneratorBackgroundService(
    HiLoIdGenerator idGenerator,
    IOptions<IdGeneratorOptions> options,
    ILogger<IdGeneratorBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.IdleSegmentCheckInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await idGenerator.ReleaseIdleSegmentsAsync(options.Value.IdleSegmentLifetime, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.ReleaseIdleIdSegmentsFailed(ex);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await idGenerator.ReleaseAllSegmentsAsync(cancellationToken);
        logger.IdSegmentsReleased();
    }
}
