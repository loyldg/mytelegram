using MyTelegram.Domain.Aggregates.RpcResult;
using MyTelegram.Domain.Aggregates.Updates;

namespace MyTelegram.Messenger.DomainEventHandlers;

public abstract class DomainEventHandlerBase(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IUpdateLogWriter updateLogWriter,
    ILogger? logger = null
)
{
    protected static long? GetExcludeAuthKeyId(RequestInfo requestInfo)
    {
        if (requestInfo.PermAuthKeyId != 0)
        {
            return requestInfo.PermAuthKeyId;
        }

        return requestInfo.AuthKeyId != 0 ? requestInfo.AuthKeyId : null;
    }

    protected async Task PushUpdatesToChannelMemberAsync(
        Peer senderPeer,
        Peer channelPeer,
        IUpdates updates,
        long? excludeAuthKeyId = null,
        long? excludeUserId = null,
        long? onlySendToUserId = null,
        long? onlySendToThisAuthKeyId = null,
        UpdatesType updatesType = UpdatesType.Updates,
        int pts = 0,
        bool skipSaveUpdates = false
    )
    {
        if (!skipSaveUpdates)
        {
            updates = await SavePushUpdatesAsync(
                channelPeer.PeerId,
                updates,
                pts,
                excludeAuthKeyId,
                excludeUserId,
                onlySendToUserId,
                onlySendToThisAuthKeyId,
                [senderPeer.PeerId],
                updatesType: updatesType
            );
        }

        await objectMessageSender.PushMessageToPeerAsync(
            channelPeer,
            updates,
            excludeAuthKeyId,
            excludeUserId,
            onlySendToUserId,
            onlySendToThisAuthKeyId,
            pts
        );
    }

    protected async Task PushUpdatesToChannelSingleMemberAsync(
        long channelId,
        Peer channelMemberPeer,
        IUpdates updates,
        long? excludeAuthKeyId = null,
        long? excludeUserId = null,
        long? onlySendToUserId = null,
        long? onlySendToThisAuthKeyId = null,
        int pts = 0,
        UpdatesType updatesType = UpdatesType.Updates,
        long? senderUserId = null
    )
    {
        updates = await SavePushUpdatesAsync(
            channelId,
            updates,
            pts,
            excludeAuthKeyId,
            excludeUserId,
            onlySendToUserId,
            onlySendToThisAuthKeyId,
            updatesType: updatesType
        );
        await objectMessageSender.PushMessageToPeerAsync(
            channelMemberPeer,
            updates,
            excludeAuthKeyId,
            excludeUserId,
            onlySendToUserId,
            onlySendToThisAuthKeyId,
            pts
        );
    }

    protected async Task PushUpdatesToPeerAsync(
        Peer toPeer,
        IUpdates updates,
        long? excludeAuthKeyId = null,
        long? excludeUserId = null,
        long? onlySendToUserId = null,
        long? onlySendToThisAuthKeyId = null,
        int pts = 0,
        UpdatesType updatesType = UpdatesType.Updates,
        long? senderUserId = null,
        bool skipSaveUpdates = false,
        PushData? pushData = null,
        List<long>? excludeUserIds = null
    )
    {
        List<long>? users = null;
        List<long>? chats = null;
        if (toPeer.PeerType == PeerType.User)
        {
            users = [toPeer.PeerId];
            if (senderUserId.HasValue)
            {
                users.Add(senderUserId.Value);
            }
        }
        else if (toPeer.PeerType == PeerType.Channel || toPeer.PeerType == PeerType.Chat)
        {
            chats = [toPeer.PeerId];
        }

        if (!skipSaveUpdates)
        {
            updates = await SavePushUpdatesAsync(
                toPeer.PeerId,
                updates,
                pts,
                excludeAuthKeyId,
                excludeUserId,
                onlySendToUserId,
                onlySendToThisAuthKeyId,
                users,
                chats,
                updatesType
            );
        }

        await objectMessageSender.PushMessageToPeerAsync(
            toPeer,
            updates,
            excludeAuthKeyId,
            excludeUserId,
            onlySendToUserId,
            onlySendToThisAuthKeyId,
            pts,
            pushData: pushData,
            excludeUserIds: excludeUserIds
        );
    }

    protected Task ReplyRpcResultToSenderAsync(
        RequestInfo requestInfo,
        Peer toPeer,
        IUpdates updates,
        long selfUserId,
        int pts
    )
    {
        return SendRpcMessageToClientAsync(requestInfo, updates, selfUserId, pts, toPeer.PeerType);
    }

    /// <summary>
    /// Writes the pts-consuming updates to the update log of the owner (a user box or a channel box) before they are
    /// pushed. A failure is thrown: the updates are not pushed and the domain event is delivered again.
    /// </summary>
    /// <returns>The updates to push, with the seq of the owner when they changed its account state.</returns>
    protected Task<IUpdates> SavePushUpdatesAsync(
        long ownerPeerId,
        IUpdates updates,
        int pts,
        long? excludeAuthKeyId = null,
        long? excludeUserId = null,
        long? onlySendToUserId = null,
        long? onlySendToThisAuthKeyId = null,
        List<long>? users = null,
        List<long>? chats = null,
        UpdatesType updatesType = UpdatesType.Updates,
        int? messageId = null
    )
    {
        if (excludeAuthKeyId is not (null or 0) && HasSecretChatUpdate(updates))
        {
            return updateLogWriter.WriteUpdatesAsync(ownerPeerId, updates, onlySendToUserId, users, chats,
                CancellationToken.None, onlySendToThisAuthKeyId, excludeAuthKeyId);
        }

        return updateLogWriter.WriteUpdatesAsync(ownerPeerId, updates, onlySendToUserId, users, chats,
            onlyVisibleToAuthKeyId: onlySendToThisAuthKeyId);
    }

    private static bool HasSecretChatUpdate(IUpdates updates) => updates switch
    {
        TUpdateShort { Update: TUpdateEncryption } => true,
        TUpdates tUpdates => tUpdates.Updates.Any(u => u is TUpdateEncryption),
        TUpdatesCombined updatesCombined => updatesCombined.Updates.Any(u => u is TUpdateEncryption),
        _ => false
    };

    protected async Task PushMessageToPeerAsync<TData>(
        Peer toPeer,
        TData data,
        long? excludeAuthKeyId = null,
        long? excludeUserId = null,
        long? onlySendToUserId = null,
        long? onlySendToThisAuthKeyId = null,
        int pts = 0,
        UpdatesType updatesType = UpdatesType.Updates,
        long channelId = 0,
        PushData? pushData = null,
        List<long>? excludeUserIds = null
    )
        where TData : IObject
    {
        IObject dataToPush = data;
        if (data is IUpdates updates)
        {
            dataToPush = await SavePushUpdatesAsync(
                toPeer.PeerId,
                updates,
                pts,
                excludeAuthKeyId,
                excludeUserId,
                onlySendToThisAuthKeyId: onlySendToThisAuthKeyId,
                updatesType: updatesType
            );
        }
        await objectMessageSender.PushMessageToPeerAsync(
            toPeer,
            dataToPush,
            excludeAuthKeyId,
            excludeUserId,
            onlySendToUserId,
            onlySendToThisAuthKeyId,
            pts,
            pushData: pushData,
            excludeUserIds: excludeUserIds
        );
    }

    protected async Task PushMessageToAuthKeyIdAsync<TData>(
        Peer toPeer,
        TData data,
        long authKeyId,
        int? qts = null,
        UpdatesType updatesType = UpdatesType.Updates,
        PushData? pushData = null
    )
        where TData : IObject
    {
        IObject dataToPush = data;
        if (data is IUpdates updates)
        {
            dataToPush = await SavePushUpdatesAsync(
                toPeer.PeerId,
                updates,
                0,
                onlySendToThisAuthKeyId: authKeyId,
                updatesType: updatesType
            );
        }

        await objectMessageSender.PushMessageToPeerAsync(
            toPeer,
            dataToPush,
            onlySendToThisAuthKeyId: authKeyId,
            qts: qts,
            pushData: pushData
        );
    }

    protected async Task ReplyRpcMessageAndNotifySelfOtherDevicesAsync(
        RequestInfo requestInfo,
        IUpdates updates,
        int pts = 0,
        UpdatesType updatesType = UpdatesType.Updates,
        PeerType toPeerType = PeerType.User
    )
    {
        // Written before the reply, so the requesting device gets the same seq as the other devices
        var pushUpdates = await SavePushUpdatesAsync(
            requestInfo.UserId,
            updates,
            pts,
            requestInfo.PermAuthKeyId,
            users: [requestInfo.UserId],
            updatesType: updatesType
        );
        await SendRpcMessageToClientAsync(
            requestInfo,
            pushUpdates,
            requestInfo.UserId,
            pts,
            toPeerType
        );
        await PushUpdatesToPeerAsync(
            requestInfo.UserId.ToUserPeer(),
            pushUpdates,
            requestInfo.PermAuthKeyId,
            pts: pts,
            updatesType: updatesType,
            skipSaveUpdates: true
        );
    }

    protected async Task SendRpcMessageToClientAsync<TData>(
        RequestInfo requestInfo,
        TData data,
        long selfUserId = 0,
        int pts = 0,
        PeerType toPeerType = PeerType.User
    )
        where TData : IObject
    {
        if (requestInfo.ReqMsgId == 0)
        {
            return;
        }

        await objectMessageSender.SendRpcMessageToClientAsync(requestInfo, data);
        await SaveRpcResultAsync(requestInfo, data);
    }

    private Task SaveRpcResultAsync<TData>(
        RequestInfo requestInfo,
        TData data
    )
        where TData : IObject
    {
        if (requestInfo.IsSubRequest)
        {
            return Task.CompletedTask;
        }

        var command = new CreateRpcResultCommand(
            RpcResultId.Create(requestInfo.UserId, requestInfo.ReqMsgId),
            requestInfo,
            data.ToBytes());

        return commandBus.PublishAsync(command);
    }
}
