namespace MyTelegram.Services.Services;

public interface IInvokeAfterMsgProcessor
{
    void AddToRecentMessageIdList(long authKeyId, long messageId);

    void Enqueue(long invokeAfterMsgId,
        IRequestInput input,
        IObject query);

    bool ExistsInRecentMessageId(long authKeyId, long messageId);
    Task HandleAsync(long authKeyId, long reqMsgId);

    Task<IObject> HandleAsync(IRequestInput input,
        IObject query);

    ValueTask AddCompletedReqMsgIdAsync(long authKeyId, long reqMsgId);
    Task ProcessAsync(CancellationToken cancellationToken = default);
}