using System.Diagnostics;

namespace MyTelegram.Services.Services;

public class DefaultDataProcessor<TData>(
    IHandlerHelper handlerHelper,
    IObjectMessageSender objectMessageSender,
    ILogger<DefaultDataProcessor<TData>> logger,
    IExceptionProcessor exceptionProcessor,
    IRequestHelper requestHelper,
    IInvokeAfterMsgProcessor invokeAfterMsgProcessor)
    : IDataProcessor<TData>
    where TData : DataReceivedEvent
{
    public virtual async Task ProcessAsync(TData obj, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        IObject? data = null;
        IObjectHandler? handler = null;
        var req = GetRequestInput(obj);
        var acquiredRequestCheck = false;
        var isDuplicateRequest = false;
        using var scope = logger.BeginRequestScope(obj.UserId, obj.ReqMsgId, obj.AuthKeyId, obj.ConnectionId);
        try
        {
            if (!handlerHelper.TryGetHandler(obj.ObjectId, out handler))
            {
                data = GetData(obj);
                throw new NotImplementedException($"Unsupported request: {obj.ObjectId:x8}");
            }

            data = GetData(obj);
            if (req.InvokeAfterMsgId != 0 &&
                handlerHelper.TryGetHandler(ObjectIdConsts.InvokeAfterMsgId, out var invokeAfterHandler))
            {
                var invokeAfterMsg = new RequestInvokeAfterMsg
                {
                    MsgId = req.InvokeAfterMsgId,
                    Query = data
                };
                data = invokeAfterMsg;
                req.ObjectId = ObjectIdConsts.InvokeAfterMsgId;
                handler = invokeAfterHandler;
            }

            bool needToCheckRequest = handler is IDistinctObjectHandler ||
                                      ObjectIdConsts.CommandServerHandlers.ContainsKey(req.ObjectId);

            if (!needToCheckRequest && data is IHasSubQuery subQuery)
            {
                needToCheckRequest =
                    ObjectIdConsts.CommandServerHandlers.ContainsKey(subQuery.Query.ConstructorId);

                if (!needToCheckRequest && subQuery.Query is IHasSubQuery subQuery2)
                {
                    needToCheckRequest =
                        ObjectIdConsts.CommandServerHandlers.ContainsKey(subQuery2.Query.ConstructorId);
                }
            }

            if (needToCheckRequest)
            {
                if (!await requestHelper.CheckRequestAsync(req))
                {
                    isDuplicateRequest = true;
                    return;
                }

                acquiredRequestCheck = true;
            }
            //ObjectIdConsts.AllHandlers.TryGetValue(req.ObjectId, out var handlerName);
            handlerHelper.TryGetHandlerName(req.ObjectId, out var handlerName);

            // Updates.getDifference and langpack.getDifference use the same handler name
            if (req.ObjectId == 0xcd984aa5)
            {
                handlerName = $"{handlerName}(langpack)";
            }

            if (data is IHasSubQuery)
            {
                handlerName = handlerHelper.GetHandlerFullName(data);
            }

            var r = await handler.HandleAsync(req, data);
            sw.Stop();
            logger.UserRequestHandled(
                obj.UserId,
                req.ReqMsgId,
                handlerName,
                obj.DeviceType,
                obj.Layer,
                sw.Elapsed.TotalMilliseconds
            );

            if (logger.IsEnabled(LogLevel.Trace))
            {
                logger.UserRequestDetails(
                    obj.UserId,
                    req.ReqMsgId,
                    handlerName,
                    sw.Elapsed.TotalMilliseconds,
                    data,
                    r
                );
            }

            if (r != null!)
            {
                await SendMessageToPeerAsync(req.ToRequestInfo(), r);
            }
        }
        catch (Exception ex)
        {
            if (acquiredRequestCheck)
            {
                requestHelper.ReleaseRequest(req);
            }

            await exceptionProcessor.HandleExceptionAsync(ex, req, data,
                handler?.GetType().Name);
        }
        finally
        {
            if (!isDuplicateRequest)
            {
                await invokeAfterMsgProcessor.AddCompletedReqMsgIdAsync(obj.AuthKeyId, obj.ReqMsgId);
            }

            if (obj is IMayHaveMemoryOwner mayHaveMemoryOwner)
            {
                mayHaveMemoryOwner.MemoryOwner?.Dispose();
            }
        }
    }

    protected virtual IObject GetData(TData obj)
    {
        return obj.Data.ToTObject<IObject>();
    }

    protected virtual IRequestInput GetRequestInput(TData obj)
    {
        var req = new RequestInput(
            obj.ConnectionId,
            obj.ConnectionType,
            obj.RequestId,
            obj.ObjectId,
            obj.ReqMsgId,
            obj.SeqNumber,
            obj.UserId,
            obj.AuthKeyId,
            obj.PermAuthKeyId,
            obj.Layer,
            obj.Date,
            obj.DeviceType,
            obj.ClientIp,
            obj.SessionId,
            obj.AccessHashKeyId,
            obj.InvokeAfterMsgId,
            obj.DcId
        )
        {
            TakeoutId = obj.TakeoutId
        };

        return req;
    }

    protected virtual Task SendMessageToPeerAsync(RequestInfo requestInfo,
        IObject data)
    {
        return objectMessageSender.SendMessageToPeerAsync(requestInfo, data);
    }
}