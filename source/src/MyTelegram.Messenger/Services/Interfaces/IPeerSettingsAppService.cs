namespace MyTelegram.Messenger.Services.Interfaces;

public interface IPeerSettingsAppService
{
    Task<PeerSettings> GetAsync(long userId,
        Peer peer);

    Task<IPeerSettingsReadModel?> GetPeerSettingsAsync(long userId, long peerId);

    Task ApplyUserPeerSettingsAsync(
        MyTelegram.Schema.IPeerSettings settings,
        long selfUserId,
        long targetUserId,
        IPeerSettingsReadModel? peerSettingsReadModel,
        IContactReadModel? targetUserContactReadModel,
        bool isBlocked,
        bool hasOutgoingMessage = false);

    /// <param name="hasOutgoingMessage">True when the caller knows that the user has already sent a message to the peer</param>
    Task<MyTelegram.Schema.IPeerSettings> BuildPeerSettingsForUpdateAsync(long selfUserId, Peer peer, int layer = Layers.LayerLatest,
        bool hasOutgoingMessage = false);

    Task<List<PeerSettings>> GetPeerSettingsListAsync(GetPeerSettingsListInput input);
}