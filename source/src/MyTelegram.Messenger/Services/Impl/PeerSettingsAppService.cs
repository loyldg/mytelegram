namespace MyTelegram.Messenger.Services.Impl;

public class PeerSettingsAppService(
    IQueryProcessor queryProcessor,
    IContactAppService contactAppService,
    IUserAppService userAppService,
    ILayeredService<IPeerSettingsConverter> peerSettingsLayeredService) : IPeerSettingsAppService, ITransientDependency
{
    public async Task<PeerSettings> GetAsync(long userId,
        Peer peer)
    {
        if (userId == peer.PeerId)
        {
            return new PeerSettings();
        }

        var peerSettingsReadModel = await queryProcessor.ProcessAsync(new GetPeerSettingsQuery(userId, peer.PeerId));
        if (peerSettingsReadModel != null)
        {
            if (peerSettingsReadModel.HiddenPeerSettingsBar)
            {
                return new PeerSettings();
            }

            if (peerSettingsReadModel.PeerSettings != null)
            {
                return new PeerSettings
                {
                    AddContact = peerSettingsReadModel.PeerSettings.AddContact,
                    BlockContact = peerSettingsReadModel.PeerSettings.BlockContact,
                    NeedContactsException = peerSettingsReadModel.PeerSettings.NeedContactsException,
                    ReportGeo = peerSettingsReadModel.PeerSettings.ReportGeo,
                    ReportSpam = peerSettingsReadModel.PeerSettings.ReportSpam,
                    ShareContact = peerSettingsReadModel.PeerSettings.ShareContact,
                };
            }

            return new PeerSettings();
        }

        return new PeerSettings();
    }

    public Task<IPeerSettingsReadModel?> GetPeerSettingsAsync(long userId, long peerId)
    {
        if (userId == peerId)
        {
            return Task.FromResult<IPeerSettingsReadModel?>(null);
        }
        return queryProcessor.ProcessAsync(new GetPeerSettingsQuery(userId, peerId));
    }

    public async Task ApplyUserPeerSettingsAsync(
        MyTelegram.Schema.IPeerSettings settings,
        long selfUserId,
        long targetUserId,
        IPeerSettingsReadModel? peerSettingsReadModel,
        IContactReadModel? targetUserContactReadModel,
        bool isBlocked,
        bool hasOutgoingMessage = false)
    {
        if (isBlocked ||
            selfUserId == targetUserId ||
            targetUserId == MyTelegramConsts.NotificationServiceUserId)
        {
            settings.ReportSpam = false;
            settings.BlockContact = false;
            settings.AddContact = false;
            settings.ShareContact = false;
            settings.NeedContactsException = false;
            settings.Autoarchived = false;
            return;
        }

        if (peerSettingsReadModel?.HiddenPeerSettingsBar == true)
        {
            settings.ReportSpam = false;
            settings.BlockContact = false;
            settings.AddContact = false;
            settings.ShareContact = false;
            settings.NeedContactsException = false;
            return;
        }

        // The "report spam, block or add contact" bar is only for private chats started by the other user
        // that we have not replied to yet, otherwise only the "add contact" bar is shown.
        // Clients hide the emoji status of the user while report_spam is set.
        if (settings.ReportSpam && settings.BlockContact)
        {
            var dialogReadModel = hasOutgoingMessage
                ? null
                : await queryProcessor.ProcessAsync(
                    new GetDialogByIdQuery(DialogId.Create(selfUserId, PeerType.User, targetUserId).Value));
            if (dialogReadModel == null ||
                dialogReadModel.FirstMessageSenderUserId != targetUserId ||
                dialogReadModel.HasOutgoingMessage)
            {
                settings.ReportSpam = false;
                settings.BlockContact = false;
            }
        }
    }

    public async Task<MyTelegram.Schema.IPeerSettings> BuildPeerSettingsForUpdateAsync(long selfUserId, Peer peer, int layer = Layers.LayerLatest,
        bool hasOutgoingMessage = false)
    {
        if (peer.PeerType != PeerType.User ||
            peer.PeerId == selfUserId ||
            peer.PeerId == MyTelegramConsts.NotificationServiceUserId)
        {
            return new Schema.TPeerSettings();
        }

        var userReadModel = await userAppService.GetAsync(peer.PeerId, false);
        if (userReadModel == null || userReadModel.IsDeleted)
        {
            return new Schema.TPeerSettings();
        }

        var contactReadModels = await queryProcessor.ProcessAsync(new GetContactListBySelfIdAndTargetUserIdQuery(selfUserId, peer.PeerId));
        var contactType = contactAppService.GetContactType(selfUserId, peer.PeerId, contactReadModels);
        var targetUserContactReadModel = contactReadModels.FirstOrDefault(p => p.SelfUserId == peer.PeerId && p.TargetUserId == selfUserId);
        var peerSettingsReadModel = await GetPeerSettingsAsync(selfUserId, peer.PeerId);
        var settings = peerSettingsLayeredService.GetConverter(layer).ToPeerSettings(selfUserId, peer.PeerId, peerSettingsReadModel, contactType);

        await ApplyUserPeerSettingsAsync(settings, selfUserId, peer.PeerId, peerSettingsReadModel, targetUserContactReadModel,
            hasOutgoingMessage);

        return settings;
    }

    public Task<List<PeerSettings>> GetPeerSettingsListAsync(GetPeerSettingsListInput input)
    {
        return Task.FromResult(new List<PeerSettings>());
    }
}