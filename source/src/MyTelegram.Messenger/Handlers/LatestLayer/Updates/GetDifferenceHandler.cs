using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.Handlers.LatestLayer.Updates;
/// <summary>
/// Get new <a href="https://corefork.telegram.org/api/updates">updates</a>.
/// Possible errors
/// Code Type Description
/// 400 CDN_METHOD_INVALID You can't call this method in a CDN DC.
/// 400 CHANNEL_INVALID The provided channel is invalid.
/// 400 CHANNEL_PRIVATE You haven't joined this channel/supergroup.
/// 400 CHAT_NOT_MODIFIED No changes were made to chat information because the new information you passed is identical to the current information.
/// 403 CHAT_WRITE_FORBIDDEN You can't write in this chat.
/// 400 DATE_EMPTY Date empty.
/// 400 MSG_ID_INVALID Invalid message ID provided.
/// 400 PERSISTENT_TIMESTAMP_EMPTY Persistent timestamp empty.
/// 400 PERSISTENT_TIMESTAMP_INVALID Persistent timestamp invalid.
/// 500 RANDOM_ID_DUPLICATE You provided a random ID that was already used.
/// 400 USERNAME_INVALID The provided username is not valid.
/// 400 USER_NOT_PARTICIPANT You're not a member of this supergroup/channel.
/// <para><c>See <a href="https://corefork.telegram.org/method/updates.getDifference"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✔] [Anonymous ✖]
/// </remarks>
public sealed class GetDifferenceHandler(
    IUpdateDifferenceService updateDifferenceService,
    IUpdateLogService updateLogService,
    IMessageAppService messageAppService,
    IQueryProcessor queryProcessor,
    IDifferenceConverterService differenceConverterService) : RpcResultObjectHandler<RequestGetDifference, IDifference>
{
    protected override async Task<IDifference> HandleCoreAsync(IRequestInput input, RequestGetDifference obj)
    {
        var userId = input.UserId;
        if (userId == 0)
        {
            return new TDifferenceEmpty
            {
                Date = CurrentDate
            };
        }

        var clientPts = Math.Max(obj.Pts, 0);
        var clientQts = Math.Max(obj.Qts, 0);
        if (clientQts > 0 && input.PermAuthKeyId != 0)
        {
            // Passing qts to updates.getDifference implicitly acknowledges earlier encrypted messages for this device
            await updateLogService.RedactQtsEntriesAsync(UpdateBoxKey.ForQts(userId), input.PermAuthKeyId, clientQts);
        }
        var joinedChannelIdList = await queryProcessor.ProcessAsync(new GetChannelIdListByMemberUserIdQuery(userId));
        var difference = await updateDifferenceService.GetUserDifferenceAsync(new UserDifferenceRequest(userId,
            clientPts,
            obj.Date,
            obj.PtsLimit,
            obj.PtsTotalLimit,
            // tdesktop does not handle updates.differenceTooLong
            input.DeviceType != DeviceType.Desktop,
            joinedChannelIdList.ToList(),
            obj.Qts,
            obj.QtsLimit,
            input.PermAuthKeyId));

        if (difference.Kind == UpdateDifferenceKind.TooLong)
        {
            return new TDifferenceTooLong { Pts = difference.StatePts };
        }


        if (difference.Kind == UpdateDifferenceKind.Empty)
        {
            // The client keeps its own state
            return new TDifferenceEmpty
            {
                Date = CurrentDate,
                Seq = difference.StateSeq
            };
        }

        var isSlice = difference.Kind == UpdateDifferenceKind.Slice;
        var state = new TState
        {
            // Keep the client's original date on intermediate slices so the final page evaluates
            // updateChannelTooLong against the user's true offline timestamp.
            Date = isSlice ? obj.Date : CurrentDate,
            Pts = difference.StatePts,
            Seq = difference.StateSeq,
            UnreadCount = 0
        };
        var peers = await messageAppService.GetPeersAsync(userId, difference.Users, difference.Chats);

        return await differenceConverterService.ToDifferenceAsync(input, peers, difference.NewMessages,
            difference.OtherUpdates, state, isSlice);
    }
}
