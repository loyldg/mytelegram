namespace MyTelegram.Messenger.Services.Impl;

public class NullDataProcessor<TData> : IDataProcessor<TData>
{
    public Task ProcessAsync(TData data, CancellationToken cancellationToken = default)
    {
        return Task.CompletedTask;
    }
}