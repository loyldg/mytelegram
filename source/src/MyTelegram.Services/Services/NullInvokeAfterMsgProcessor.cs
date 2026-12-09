namespace MyTelegram.Services.Services;

public sealed class NullInvokeAfterMsgProcessor : IInvokeAfterMsgProcessor
{
    public void AddToRecentMessageIdList(long authKeyId, long messageId)
    {
    }

    public void Enqueue(long invokeAfterMsgId, IRequestInput input, IObject query)
    {
    }

    public bool ExistsInRecentMessageId(long authKeyId, long messageId) => false;

    public Task HandleAsync(long authKeyId, long reqMsgId) => Task.CompletedTask;

    public Task<IObject> HandleAsync(IRequestInput input, IObject query) =>
        throw new NotSupportedException("InvokeAfterMsgProcessor is disabled in this service.");

    public ValueTask AddCompletedReqMsgIdAsync(long authKeyId, long reqMsgId) => ValueTask.CompletedTask;

    public Task ProcessAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
