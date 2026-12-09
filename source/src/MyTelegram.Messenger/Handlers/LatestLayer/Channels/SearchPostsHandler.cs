namespace MyTelegram.Messenger.Handlers.LatestLayer.Channels;
/// <summary>
/// Globally search for posts from public <a href="https://corefork.telegram.org/api/channel">channels »</a> (<em>including</em> those we aren't a member of) containing either a specific hashtag, <em>or</em> a full text query.Exactly one of <code>query</code> and <code>hashtag</code> must be set.
/// Possible errors
/// Code Type Description
/// 420 FROZEN_METHOD_INVALID The current account is <a href="https://corefork.telegram.org/api/auth#frozen-accounts">frozen</a>, and thus cannot execute the specified action.
/// 403 PREMIUM_ACCOUNT_REQUIRED A premium account is required to execute this action.
/// <para><c>See <a href="https://corefork.telegram.org/method/channels.searchPosts"/> </c></para>
/// </summary>
/// <remarks>
/// Access: [User ✔] [Bot ✖] [Anonymous ✖]
/// </remarks>
public sealed class SearchPostsHandler(
    IQueryProcessor queryProcessor,
    ITokenizer tokenizer,
    IChatConverterService chatConverterService,
    IUserConverterService userConverterService,
    IMessageConverterService messageConverterService,
    IPeerHelper peerHelper,
    IMessageAppService messageAppService)
    : RpcResultObjectHandler<MyTelegram.Schema.Channels.RequestSearchPosts, MyTelegram.Schema.Messages.IMessages>
{
    protected override async Task<MyTelegram.Schema.Messages.IMessages> HandleCoreAsync(IRequestInput input, MyTelegram.Schema.Channels.RequestSearchPosts obj)
    {
        var hasHashtag = !string.IsNullOrWhiteSpace(obj.Hashtag);
        var hasQuery = !string.IsNullOrWhiteSpace(obj.Query);
        if (hasHashtag == hasQuery)
        {
            if (hasHashtag)
            {
                RpcErrors.RpcErrors400.HashtagInvalid.ThrowRpcError();
            }
            else
            {
                RpcErrors.RpcErrors400.SearchQueryEmpty.ThrowRpcError();
            }
        }

        var peer = peerHelper.GetPeer(obj.OffsetPeer, input.UserId);
        var tokens = hasQuery ? tokenizer.BuildSearchTokens(obj.Query) : null;
        var limit = obj.Limit > 0 ? obj.Limit : 20;

        var fetchedMessages = await queryProcessor.ProcessAsync(
            new SearchPostsQuery(obj.Hashtag, obj.Query, tokens, obj.OffsetRate, peer.PeerId, obj.OffsetId, limit + 1));
        var hasMore = fetchedMessages.Count > limit;
        var messageReadModels = hasMore ? fetchedMessages.Take(limit).ToList() : fetchedMessages.ToList();
        var messages = messageConverterService.ToMessageList(input.UserId, messageReadModels, [], []);
        var (userIds, channelIds) = messageAppService.GetExtraPeerIds(messageReadModels);
        var channelIdList = channelIds.ToList();
        var channelMemberReadModels = channelIdList.Count == 0
            ? []
            : await queryProcessor.ProcessAsync(new GetChannelMemberListByChannelIdListQuery(input.UserId, channelIdList));
        var channels = channelIdList.Count == 0
            ? []
            : await chatConverterService.GetChannelListAsync(input, channelIdList, channelMemberReadModels);
        var users = userIds.Count == 0
            ? []
            : await userConverterService.GetUserListAsync(input, userIds.ToList(), false, false);

        var totalCount = await queryProcessor.ProcessAsync(new GetPostsCountQuery(obj.Hashtag, obj.Query, tokens));
        int? nextRate = hasMore && messageReadModels.Count > 0 ? messageReadModels.Min(p => p.Date) : null;

        return new TMessagesSlice
        {
            Count = Math.Max(messages.Count, totalCount),
            Chats = [.. channels],
            Messages = [.. messages],
            Users = [.. users],
            NextRate = nextRate,
            Topics = []
        };
    }
}
