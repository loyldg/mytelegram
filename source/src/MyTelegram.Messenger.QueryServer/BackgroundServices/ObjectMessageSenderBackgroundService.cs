using Microsoft.Extensions.Hosting;

namespace MyTelegram.Messenger.QueryServer.BackgroundServices;

public class ObjectMessageSenderBackgroundService(
    IMessageQueueProcessor<ISessionMessage> processor,
    ILogger<ObjectMessageSenderBackgroundService> logger)
    : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.QueryObjectMessageSenderStarted();
        return processor.ProcessAsync(stoppingToken);
    }
}
