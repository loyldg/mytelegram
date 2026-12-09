namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Get info about a <a href="https://corefork.telegram.org/api/channel">channel/supergroup</a> participant
/// Possible errors
/// Code Type Description
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 406 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 403 CHAT_ADMIN_REQUIRED You must be an admin in this chat to do this.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PARTICIPANT_ID_INVALID The specified participant ID is invalid.
/// 400 USER_ID_INVALID The provided user ID is invalid.
/// 400 USER_NOT_PARTICIPANT You're not a member of this supergroup/channel.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.getParticipant"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class GetParticipantHandler(IQueryProcessor queryProcessor, IPeerHelper peerHelper, IChannelAppService channelAppService, IChatConverterService chatConverterService, IUserConverterService userConverterService, IRpcErrorHelper rpcErrorHelper, IPhotoAppService photoAppService) : RpcResultObjectHandler<RequestGetParticipant, MyTelegram.Schema.Channels.IChannelParticipant>
{
    protected override async Task<MyTelegram.Schema.Channels.IChannelParticipant> HandleCoreAsync(IRequestInput input, RequestGetParticipant obj)
    {
        var peer = peerHelper.GetPeer(obj.Participant, input.UserId);
        if (obj.Channel is TInputChannel inputChannel)
        {
            var channelReadModel = await channelAppService.GetAsync(inputChannel.ChannelId);

            // Non-members can not query participants of private channels
            if (await channelAppService.SendRpcErrorIfNotChannelMemberAsync(input, channelReadModel))
            {
                return null!;
            }

            // In broadcast channels non-admins can only get themselves
            if (peer.PeerId != input.UserId && channelReadModel.Broadcast &&
                channelReadModel.CreatorId != input.UserId &&
                channelReadModel.AdminList.All(p => p.UserId != input.UserId))
            {
                RpcErrors.RpcErrors400.ChatAdminRequired.ThrowRpcError();
            }

            var channelMemberReadModel = await queryProcessor.ProcessAsync(new GetChannelMemberByUserIdQuery(inputChannel.ChannelId, peer.PeerId));
            if (channelMemberReadModel == null && string.IsNullOrEmpty(channelReadModel.UserName))
            {
                RpcErrors.RpcErrors400.UserNotParticipant.ThrowRpcError();
            }

            var userId = channelMemberReadModel?.UserId ?? peer.PeerId;
            channelReadModel.ThrowExceptionIfChannelDeleted();
            var user = await userConverterService.GetUserAsync(input, userId, false, false);
            var photoReadModel = await photoAppService.GetAsync(channelReadModel!.PhotoId);
            var r = chatConverterService.ToChannelParticipant(input, channelReadModel, photoReadModel, channelMemberReadModel, user);
            return r;
        }

        throw new NotImplementedException();
    }
}