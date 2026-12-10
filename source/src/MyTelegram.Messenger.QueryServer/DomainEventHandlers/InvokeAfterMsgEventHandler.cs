using IInvokeAfterMsgProcessor = MyTelegram.Services.Services.IInvokeAfterMsgProcessor;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class InvokeAfterMsgEventHandler(IInvokeAfterMsgProcessor invokeAfterMsgProcessor) : ISubscribeSynchronousToAll
{
    public async Task HandleAsync(IReadOnlyCollection<IDomainEvent> domainEvents,
        CancellationToken cancellationToken)
    {
        foreach (var domainEvent in domainEvents)
        {
            var aggregateEvent = domainEvent.GetAggregateEvent();

            //var reqMsgId = aggregateEvent switch
            //{
            //    IHasRequestInfo hasRequestInfo => hasRequestInfo.RequestInfo.AddRequestIdToCache ? hasRequestInfo.RequestInfo.ReqMsgId : 0,
            //    _ => 0L
            //};
            //if (reqMsgId == 0)
            //{
            //    continue;
            //}

            if (aggregateEvent is IHasRequestInfo hasRequestInfo)
            {
                var reqMsgId = hasRequestInfo.RequestInfo.ReqMsgId;
                if (reqMsgId != 0)
                {
                    var authKeyId = hasRequestInfo.RequestInfo.AuthKeyId;
                    // Handed to the processor loop (concurrency limit, logged failures)
                    await invokeAfterMsgProcessor.AddCompletedReqMsgIdAsync(authKeyId, reqMsgId);
                }
            }

        }
    }
}
