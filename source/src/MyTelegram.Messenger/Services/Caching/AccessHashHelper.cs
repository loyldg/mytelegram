namespace MyTelegram.Messenger.Services.Caching;

internal sealed class AccessHashHelper(
    IQueryProcessor queryProcessor,
    IReadModelCacheHelper<IUserReadModel> useReadModelCacheHelper,
    IAccessHashHelper2 accessHashHelper2,
    IPeerHelper peerHelper)
    : IAccessHashHelper, ISingletonDependency
{
    private readonly ConcurrentDictionary<long, long> _accessHashCaches = new();

    public void AddAccessHash(long id, long accessHash)
    {
        _accessHashCaches.TryAdd(id, accessHash);
    }


    public async Task CheckAccessHashAsync(IRequestWithAccessHashKeyId request, long id,
        long accessHash, AccessHashType? accessHashType = null)
    {
        if (!await IsAccessHashValidAsync(request, id, accessHash, accessHashType))
        {
            switch (accessHashType)
            {
                case AccessHashType.WallPaper:
                    RpcErrors.RpcErrors400.WallpaperInvalid.ThrowRpcError();
                    break;
                case AccessHashType.Theme:
                    RpcErrors.RpcErrors400.ThemeInvalid.ThrowRpcError();
                    break;
                case AccessHashType.GroupCall:
                    RpcErrors.RpcErrors400.GroupcallInvalid.ThrowRpcError();
                    break;
                case AccessHashType.StickerSet:
                    RpcErrors.RpcErrors400.StickersetInvalid.ThrowRpcError();
                    break;
                case AccessHashType.User:
                    RpcErrors.RpcErrors400.UserIdInvalid.ThrowRpcError();
                    break;
                case AccessHashType.Channel:
                    RpcErrors.RpcErrors400.ChannelIdInvalid.ThrowRpcError();
                    break;
                case AccessHashType.Document:
                    RpcErrors.RpcErrors400.DocumentInvalid.ThrowRpcError();
                    break;
                case AccessHashType.Photo:
                    RpcErrors.RpcErrors400.PhotoInvalid.ThrowRpcError();
                    break;
                case AccessHashType.Sticker:
                    RpcErrors.RpcErrors400.StickersetInvalid.ThrowRpcError();
                    break;
                default:
                    RpcErrors.RpcErrors400.PeerIdInvalid.ThrowRpcError();
                    break;
            }
        }
    }

    public Task CheckAccessHashAsync(IRequestWithAccessHashKeyId request, IInputPeer? inputPeer) =>
        inputPeer switch
        {
            TInputPeerChannel inputPeerChannel => CheckAccessHashAsync(request, inputPeerChannel.ChannelId,
                inputPeerChannel.AccessHash, AccessHashType.Channel),
            TInputPeerChannelFromMessage inputPeerChannelFromMessage => CheckAccessHashAsync(request, inputPeerChannelFromMessage
                .Peer),
            TInputPeerUser inputPeerUser => CheckAccessHashAsync(request, inputPeerUser.UserId, inputPeerUser.AccessHash, AccessHashType.User),
            TInputPeerUserFromMessage inputPeerUserFromMessage => CheckAccessHashAsync(request, inputPeerUserFromMessage.Peer),
            _ => Task.CompletedTask
        };

    public Task CheckAccessHashAsync(IRequestWithAccessHashKeyId request, IInputUser inputUser)
    {
        if (inputUser is TInputUser tInputUser)
        {
            return CheckAccessHashAsync(request, tInputUser.UserId, tInputUser.AccessHash);
        }

        return Task.CompletedTask;
    }

    public Task CheckAccessHashAsync(IRequestWithAccessHashKeyId request, IInputChannel inputChannel)
    {
        if (inputChannel is TInputChannel tInputChannel)
        {
            return CheckAccessHashAsync(request, tInputChannel.ChannelId, tInputChannel.AccessHash, AccessHashType.Channel);
        }

        return Task.CompletedTask;
    }

    public async Task<bool> IsAccessHashValidAsync(IRequestWithAccessHashKeyId request, long id,
                        long accessHash, AccessHashType? accessHashType = null)
    {
        if (accessHashType == null)
        {
            var peer = peerHelper.GetPeer(id);
            switch (peer.PeerType)
            {
                case PeerType.Channel:
                    accessHashType = AccessHashType.Channel;
                    break;
                case PeerType.User:
                    accessHashType = AccessHashType.User;
                    break;
                case PeerType.Self:
                    return true;
            }
        }

        switch (accessHashType)
        {
            case AccessHashType.User:
            case AccessHashType.Channel:
            case AccessHashType.Document:
            case AccessHashType.WallPaper:
            case AccessHashType.Photo:
            case AccessHashType.Sticker:
            case AccessHashType.StickerSet:
            case AccessHashType.Theme:
                return await accessHashHelper2.IsAccessHashValidAsync(request, id, accessHash, accessHashType);
        }

        if (_accessHashCaches.TryGetValue(id, out var cachedAccessHash))
        {
            return accessHash == cachedAccessHash;
        }

        return false;
    }
}

