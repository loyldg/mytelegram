using MyTelegram.Schema.Updates;

namespace MyTelegram.Messenger.TLObjectConverters.Mappers;

public class CustomObjectMapper : ILayeredMapper,
    IObjectMapper<SearchGlobalInput, GetMessagesQuery>,
    IObjectMapper<SearchInput, GetMessagesQuery>,
    IObjectMapper<GetHistoryInput, GetMessagesQuery>,
    IObjectMapper<GetMessagesInput, GetMessagesQuery>,
    IObjectMapper<GetRepliesInput, GetMessagesQuery>,
                                                  ITransientDependency
{
    public GetMessagesQuery Map(GetHistoryInput source)
    {
        return Map(source, null!);
    }

    public GetMessagesQuery Map(GetHistoryInput source,
        GetMessagesQuery destination)
    {
        return new GetMessagesQuery(source.OwnerPeerId,
            MessageType.Unknown,
            null,
            [],
            source.ChannelHistoryMinId,
            source.Limit,
            null,
            source.Peer,
            source.SelfUserId,
            0);
    }

    public GetMessagesQuery Map(GetMessagesInput source)
    {
        return Map(source, null!);
    }

    public GetMessagesQuery Map(GetMessagesInput source,
        GetMessagesQuery destination)
    {
        return new GetMessagesQuery(source.OwnerPeerId,
            MessageType.Unknown,
            null,
            source.MessageIdList,
            source.ChannelHistoryMinId,
            source.Limit,
            null,
            source.Peer,
            source.SelfUserId,
            0);
    }

    public GetMessagesQuery? Map(GetRepliesInput source)
    {
        return Map(source, null!);
    }

    public GetMessagesQuery? Map(GetRepliesInput source,
        GetMessagesQuery destination)
    {
        return new GetMessagesQuery(source.OwnerPeerId,
            MessageType.Unknown,
            null,
            [],
            source.ChannelHistoryMinId,
            source.Limit,
            null,
            null,
            source.SelfUserId,
            0,
            ReplyToMsgId: source.ReplyToMsgId,
            TopMsgId: source.TopMsgId
            );
    }

    public GetMessagesQuery Map(SearchGlobalInput source)
    {
        return Map(source, null!);
    }

    public GetMessagesQuery Map(SearchGlobalInput source,
        GetMessagesQuery destination)
    {
        return new GetMessagesQuery(source.OwnerPeerId,
                source.MessageType,
                source.Q,
                [],
                0,
                source.Limit,
                null,
                null,
                source.SelfUserId,
                0,
                BroadcastsOnly: source.BroadcastsOnly,
                GroupsOnly: source.GroupsOnly,
                UsersOnly: source.UsersOnly,
                Tokens: source.Tokens,
                SearchFilter: source.SearchFilter,
                HasFolderFilter: source.HasFolderFilter,
                FolderUserPeerIds: source.FolderUserPeerIds,
                ExcludedFolderUserPeerIds: source.ExcludedFolderUserPeerIds
            )
        {
            IsSearchGlobal = source.IsSearchGlobal,
            JoinedChannelIdList = source.JoinedChannelList
        };
    }

    public GetMessagesQuery Map(SearchInput source)
    {
        return Map(source, null!);
    }

    public GetMessagesQuery Map(SearchInput source,
        GetMessagesQuery destination)
    {
        return new GetMessagesQuery(source.OwnerPeerId,
            source.MessageType,
            source.Q,
            [],
            source.ChannelHistoryMinId,
            source.Limit,
            null,
            source.Peer,
            source.SelfUserId,
            0,
            TopMsgId: source.TopMsgId,
            Tokens: source.Tokens,
            SearchFilter: source.SearchFilter,
            FromPeerId: source.FromPeerId
            );
    }
}