namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Get a list of <a href="https://corefork.telegram.org/api/channel">channels/supergroups</a> we left, requires a <a href="https://corefork.telegram.org/api/takeout">takeout session, see here » for more info</a>.
/// Possible errors
/// Code Type Description
/// 400 TAKEOUT_INVALID The specified takeout ID is invalid.
/// 403 TAKEOUT_REQUIRED A <a href="https://corefork.telegram.org/api/takeout">takeout</a> session needs to be initialized first, <a href="https://corefork.telegram.org/api/takeout">see here » for more info</a>.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.getLeftChannels"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class GetLeftChannelsHandler(IQueryProcessor queryProcessor, IChatConverterService chatConverterService) : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestGetLeftChannels, MyTelegram.Schema.Messages.IChats>
{
    private const int PageSize = 100;

    protected override async Task<MyTelegram.Schema.Messages.IChats> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Channels.RequestGetLeftChannels obj)
    {
        // offset is the number of left channels already returned, not a channel id
        var offset = Math.Max(obj.Offset, 0);
        var leftChannelIds = await queryProcessor.ProcessAsync(new GetLeftChannelIdsQuery(input.UserId, Skip: offset, Limit: PageSize));
        var channels = leftChannelIds.Count > 0
            ? await chatConverterService.GetChannelListAsync(input, [.. leftChannelIds])
            : [];

        if (offset == 0 && leftChannelIds.Count < PageSize)
        {
            return new TChats
            {
                Chats = [.. channels]
            };
        }

        // The client stops at messages.chats or at an empty messages.chatsSlice page
        var totalCount = await queryProcessor.ProcessAsync(new GetLeftChannelCountQuery(input.UserId));
        return new TChatsSlice
        {
            Chats = [.. channels],
            Count = totalCount
        };
    }
}
