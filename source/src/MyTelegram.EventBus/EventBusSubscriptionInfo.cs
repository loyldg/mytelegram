using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace MyTelegram.EventBus;

public class EventBusSubscriptionInfo
{
    public Dictionary<string, Type> EventTypes { get; } = [];
    public HashSet<string> RawDataHandledEventTypes { get; } = [];

    private readonly ConcurrentDictionary<Type, List<Func<object, IServiceProvider, Task>>> _handlers = new();
    public void Register<TEvent>() where TEvent : class
    {
        var eventType = typeof(TEvent);
        var handler = new Func<object, IServiceProvider, Task>(async (obj, sp) =>
        {
            await using var scope = sp.CreateAsyncScope();
            var typedHandlers = scope.ServiceProvider.GetKeyedServices<IEventHandler<TEvent>>(typeof(TEvent));
            foreach (var eventHandler in typedHandlers)
            {
                await eventHandler.HandleEventAsync((TEvent)obj).ConfigureAwait(false);
            }
        });
        _handlers.AddOrUpdate(eventType, _ => [handler], (_, list) =>
        {
            // Keep one dispatcher per TEvent since GetKeyedServices fans out to all registered handlers.
            return list;
        });
    }

    public bool TryGetHandlers(Type eventType, out List<Func<object, IServiceProvider, Task>>? handlers)
    {
        return _handlers.TryGetValue(eventType, out handlers);
    }
}