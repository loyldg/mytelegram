using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.Converters.ConverterServices;

public class DialogConverterService(
    IUserConverterService userConverterService,
    IChatConverterService chatConverterService,
    IMessageConverterService messageConverterService,
    IDraftMessageConverter draftMessageConverter,
    IPeerNotifySettingsConverter peerNotifySettingsConverter,
    IDialogConverter dialogConverter,
    IQueryProcessor queryProcessor,
    IUpdateLogService updateLogService
    ) : IDialogConverterService, ITransientDependency
{
    public async Task<IDialogs> ToDialogsAsync(IRequestWithAccessHashKeyId request, GetDialogOutput output)
    {
        var dialogs = new List<IDialog>();
        var channels = output.ChannelList.ToDictionary(k => k.ChannelId);
        var channelBoxes = output.DialogList
            .Where(p => p.ToPeerType == PeerType.Channel)
            .Select(p => new UpdateBoxKey(UpdateBoxType.Channel, p.ToPeerId))
            .Distinct()
            .ToList();
        var channelCommittedPts = channelBoxes.Count > 0
            ? (await updateLogService.GetCommittedStatesAsync(channelBoxes))
                .ToDictionary(k => k.Box.OwnerId, v => v.CommittedPts)
            : new Dictionary<long, int>();
        var collapsedInDialogs = new HashSet<long>();
        var missingNotifyIds = output.DialogList
            .Where(d => d.PeerNotifySettings == null)
            .Select(d => PeerNotifySettingsId.Create2(d.OwnerId, PeerNotifyType.Peer, d.ToPeerId).Value)
            .Distinct()
            .ToList();
        var notifySettingsMap = missingNotifyIds.Count > 0
            ? (await queryProcessor.ProcessAsync(new GetPeerNotifySettingsListQuery(missingNotifyIds)))
                .ToDictionary(k => k.Id)
            : new Dictionary<string, IPeerNotifySettingsReadModel>();

        foreach (var dialogReadModel in output.DialogList)
        {
            IChannelReadModel? channelReadModel = null;
            if (dialogReadModel.ToPeerType == PeerType.Channel)
            {
                channels.TryGetValue(dialogReadModel.ToPeerId, out channelReadModel);
            }

            notifySettingsMap.TryGetValue(
                PeerNotifySettingsId.Create2(dialogReadModel.OwnerId, PeerNotifyType.Peer, dialogReadModel.ToPeerId).Value,
                out var fallbackNotifySettings);
            var dialog = ToDialog(dialogReadModel, channelReadModel, fallbackNotifySettings);
            if (dialogReadModel.ToPeerType == PeerType.Channel &&
                dialog is TDialog tDialog &&
                channelCommittedPts.TryGetValue(dialogReadModel.ToPeerId, out var committedPts))
            {
                tDialog.Pts = committedPts;
            }
            dialogs.Add(dialog);

            if (dialogReadModel.Collapsed)
            {
                collapsedInDialogs.Add(dialogReadModel.ToPeerId);
            }
        }

        var users = await userConverterService.ToUserListAsync(request, output.UserList, output.PhotoList, output.ContactList);
        var channelList = chatConverterService.ToChannelList(request,
            output.ChannelList,
            output.PhotoList,
            output.ChannelMemberList
        );
        var allMessages = output.MessageList.ToList();
        foreach (var channel in channelList)
        {
            if (channel is TChannelForbidden channelForbidden)
            {
                allMessages.RemoveAll(p => p.ToPeerId == channelForbidden.Id);
            }

            if (channel is TCommunity community)
            {
                if (collapsedInDialogs.Contains(channel.Id))
                {
                    community.CollapsedInDialogs = true;
                }
            }
        }

        var messages = messageConverterService
            .ToMessageList(output.SelfUserId, allMessages, output.PollList, output.ChosenPollOptions);

        if (dialogs.Count == output.Limit)
        {
            return new TDialogsSlice
            {
                Chats = [.. channelList],
                Dialogs = [.. dialogs],
                Messages = [.. messages],
                Users = [.. users],
                Count = output.TotalCount
            };
        }
        return new TDialogs
        {
            Chats = [.. channelList],
            Dialogs = [.. dialogs],
            Messages = [.. messages],
            Users = [.. users],
        };
    }

    public async Task<IPeerDialogs> ToPeerDialogsAsync(IRequestWithAccessHashKeyId request, GetDialogOutput output)
    {
        var dialogs = await ToDialogsAsync(request, output);
        var pts = output.CachedPts;
        return dialogs switch
        {
            TDialogs dialogs1 => new TPeerDialogs
            {
                Chats = dialogs1.Chats,
                Dialogs = dialogs1.Dialogs,
                Messages = dialogs1.Messages,
                Users = dialogs1.Users,
                State = new TState
                {
                    Pts = pts,
                    Date = DateTime.UtcNow.ToTimestamp(),
                    Qts = 0,
                    UnreadCount = 0
                }
            },
            TDialogsSlice dialogsSlice => new TPeerDialogs
            {
                Chats = dialogsSlice.Chats,
                Dialogs = dialogsSlice.Dialogs,
                Messages = dialogsSlice.Messages,
                Users = dialogsSlice.Users,
                State = new TState
                {
                    Pts = pts,
                    Date = DateTime.UtcNow.ToTimestamp(),
                    Qts = 0,
                    UnreadCount = 0
                }
            },
            _ => throw new ArgumentOutOfRangeException(nameof(output))
        };
    }

    private IDialog ToDialog(IDialogReadModel dialogReadModel,
        IChannelReadModel? channelReadModel,
        IPeerNotifySettingsReadModel? fallbackNotifySettings)
    {
        var peerNotifySettings = dialogReadModel.PeerNotifySettings ??
                                 fallbackNotifySettings?.PeerNotifySettings ??
                                 peerNotifySettingsConverter.ToPeerNotifySettings(dialogReadModel.NotifySettings ?? PeerNotifySettings.DefaultSettings);
        var dialog = dialogConverter.ToDialog(dialogReadModel, channelReadModel, peerNotifySettings);

        if (dialogReadModel.Draft != null)
        {
            if (dialog is TDialog layeredDialog)
            {
                var draftMessage = draftMessageConverter.ToDraftMessage(dialogReadModel.Draft);
                layeredDialog.Draft = draftMessage;
            }
        }

        return dialog;
    }
}