using Microsoft.Extensions.Hosting;

namespace MyTelegram.Messenger.Services;

public class MessageQueueDataProcessorBackgroundService<TData>(
    IMessageQueueProcessor<TData> processor,
    ILogger<MessageQueueDataProcessorBackgroundService<TData>> logger)
    : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.ProcessorStarted(typeof(TData).Name);
        return processor.ProcessAsync(stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (processor is MessageQueueProcessor<TData> concrete)
        {
            await concrete.CompleteAndDrainAsync(cancellationToken).ConfigureAwait(false);
        }

        await base.StopAsync(cancellationToken).ConfigureAwait(false);
    }
}