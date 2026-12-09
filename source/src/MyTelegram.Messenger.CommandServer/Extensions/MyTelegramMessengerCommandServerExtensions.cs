using EventFlow.Core.Caching;
using EventFlow.MongoDB.Extensions;
using EventFlow.ReadStores;
using MyTelegram.EventBus.Extensions;
using MyTelegram.EventFlow.MongoDB.Extensions;
using MyTelegram.Messenger.CommandServer.EventHandlers;
using MyTelegram.Messenger.CommandServer.Services;
using MyTelegram.Messenger.NativeAot;
using MyTelegram.Messenger.Services.Impl;
using MyTelegram.QueryHandlers;
using MyTelegram.ReadModel.MongoDB;

namespace MyTelegram.Messenger.CommandServer.Extensions;

public static class MyTelegramMessengerCommandServerExtensions
{
    public static void AddEventHandlers(this IServiceCollection services)
    {
        services.AddSubscription<MessengerCommandDataReceivedEvent, MessengerEventHandler>();
        services.AddSubscription<NewDeviceCreatedEvent, MessengerEventHandler>();
        services.AddSubscription<BindUserIdToAuthKeyIntegrationEvent, MessengerEventHandler>();
        services.AddSubscription<AuthKeyUnRegisteredIntegrationEvent, MessengerEventHandler>();
    }

    public static void AddMyTelegramMessengerCommandServer(this IServiceCollection services,
        Action<IEventFlowOptions>? configure = null)
    {
        services.RegisterMongoDbSerializer();
        services.RegisterServices();
        services.AddMyTelegramMessengerServices();

        services.AddEventFlow(options =>
        {
            options.AddDefaults(typeof(MyTelegramMessengerServerExtensions).Assembly);
            options.AddDefaults(typeof(MyTelegram.Domain.Specs).Assembly);
            options.Configure(c => { c.IsAsynchronousSubscribersEnabled = true; });

            options.UseMongoDbEventStore();
            options.UseMongoDbSnapshotStore();

            options.AddMyTelegramMongoDbReadModel();
            options.AddMyTelegramQueryHandlers();

            options.AddSystemTextJson(jsonSerializerOptions =>
            {
                jsonSerializerOptions.AddSingleValueObjects(
                    new EventFlow.SystemTextJsonSingleValueObjectConverter<CacheKey>());
                jsonSerializerOptions.TypeInfoResolverChain.Add(MyMessengerJsonContext.Default);
            });
            configure?.Invoke(options);
        });
        services.AddEventStoreMongoDbContext();
        services.AddReadModelMongoDbContext();


        services.AddSingleton<IDispatchToReadStores, MyDispatchToReadStores>();
        services.AddSingleton<IDurableSagaStore, MongoDbDurableSagaStore>();
        services.AddTransient<global::EventFlow.EventStores.IAggregateStoreResilienceStrategy, MyAggregateStoreResilienceStrategy>();
        services.AddTransient<IDataProcessor<ImportContactsRequest>, ImportContactsDataProcessor>();
        services.AddEventHandlers();

    }
}
