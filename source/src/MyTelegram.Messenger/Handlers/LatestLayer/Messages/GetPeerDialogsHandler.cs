using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Messages;
/// <summary>
/// Get dialog info of specified peers
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 FROZEN_PARTICIPANT_MISSING The current account is <a href="https://corefork.telegram.org/api/auth#frozen-accounts">frozen</a>, and cannot access the specified peer.
/// 400 INPUT_PEERS_EMPTY The specified peer array is empty.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PEER_ID_INVALID The provided peer id is invalid.
/// <para><c>See <a href="https://corefork.telegram.org/method/messages.getPeerDialogs"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class GetPeerDialogsHandler(IDialogAppService dialogAppService, IPeerHelper peerHelper, IQueryProcessor queryProcessor, IUserConverterService userConverterService, IDialogConverterService dialogConverterService, IUpdateLogService updateLogService, IUpdateDifferenceService updateDifferenceService) : RpcResultObjectHandler<MyTelegram.Schema.Messages.RequestGetPeerDialogs, MyTelegram.Schema.Messages.IPeerDialogs>
{
    protected override async Task<IPeerDialogs> HandleCoreAsync(IRequestInput input, RequestGetPeerDialogs obj)
    {
        var userId = input.UserId;
        var peerList = new List<Peer>();
        foreach (var inputDialogPeer in obj.Peers)
        {
            switch (inputDialogPeer)
            {
                case TInputDialogPeer dialogPeer when dialogPeer.Peer is TInputPeerSelf || dialogPeer.Peer is TInputPeerEmpty:
                    continue;
                case TInputDialogPeer dialogPeer:
                    {
                        var peer = peerHelper.GetPeer(dialogPeer.Peer, userId);
                        peerList.Add(peer);
                        break;
                    }

                case TInputDialogPeerFolder inputDialogPeerFolder:
                    {
                        var peers = await queryProcessor.ProcessAsync(new GetDialogsByFolderIdQuery(userId, inputDialogPeerFolder.FolderId));
                        peerList.AddRange(peers);
                    }

                    break;
            }
        }

        var limit = peerList.Count == 0 ? 10 : peerList.Count;
        var output = await dialogAppService.GetDialogsAsync(new GetDialogInput { OwnerId = userId, Limit = limit, PeerIdList = peerList.Select(p => p.PeerId).ToList() });
        var peerDialogs = await dialogConverterService.ToPeerDialogsAsync(input, output);
        foreach (var dialog in peerDialogs.Dialogs)
        {
            switch (dialog)
            {
                case Schema.TDialog d:
                    var m = output.MessageList.FirstOrDefault(p => p.MessageId == d.TopMessage);
                    break;
                case TDialogFolder dialogFolder:
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(dialog));
            }
        }

        if (peerDialogs.Dialogs.Count == 0)
        {
            var userIds = peerList.Where(p => p.PeerType == PeerType.User).Select(p => p.PeerId).Distinct().ToList();
            var users = await userConverterService.GetUserListAsync(input, userIds, false, false);
            var channels = output.ChannelList.ToDictionary(k => k.ChannelId, v => v);
            var channelBoxes = peerList
                .Where(p => p.PeerType == PeerType.Channel)
                .Select(p => new UpdateBoxKey(UpdateBoxType.Channel, p.PeerId))
                .Distinct()
                .ToList();
            var channelCommittedPts = channelBoxes.Count > 0
                ? (await updateLogService.GetCommittedStatesAsync(channelBoxes))
                    .ToDictionary(k => k.Box.OwnerId, v => v.CommittedPts)
                : new Dictionary<long, int>();
            var notifySettingsIds = peerList
                .Select(p => PeerNotifySettingsId.Create2(userId, PeerNotifyType.Peer, p.PeerId).Value)
                .ToList();
            var notifySettingsMap = notifySettingsIds.Count > 0
                ? (await queryProcessor.ProcessAsync(new GetPeerNotifySettingsListQuery(notifySettingsIds)))
                    .ToDictionary(k => k.Id)
                : new Dictionary<string, IPeerNotifySettingsReadModel>();
            peerDialogs.Dialogs = [..peerList.Select(p =>
            {
                var notifyId = PeerNotifySettingsId.Create2(userId, PeerNotifyType.Peer, p.PeerId);
                var notifySettings = notifySettingsMap.TryGetValue(notifyId.Value, out var notifyReadModel) &&
                                     notifyReadModel.PeerNotifySettings != null
                    ? notifyReadModel.PeerNotifySettings
                    : new TPeerNotifySettings();
                var d = new TDialog
                {
                    Peer = p.ToPeer(),
                    NotifySettings = notifySettings,
                };
                if (p.PeerType == PeerType.Channel)
                {
                    if (channels.TryGetValue(p.PeerId, out var channel))
                    {
                        d.TopMessage = channel.TopMessageId;
                        d.Pts = channelCommittedPts.TryGetValue(p.PeerId, out var committedPts)
                            ? committedPts
                            : channel.Pts;
                    }
                }

                return d;
            })];
            if (peerDialogs.Users == null)
            {
                peerDialogs.Users = [];
            }

            foreach (var user in users)
            {
                peerDialogs.Users.Add(user);
            }
        }

        var statePts = await updateDifferenceService.GetUserPtsAsync(input.UserId);
        var stateSeq = await updateDifferenceService.GetUserSeqAsync(input.UserId);
        peerDialogs.State = new TState
        {
            Pts = statePts,
            Seq = stateSeq,
            UnreadCount = 0,
            Date = CurrentDate
        };
        return peerDialogs;
    }
}