using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MyTelegram.Messenger.Services;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.BackgroundServices;

/// <summary>
/// Delivers the domain events again that were forwarded by the command server but not handled by the query server
/// (lost by the event bus, or an update log entry could not be written).
/// </summary>
public class UpdateOutboxRedeliveryBackgroundService(
    IUpdateOutboxStore updateOutboxStore,
    IEventHandler<DomainEventMessage> domainEventMessageHandler,
    IOptions<UpdateOutboxOptions> options,
    ILogger<UpdateOutboxRedeliveryBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.RedeliveryInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RedeliverAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.RedeliverUpdateOutboxRecordsFailed(ex);
            }
        }
    }

    public async Task<int> RedeliverAsync(CancellationToken cancellationToken = default)
    {
        var value = options.Value;
        var createdBefore = DateTimeOffset.UtcNow.Add(-value.RedeliveryDelay).ToUnixTimeMilliseconds();
        var records = await updateOutboxStore.GetPendingAsync(createdBefore, Math.Max(value.RedeliveryBatchSize, 1),
            cancellationToken);
        var count = 0;
        foreach (var record in records)
        {
            var updatedRecord = await updateOutboxStore.AddAttemptAsync(record.EventId, value.MaxAttempts, cancellationToken);
            if (updatedRecord == null)
            {
                // Handled meanwhile
                continue;
            }

            if (updatedRecord.Status == UpdateOutboxStatus.DeadLetter)
            {
                logger.UpdateOutboxDeadLetter(record.EventId, updatedRecord.Attempts);
                UpdateLogMetrics.DeadLetter();
                continue;
            }

            logger.UpdateOutboxRecordRedelivering(record.EventId, updatedRecord.Attempts);
            UpdateLogMetrics.Redelivered();
            await domainEventMessageHandler.HandleEventAsync(record.Message);
            count++;
        }

        return count;
    }
}
