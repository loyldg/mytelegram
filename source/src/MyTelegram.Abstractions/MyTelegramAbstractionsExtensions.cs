using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace MyTelegram.Abstractions;

public static class MyTelegramAbstractionsExtensions
{
    public static void RegisterServices(this IServiceCollection services, Assembly? assembly = null)
    {
        assembly ??= Assembly.GetCallingAssembly();

        var singletonMarker = typeof(ISingletonDependency);
        var transientMarker = typeof(ITransientDependency);

        foreach (var type in assembly.GetTypes())
        {
            if (!type.IsClass || type.IsAbstract)
            {
                continue;
            }

            var lifetime = type.GetInterfaces() switch
            {
                var interfaces when interfaces.Contains(singletonMarker)
                    => ServiceLifetime.Singleton,

                var interfaces when interfaces.Contains(transientMarker)
                    => ServiceLifetime.Transient,

                _ => (ServiceLifetime?)null
            };

            if (lifetime is null)
            {
                continue;
            }

            services.Add(new ServiceDescriptor(
                type,
                type,
                lifetime.Value));

            foreach (var serviceType in type.GetInterfaces())
            {
                if (serviceType == singletonMarker ||
                    serviceType == transientMarker ||
                    serviceType == typeof(IDisposable) ||
                    serviceType == typeof(IAsyncDisposable) ||
                    serviceType == typeof(IComparable) ||
                    (serviceType.IsGenericType && (
                        serviceType.GetGenericTypeDefinition() == typeof(IEquatable<>) ||
                        serviceType.GetGenericTypeDefinition() == typeof(IComparable<>))))
                {
                    continue;
                }

                if (lifetime.Value == ServiceLifetime.Singleton)
                {
                    var concreteType = type;
                    services.Add(new ServiceDescriptor(
                        serviceType,
                        sp => sp.GetRequiredService(concreteType),
                        ServiceLifetime.Singleton));
                }
                else
                {
                    services.Add(new ServiceDescriptor(
                        serviceType,
                        type,
                        lifetime.Value));
                }
            }
        }
    }
}