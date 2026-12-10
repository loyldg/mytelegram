using Microsoft.Extensions.DependencyInjection;

namespace MyTelegram.Core;

public static class MyTelegramCoreExtensions
{
    public static IServiceCollection AddMyTelegramCoreServices(this IServiceCollection services)
    {
        services.RegisterServices(typeof(MyTelegramCoreExtensions).Assembly);
        services.AddSingleton<IObjectMapper, DefaultObjectMapper>();
        services.AddSingleton(typeof(IObjectMapper<>), typeof(DefaultObjectMapper<>));
        services.AddSingleton(typeof(IMessageQueueProcessor<>), typeof(MessageQueueProcessor<>));
        services.AddSingleton(typeof(IShardedMessageQueueProcessor<>), typeof(ShardedMessageQueueProcessor<>));

        return services;
    }

    /// <summary>
    /// Registers a <see cref="MessageQueueProcessor{TData}"/> with explicit limits, replacing the open generic
    /// registration for <typeparamref name="TData"/>.
    /// </summary>
    /// <param name="maxEnqueueWait">
    /// Set it when the producers are event bus consumers: a slow key then drops its items after this time instead
    /// of holding the shared consumer workers.
    /// </param>
    public static IServiceCollection AddMessageQueueProcessor<TData>(this IServiceCollection services,
        int maxInFlightItems,
        int? maxInFlightItemsPerKey = null,
        TimeSpan? maxEnqueueWait = null)
    {
        services.AddSingleton<IMessageQueueProcessor<TData>>(sp =>
            new MessageQueueProcessor<TData>(
                sp.GetRequiredService<IDataProcessor<TData>>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<MessageQueueProcessor<TData>>>(),
                maxInFlightItems,
                maxInFlightItemsPerKey,
                maxEnqueueWait));

        return services;
    }
}