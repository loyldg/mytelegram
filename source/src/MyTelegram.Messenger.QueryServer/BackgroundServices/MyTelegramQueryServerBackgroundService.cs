using Microsoft.Extensions.Hosting;
using MyTelegram.Messenger.Services.Caching;

namespace MyTelegram.Messenger.QueryServer.BackgroundServices;

public class MyTelegramQueryServerBackgroundService(
    ILogger<MyTelegramQueryServerBackgroundService> logger,
    //IHandlerHelper handlerHelper,
    IMongoDbIndexesCreator mongoDbIndexesCreator,
    IInMemoryCacheLoader inMemoryCacheLoader,
    ILanguageCacheService languageCacheService)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.QueryServerStarting();
        await mongoDbIndexesCreator.CreateAllIndexesAsync();
        await inMemoryCacheLoader.LoadAsync();
        await languageCacheService.LoadAllLanguagesAsync();
        await languageCacheService.LoadAllLanguageTextAsync();

        logger.QueryServerStarted();
    }
}
