using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Updates;
/// <summary>
/// Returns the difference between the current state of updates of a certain channel and transmitted.
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 403 CHANNEL_PUBLIC_GROUP_NA channel/supergroup not available.
/// 400 CHAT_NOT_MODIFIED No changes were made to chat information because the new information you passed is identical to the current information.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// 400 FROM_MESSAGE_BOT_DISABLED Bots can't use fromMessage min constructors.
/// 400 FROZEN_PARTICIPANT_MISSING The current account is <a href="https://corefork.telegram.org/api/auth#frozen-accounts">frozen</a>, and cannot access the specified peer.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 500 NEED_DOC_INVALID  
/// 400 PERSISTENT_TIMESTAMP_EMPTY Persistent timestamp empty.
/// 400 PERSISTENT_TIMESTAMP_INVALID Persistent timestamp invalid.
/// 500 PERSISTENT_TIMESTAMP_OUTDATED Channel internal replication issues, try again later (treat this like an RPC_CALL_FAIL).
/// 400 PINNED_DIALOGS_TOO_MUCH Too many pinned dialogs.
/// 400 RANGES_INVALID Invalid range provided.
/// 400 USER_BANNED_IN_CHANNEL You're banned from sending messages in supergroups/channels.
/// <para><c>See <a href="https://corefork.telegram.org/method/updates.getChannelDifference"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class GetChannelDifferenceHandler(
    IUpdateDifferenceService updateDifferenceService,
    IMessageAppService messageAppService,
    IQueryProcessor queryProcessor,
    IDifferenceConverterService differenceConverterService,
    IChannelAppService channelAppService,
    IDialogAppService dialogAppService,
    IDialogConverterService dialogConverterService)
    : RpcResultObjectHandler<MyTelegram.Schema.Updates.RequestGetChannelDifference, MyTelegram.Schema.Updates.IChannelDifference>
{
    private const int DefaultLimit = 100;
    private const int TimeoutSeconds = 30;

    protected override async Task<MyTelegram.Schema.Updates.IChannelDifference> HandleCoreAsync(IRequestInput input,
        MyTelegram.Schema.Updates.RequestGetChannelDifference obj)
    {
        if (obj.Channel is not TInputChannel inputChannel)
        {
            RpcErrors.RpcErrors400.ChannelInvalid.ThrowRpcError();
            return null!;
        }

        var channelId = inputChannel.ChannelId;
        var channelMemberReadModel = await queryProcessor.ProcessAsync(new GetChannelMemberByUserIdQuery(channelId, input.UserId));
        if (channelMemberReadModel is { Kicked: true })
        {
            RpcErrors.RpcErrors403.ChannelPublicGroupNa.ThrowRpcError();
        }

        await channelAppService.CheckPrivateChannelAccessAsync(input.UserId, channelId);
        var channelReadModel = await channelAppService.GetAsync(channelId, false);
        channelReadModel.ThrowExceptionIfChannelDeleted();

        var difference = await updateDifferenceService.GetChannelDifferenceAsync(new ChannelDifferenceRequest(input.UserId,
            channelId,
            Math.Max(obj.Pts, 0),
            obj.Limit <= 0 ? DefaultLimit : obj.Limit,
            obj.Filter));

        switch (difference.Kind)
        {
            case UpdateDifferenceKind.Empty:
                return new TChannelDifferenceEmpty { Final = true, Pts = difference.StatePts, Timeout = TimeoutSeconds };
            case UpdateDifferenceKind.TooLong:
                return await CreateTooLongAsync(input, channelReadModel, difference.StatePts);
        }

        var peers = await messageAppService.GetPeersAsync(input.UserId, difference.Users, difference.Chats);

        return await differenceConverterService.ToChannelDifferenceAsync(input, peers, difference.NewMessages,
            difference.OtherUpdates, difference.StatePts, difference.Kind != UpdateDifferenceKind.Slice, TimeoutSeconds);
    }

    /// <summary>
    /// The client drops its local channel history and continues from the dialog (with the pts of the log).
    /// </summary>
    private async Task<MyTelegram.Schema.Updates.IChannelDifference> CreateTooLongAsync(IRequestInput input,
        IChannelReadModel channelReadModel, int pts)
    {
        var output = await dialogAppService.GetDialogsAsync(new GetDialogInput
        {
            OwnerId = input.UserId,
            Limit = 1,
            PeerIdList = [channelReadModel.ChannelId]
        });
        var peerDialogs = await dialogConverterService.ToPeerDialogsAsync(input, output);
        var dialog = peerDialogs.Dialogs.OfType<TDialog>().FirstOrDefault() ?? new TDialog
        {
            Peer = new TPeerChannel { ChannelId = channelReadModel.ChannelId },
            TopMessage = channelReadModel.TopMessageId,
            NotifySettings = new TPeerNotifySettings()
        };
        dialog.Pts = pts;

        return new TChannelDifferenceTooLong
        {
            Final = true,
            Timeout = TimeoutSeconds,
            Dialog = dialog,
            Messages = peerDialogs.Messages,
            Chats = peerDialogs.Chats,
            Users = peerDialogs.Users
        };
    }
}
