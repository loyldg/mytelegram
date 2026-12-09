namespace MyTelegram.Abstractions;

public interface IMessageQueueProcessor<in TData>
{
    void Enqueue(TData message,
        long key);

    ValueTask EnqueueAsync(TData message,
        long key,
        CancellationToken cancellationToken = default)
    {
        Enqueue(message, key);
        return ValueTask.CompletedTask;
    }

    Task ProcessAsync(CancellationToken cancellationToken = default);
}