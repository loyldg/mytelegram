using EventFlow.Exceptions;

namespace MyTelegram.Services.Services;

public class ExceptionProcessor(
    ILogger<ExceptionProcessor> logger,
    IObjectMessageSender objectMessageSender,
    IEventBus eventBus)
    : IExceptionProcessor, ITransientDependency
{
    public Task HandleExceptionAsync(Exception ex, IRequestInput input, IObject? requestData, string? handlerName)
    {
        LogException(ex, input, requestData, handlerName);

        return ProcessExceptionCoreAsync(ex, input.UserId, input);
    }

    /// <summary>
    /// Expected client errors (4xx RPC errors) are logged without a stack trace; only server errors are logged as
    /// errors. The full client request payload is logged for errors and unsupported requests to aid diagnostics.
    /// </summary>
    private void LogException(Exception ex, IRequestInput input, IObject? requestData, string? handlerName)
    {
        var requestType = requestData?.GetType().Name;
        switch (ex)
        {
            case DuplicateOperationException:
                logger.DuplicateRequestIgnored(handlerName, input.UserId, input.ReqMsgId);
                return;
            case NotImplementedException:
                logger.UnsupportedRequest(requestType, handlerName, input.UserId, input.ReqMsgId, ex.Message,
                    requestData);
                return;
            case DomainError:
                logger.RequestDomainError(ex, handlerName, requestType, input.UserId, input.ReqMsgId,
                    input.AuthKeyId, requestData);
                return;
        }

        var rpcError = FindRpcError(ex);
        if (rpcError is { ErrorCode: < MyTelegramConsts.InternalErrorCode } clientError)
        {
            logger.RpcErrorReturnedToClient(clientError.ErrorCode, clientError.Message, handlerName, requestType,
                input, requestData);
            return;
        }

        logger.ServerRpcErrorReturned(ex, rpcError?.ErrorCode ?? MyTelegramConsts.InternalErrorCode,
            rpcError?.Message ?? MyTelegramConsts.InternalErrorMessage, handlerName, requestType, input, requestData);
    }

    private static RpcError? FindRpcError(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is RpcException rpcException)
            {
                return rpcException.RpcError;
            }
        }

        return null;
    }

    private async Task ProcessExceptionCoreAsync(Exception ex, long userId, IRequestInput input)
    {
        try
        {
            string errorMessage;
            int errorCode;
            switch (ex)
            {
                case DuplicateOperationException:
                    var eventData = new DuplicateCommandEvent(input.PermAuthKeyId, userId, input.ReqMsgId);
                    await eventBus.PublishAsync(eventData);
                    return;
                case NotImplementedException:
                    errorCode = MyTelegramConsts.InternalErrorCode;
                    errorMessage = "API NotImplemented";
                    break;

                case RpcException rpcException:
                    errorCode = rpcException.RpcError.ErrorCode;
                    errorMessage = rpcException.RpcError.Message;
                    break;

                case DomainError domainError:
                    errorCode = MyTelegramConsts.InternalErrorCode;
                    errorMessage = domainError.Message;
                    break;

                case SagaPublishException sagaPublishException:
                    if (sagaPublishException.InnerException is CommandException { InnerException: RpcException subInnerException })
                    {
                        errorCode = subInnerException.RpcError.ErrorCode;
                        errorMessage = subInnerException.RpcError.Message;
                    }
                    else
                    {
                        errorCode = MyTelegramConsts.InternalErrorCode;
                        errorMessage = MyTelegramConsts.InternalErrorMessage;
                    }
                    break;

                default:
                    errorCode = MyTelegramConsts.InternalErrorCode;
                    errorMessage = MyTelegramConsts.InternalErrorMessage;
                    break;
            }

            var rpcError = new TRpcError { ErrorCode = errorCode, ErrorMessage = errorMessage };
            var rpcResult = new TRpcResult { ReqMsgId = input.ReqMsgId, Result = rpcError };

            await objectMessageSender.SendMessageToPeerAsync(input.ToRequestInfo(), rpcResult);
        }
        catch (Exception ex2)
        {
            logger.RpcErrorSendFailed(ex2, userId, input.ReqMsgId, input.AuthKeyId);
        }
    }
}