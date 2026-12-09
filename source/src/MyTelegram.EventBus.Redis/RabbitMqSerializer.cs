using System.Buffers;
using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using MyTelegram.Abstractions;

namespace MyTelegram.EventBus.Redis;

public class RabbitMqSerializer(IServiceProvider serviceProvider, ILogger<RabbitMqSerializer> logger) : IRabbitMqSerializer
{
    private readonly ConcurrentDictionary<Type, IEventDataSerializer?> _serializerCache = new();

    public void Serialize<TData>(IBufferWriter<byte> writer, TData value)
    {
        if (GetSerializer(typeof(TData)) is IEventDataSerializer<TData> service)
        {
            service.Serialize(writer, value);
        }
        else
        {
            logger.LogWarning("Cannot find event data serializer for type: {Type}", typeof(TData).Name);
            throw new NotImplementedException($"Cannot find event data serializer for type: {typeof(TData).Name}");
        }
    }

    public TData Deserialize<TData>(ReadOnlyMemory<byte> value) where TData : class
    {
        if (GetSerializer(typeof(TData)) is IEventDataSerializer<TData> service)
        {
            return service.Deserialize(value);
        }

        logger.LogWarning("Cannot find event data serializer for type: {Type}", typeof(TData).Name);
        throw new NotImplementedException($"Cannot find event data serializer for type: {typeof(TData).Name}");
    }

    public object Deserialize(Type eventType, ReadOnlyMemory<byte> value)
    {
        var serializer = GetSerializer(eventType);
        if (serializer != null)
        {
            return serializer.Deserialize(eventType, value);
        }

        logger.LogWarning("Cannot find event data serializer for type: {Type}", eventType.Name);
        throw new NotImplementedException($"Cannot find event data serializer for type: {eventType.Name}");
    }

    private IEventDataSerializer? GetSerializer(Type eventType)
    {
        return _serializerCache.GetOrAdd(eventType, static (type, sp) =>
        {
            var serializerType = typeof(IEventDataSerializer<>).MakeGenericType(type);
            return sp.GetService(serializerType) as IEventDataSerializer;
        }, serviceProvider);
    }
}