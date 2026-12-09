using EventFlow.Core.Caching;
using EventFlow.MongoDB.Extensions;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MyTelegram.Caching.Redis;
using MyTelegram.Converters.Extensions;
using MyTelegram.Messenger.NativeAot;
using MyTelegram.Messenger.Services.Impl;
using MyTelegram.ReadModel.MongoDB;
using MyTelegram.ReadModel.ReadModelLocators;
using MyTelegram.Services.NativeAot;
using ChannelFullReadModel = MyTelegram.ReadModel.MongoDB.ChannelFullReadModel;
using ChannelReadModel = MyTelegram.ReadModel.MongoDB.ChannelReadModel;
using PhotoReadModel = MyTelegram.ReadModel.MongoDB.PhotoReadModel;
using UserReadModel = MyTelegram.ReadModel.MongoDB.UserReadModel;

namespace MyTelegram.Messenger.Extensions;

public static class MyTelegramMessengerServerExtensions
{
    public static IServiceCollection AddMyTelegramMessengerServices(this IServiceCollection services)
    {
        services.RegisterServices();
        services.AddMyTelegramHandlerServices();
        services.AddMyEventFlow();
        services.AddMyTelegramConverters();

        services.AddTransient<IChatInviteLinkHelper, ChatInviteLinkHelper>();
        services.AddSingleton(typeof(IDomainEventCacheHelper<>), typeof(DomainEventCacheHelper<>));
        //services.AddSingleton(typeof(IReadModelCacheHelper<>), typeof(ReadModelCacheHelper<>));
        services.AddSingleton(typeof(IInMemoryRepository<,>), typeof(InMemoryRepository<,>));

        services.AddTransient<ICachedReadModelManager, MultipleAggregateCachedReadModelManager<IUserReadModel, UserReadModel, IUserReadModelLocator>>();
        services.AddTransient<ICachedReadModelManager, MultipleAggregateCachedReadModelManager<IChannelReadModel, ChannelReadModel, IChannelReadModelLocator>>();
        services.AddTransient<ICachedReadModelManager, SingleAggregateCachedReadModelManager<IPhotoReadModel, PhotoReadModel>>();
        services.AddTransient<ICachedReadModelManager, MultipleAggregateCachedReadModelManager<IChannelFullReadModel, ChannelFullReadModel, IChannelFullReadModelLocator>>();
        //services.AddTransient<ICachedReadModelManager, SingleAggregateCachedReadModelManager<IPtsReadModel, PtsReadModel>>();
        //services.AddTransient<ICachedReadModelManager, SingleAggregateCachedReadModelManager<IPtsForAuthKeyIdReadModel, PtsForAuthKeyIdReadModel>>();

        services.AddCacheJsonSerializer(jsonOptions =>
        {
            jsonOptions.TypeInfoResolverChain.Add(MyJsonSerializeContext.Default);
            jsonOptions.TypeInfoResolverChain.Add(MyMessengerJsonContext.Default);
        });

        services.AddSystemTextJson(options =>
        {
            options.TypeInfoResolverChain.Add(MyMessengerJsonContext.Default);
        });

        services.AddTransient<IDataProcessor<ImportContactsRequest>, NullDataProcessor<ImportContactsRequest>>();
        services.AddMyTelegramIdGenerator<MongoDbIdRangeStore>();
        services.AddMyTelegramUpdateLog<MongoDbUpdateLogStore>();
        services.AddMyTelegramUpdateOutbox<MongoDbUpdateOutboxStore>();
        return services;
    }

    public static IServiceCollection AddMyTelegramUpdateLog<TUpdateLogStore>(this IServiceCollection services)
        where TUpdateLogStore : class, IUpdateLogStore
    {
        services.AddOptions<UpdateLogOptions>().BindConfiguration("App:UpdateLog");
        services.AddSingleton<IUpdateLogStore, TUpdateLogStore>();
        services.AddSingleton<IUpdateLogService, UpdateLogService>();
        services.AddSingleton<IUpdateLogWriter, UpdateLogWriter>();
        services.AddSingleton<IUpdateDifferenceService, UpdateDifferenceService>();
        services.TryAddSingleton<IUpdateLogPendingWriteChecker, NullUpdateLogPendingWriteChecker>();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IIdCounterCreationListener, UpdateBoxCounterCreationListener>());

        return services;
    }

    public static IServiceCollection AddMyTelegramUpdateOutbox<TUpdateOutboxStore>(this IServiceCollection services)
        where TUpdateOutboxStore : class, IUpdateOutboxStore
    {
        services.AddOptions<UpdateOutboxOptions>().BindConfiguration("App:UpdateOutbox");
        services.RemoveAll<IUpdateOutboxStore>();
        services.AddSingleton<IUpdateOutboxStore, TUpdateOutboxStore>();
        // A hole is not voided while the outbox may still deliver the event that writes it
        services.RemoveAll<IUpdateLogPendingWriteChecker>();
        services.AddSingleton<IUpdateLogPendingWriteChecker, UpdateOutboxPendingWriteChecker>();

        return services;
    }
}