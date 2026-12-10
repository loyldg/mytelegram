namespace MyTelegram.Services.Services;

public class QueuedObjectMessageSender(
    IMessageQueueProcessor<ISessionMessage> sessionMessageQueueProcessor,
    IAccessHashHelper2 accessHashHelper2)
    : IObjectMessageSender, ITransientDependency
{
    public Task PushSessionMessageToAuthKeyIdAsync<TData>(long authKeyId,
        TData data,
        int pts = 0,
        int? qts = null) where TData : IObject
    {
        sessionMessageQueueProcessor.Enqueue(new LayeredAuthKeyIdMessageCreatedIntegrationEvent(
            authKeyId,
                data.ToBytes(),
                pts,
                qts),
            authKeyId);

        return Task.CompletedTask;
    }

    public Task PushMessageToPeerAsync<TData>(Peer peer,
        TData data,
        long? excludeAuthKeyId = null,
        long? excludeUserId = null,
        long? onlySendToUserId = null,
        long? onlySendToThisAuthKeyId = null,
        int pts = 0,
        int? qts = null,
        PushData? pushData = null,
        List<long>? excludeUserIds = null
        ) where TData : IObject
    {
        sessionMessageQueueProcessor.Enqueue(new LayeredPushMessageCreatedIntegrationEvent(peer.PeerType,
                peer.PeerId,
                data.ToBytes(),
                excludeAuthKeyId,
                excludeUserId,
                onlySendToUserId,
                onlySendToThisAuthKeyId,
                pts,
                qts,
                PushData: pushData,
                excludeUserIds
            ),
            peer.PeerId);

        return Task.CompletedTask;
    }

    public Task SendMessageToPeerAsync<TData>(RequestInfo requestInfo,
        TData data) where TData : IObject
    {
        UpdateAccessHashIfNeeded(requestInfo, data);

        sessionMessageQueueProcessor.Enqueue(new DataResultResponseReceivedEvent(requestInfo.ConnectionId,
                requestInfo.PermAuthKeyId,
                requestInfo.AuthKeyId, requestInfo.SessionId, requestInfo.ReqMsgId, Array.Empty<byte>())
        {
            DataObject = data
        },
            GetQueueKey(requestInfo.PermAuthKeyId, requestInfo.AuthKeyId));

        return Task.CompletedTask;
    }

    public Task SendFileDataToPeerAsync<TData>(RequestInfo requestInfo,
        TData data) where TData : IObject
    {
        UpdateAccessHashIfNeeded(requestInfo, data);

        sessionMessageQueueProcessor.Enqueue(new FileDataResultResponseReceivedEvent(requestInfo.ConnectionId,
                requestInfo.PermAuthKeyId,
                requestInfo.AuthKeyId, requestInfo.SessionId, requestInfo.ReqMsgId, data.ToBytes()),
            GetQueueKey(requestInfo.PermAuthKeyId, requestInfo.AuthKeyId));

        return Task.CompletedTask;
    }

    public Task SendRpcMessageToClientAsync<TData>(RequestInfo requestInfo,
        TData data,
        int pts = 0) where TData : IObject
    {
        UpdateAccessHashIfNeeded(requestInfo, data);

        return SendRpcMessageToClientAsync(requestInfo.ConnectionId, requestInfo.AuthKeyId, requestInfo.SessionId, requestInfo.ReqMsgId, data, pts, requestInfo.PermAuthKeyId);
    }

    public Task SendRpcMessageToClientAsync<TData>(
        string connectionId,
        long tempAuthKeyId,
        long sessionId,
        long reqMsgId, TData data, int pts = 0, long permAuthKeyId = 0) where TData : IObject
    {
        var rpcResult = CreateRpcResult(reqMsgId, data);

        sessionMessageQueueProcessor.Enqueue(new DataResultResponseReceivedEvent(connectionId, permAuthKeyId, tempAuthKeyId, sessionId, reqMsgId, Array.Empty<byte>())
        {
            DataObject = rpcResult
        },
            GetQueueKey(permAuthKeyId, tempAuthKeyId));

        return Task.CompletedTask;
    }

    public Task SendRpcMessageToClientAsync<TData>(RequestInfo requestInfo, TData data,
        long authKeyId, long permAuthKeyId, long userId,
        int pts = 0) where TData : IObject
    {
        UpdateAccessHashIfNeeded(requestInfo, data);

        var rpcResult = CreateRpcResult(requestInfo.ReqMsgId, data);
        sessionMessageQueueProcessor.Enqueue(
            new DataResultResponseWithUserIdReceivedEvent(requestInfo.ConnectionId, requestInfo.AuthKeyId, requestInfo.SessionId, requestInfo.ReqMsgId, rpcResult.ToBytes(), userId, authKeyId,
                permAuthKeyId),
            GetQueueKey(requestInfo.PermAuthKeyId, requestInfo.AuthKeyId));

        return Task.CompletedTask;
    }

    // Keys not bound to a perm auth key have PermAuthKeyId 0: their responses must not all share queue 0
    private static long GetQueueKey(long permAuthKeyId, long authKeyId) =>
        permAuthKeyId != 0 ? permAuthKeyId : authKeyId;

    private TRpcResult CreateRpcResult<TData>(long reqMsgId, TData data) where TData : IObject
    {
        //var newData = data;
        var rpcResult = new TRpcResult { ReqMsgId = reqMsgId, Result = data };

        //var length = data.GetLength();
        //if (length > 500)
        //{
        //    var gzipPacked = new TGzipPacked
        //    {
        //        PackedData = gzipHelper.Compress(newData.ToBytes())
        //    };
        //    rpcResult.Result = gzipPacked;
        //}

        return rpcResult;
    }

    private void UpdateAccessHashIfNeeded(RequestInfo requestInfo, IObject data)
    {
        if (data is IAccessHashOwner o)
        {
            foreach (var hasAccessHash in o.GetAccessHashes())
            {
                hasAccessHash.AccessHash = accessHashHelper2.GenerateAccessHash(requestInfo.UserId,
                    requestInfo.AccessHashKeyId, hasAccessHash.Id, (AccessHashType)hasAccessHash.AccessHashType2);

                //Console.WriteLine($"Update access hash:UserId:{requestInfo.UserId} AccessHashKeyId:{requestInfo.AccessHashKeyId} Id:{hasAccessHash.Id} {hasAccessHash.AccessHashType2} {hasAccessHash.AccessHash}");
            }
        }
    }
}