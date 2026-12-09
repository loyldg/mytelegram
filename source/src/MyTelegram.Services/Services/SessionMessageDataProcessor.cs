namespace MyTelegram.Services.Services;

public class SessionMessageDataProcessor(IEventBus eventBus, IGZipHelper gZipHelper,
    ILogger<SessionMessageDataProcessor> logger) : IDataProcessor<ISessionMessage>
{
    //private static readonly IGZipHelper gZipHelper = new GZipHelper();

    public async Task ProcessAsync(ISessionMessage data, CancellationToken cancellationToken = default)
    {
        try
        {
            switch (data)
            {
                case DataResultResponseReceivedEvent dataResultResponseReceivedEvent:

                    if (dataResultResponseReceivedEvent.DataObject is TRpcResult rpcResult)
                    {
                        using var writer = new ArrayPoolBufferWriter<byte>();
                        if (!TrySerializeRpcResult(rpcResult, writer))
                        {
                            await PublishInternalErrorAsync(dataResultResponseReceivedEvent, rpcResult.ReqMsgId);
                            break;
                        }
                        {
                            await eventBus.PublishAsync(dataResultResponseReceivedEvent with
                            {
                                DataObject = null,
                                Data = writer.WrittenMemory
                            });
                        }
                    }
                    else
                    {
                        if (dataResultResponseReceivedEvent.DataObject != null)
                        {
                            var expectedLength = Math.Max(dataResultResponseReceivedEvent.DataObject.GetLength(), 256);
                            using var writer = new ArrayPoolBufferWriter<byte>(expectedLength);
                            dataResultResponseReceivedEvent.DataObject.Serialize(writer);
                            await eventBus.PublishAsync(dataResultResponseReceivedEvent with
                            {
                                DataObject = null,
                                Data = writer.WrittenMemory
                            });
                        }
                    }

                    break;
                case DataResultResponseWithUserIdReceivedEvent dataResultResponseWithUserIdReceivedEvent:
                    await eventBus.PublishAsync(dataResultResponseWithUserIdReceivedEvent);
                    break;
                case FileDataResultResponseReceivedEvent fileDataResultResponseReceivedEvent:
                    await eventBus.PublishAsync(fileDataResultResponseReceivedEvent);
                    break;
                case LayeredAuthKeyIdMessageCreatedIntegrationEvent layeredAuthKeyIdMessageCreatedIntegrationEvent:
                    await eventBus.PublishAsync(layeredAuthKeyIdMessageCreatedIntegrationEvent);
                    break;
                case LayeredPushMessageCreatedIntegrationEvent layeredPushMessageCreatedIntegrationEvent:
                    await eventBus.PublishAsync(layeredPushMessageCreatedIntegrationEvent);
                    break;
                case PushMessageToPeerEvent pushMessageToPeerEvent:
                    await eventBus.PublishAsync(pushMessageToPeerEvent);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(data));
            }
        }
        finally
        {
            data.MemoryOwner?.Dispose();
        }
    }

    private bool TrySerializeRpcResult(TRpcResult rpcResult, ArrayPoolBufferWriter<byte> writer)
    {
        try
        {
            rpcResult.Serialize(writer);

            return true;
        }
        catch (Exception ex)
        {
            // A result that can not be serialized (for example a required string that is null) must not leave the
            // client waiting for an answer that never comes
            logger.RpcResultSerializationFailed(ex, rpcResult.ReqMsgId, rpcResult.Result?.GetType().Name);

            return false;
        }
    }

    private async Task PublishInternalErrorAsync(DataResultResponseReceivedEvent response, long reqMsgId)
    {
        using var writer = new ArrayPoolBufferWriter<byte>();
        new TRpcResult
        {
            ReqMsgId = reqMsgId,
            Result = new TRpcError
            {
                ErrorCode = MyTelegramConsts.InternalErrorCode,
                ErrorMessage = MyTelegramConsts.InternalErrorMessage
            }
        }.Serialize(writer);

        // Awaited so the writer is not returned to the pool while the event is published
        await eventBus.PublishAsync(response with
        {
            DataObject = null,
            Data = writer.WrittenMemory
        });
    }
}