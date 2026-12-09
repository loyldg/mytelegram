using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MyTelegram.IdGenerator;

public static class MyTelegramIdGeneratorExtensions
{
    /// <summary>
    /// Registers <see cref="HiLoIdGenerator"/> as the <see cref="IIdGenerator"/> of the process.
    /// </summary>
    public static IServiceCollection AddMyTelegramIdGenerator<TIdRangeStore>(this IServiceCollection services)
        where TIdRangeStore : class, IIdRangeStore
    {
        services.AddOptions<IdGeneratorOptions>().BindConfiguration("App:IdGenerator");
        services.AddSingleton<IIdRangeStore, TIdRangeStore>();
        services.AddSingleton<IIdFloorProvider, IdFloorProvider>();
        // IdFloorProvider reads the read models with the soft delete filter disabled
        services.TryAddSingleton<IQueryFilterScope, QueryFilterScope>();
        // One instance per process: the segments in memory must not be shared by several generators
        services.AddSingleton<HiLoIdGenerator>();
        services.AddSingleton<IIdGenerator>(serviceProvider => serviceProvider.GetRequiredService<HiLoIdGenerator>());
        services.AddHostedService<IdGeneratorBackgroundService>();

        return services;
    }
}
