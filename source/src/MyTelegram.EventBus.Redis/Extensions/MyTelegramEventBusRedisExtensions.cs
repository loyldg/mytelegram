using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace MyTelegram.EventBus.Redis.Extensions;

public static class MyTelegramEventBusRedisExtensions
{
    public static IServiceCollection AddMyTelegramRedisEventBus(this IServiceCollection services, IConfiguration configuration)
    {
        // Settings are read from EventBus:Redis (all optional, the defaults of EventBusRedisOptions apply)
        services.AddOptions<EventBusRedisOptions>()
            .Bind(configuration.GetSection("EventBus:Redis"));
        services.AddOptions<EventBusOptions>()
            .Bind(configuration.GetRequiredSection("EventBus"))
            ;

        services.AddTransient<IRabbitMqSerializer, RabbitMqSerializer>();
        services.AddSingleton<IEventBus, RedisStreamEventBus>();
        services.AddSingleton<IHostedService>(sp => (RedisStreamEventBus)sp.GetRequiredService<IEventBus>());

        return services;
    }
}
