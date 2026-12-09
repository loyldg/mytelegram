using Microsoft.Extensions.Hosting;

namespace MyTelegram.Messenger.QueryServer.BackgroundServices;

public class DataProcessorBackgroundService(
    IMessageQueueProcessor<MessengerQueryDataReceivedEvent> processor,
    ILogger<DataProcessorBackgroundService> logger)
    : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.DataProcessorStarted();
        return processor.ProcessAsync(stoppingToken);
    }
}