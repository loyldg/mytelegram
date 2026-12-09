namespace MyTelegram.QueryHandlers.Channel;

public class GetGroupsForDiscussionQueryHandler(
    IQueryOnlyReadModelStore<ChannelReadModel> store,
    IQueryOnlyReadModelStore<ChatAdminReadModel> chatAdminStore) :
    IQueryHandler<GetGroupsForDiscussionQuery, IReadOnlyCollection<IChannelReadModel>>
{
    public async Task<IReadOnlyCollection<IChannelReadModel>> ExecuteQueryAsync(GetGroupsForDiscussionQuery query, CancellationToken cancellationToken)
    {
        // Supergroups the user owns or can change the info of
        var adminReadModels = await chatAdminStore.FindAsync(p => p.UserId == query.UserId, cancellationToken: cancellationToken);
        var adminChannelIds = adminReadModels.Where(p => p.IsCreator || p.AdminRights.ChangeInfo).Select(p => p.PeerId).ToList();

        return await store.FindAsync(p =>
                (p.CreatorId == query.UserId || adminChannelIds.Contains(p.ChannelId)) &&
                !p.Broadcast && !p.IsDeleted &&
                p.LinkedChatId == null,
            cancellationToken: cancellationToken);
    }
}
