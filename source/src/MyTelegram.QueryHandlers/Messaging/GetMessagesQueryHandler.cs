using System.Text.RegularExpressions;
using MyTelegram.Domain.Aggregates.Messaging;

namespace MyTelegram.QueryHandlers.Messaging;

// ReSharper disable once UnusedMember.Global
public class
    GetMessagesQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store,
        IQueryOnlyReadModelStore<MessageTokenReadModel> messageTokenStore) : IQueryHandler<GetMessagesQuery, IReadOnlyCollection<IMessageReadModel>>
{
    public async Task<IReadOnlyCollection<IMessageReadModel>> ExecuteQueryAsync(GetMessagesQuery query,
        CancellationToken cancellationToken)
    {
        if (query.Tokens?.Count > 0)
        {
            return await SearchByKeywordAsync(query, cancellationToken);
        }

        var predicate = BuildPredicate(query);

        if (query.IsSearchGlobal)
        {
            predicate = ApplySearchGlobalCursor(predicate, query);
            // Message ids of different peers are unrelated, so searchGlobal pages by (offset_rate, offset_peer, offset_id).
            if (query.Offset != null)
            {
                predicate = OffsetPagination.ApplyFilters(predicate, query.Offset, p => p.MessageId, p => p.Date);
            }

            return await store.FindAsync(predicate,
                0,
                query.Offset?.Limit ?? query.Limit,
                sort: new SortOptions<MessageReadModel>(p => p.Date, SortType.Descending)
                    .ThenBy(p => p.ToPeerId, SortType.Descending)
                    .ThenBy(p => p.MessageId, SortType.Descending),
                cancellationToken: cancellationToken);
        }

        if (query.Offset != null)
        {
            return await OffsetPagination.FindAsync(query.Offset,
                predicate,
                p => p.MessageId,
                p => p.Date,
                (filter, skip, limit, ascending) => store.FindAsync(filter,
                    skip,
                    limit,
                    sort: new SortOptions<MessageReadModel>(p => p.MessageId, ascending ? SortType.Ascending : SortType.Descending),
                    cancellationToken: cancellationToken));
        }

        if (query.SortByPtsAscending)
        {
            // updates.getDifference/getChannelDifference: the oldest changes after the client pts must be returned first
            return await store.FindAsync(predicate,
                0,
                query.Limit,
                sort: new SortOptions<MessageReadModel>(p => p.Pts, SortType.Ascending),
                cancellationToken: cancellationToken);
        }

        var result = await store.FindAsync(predicate,
               0,
               query.Limit,
               sort: new SortOptions<MessageReadModel>(p => p.MessageId, SortType.Descending),
               cancellationToken: cancellationToken);

        return result.OrderByDescending(p => p.MessageId).ToList();
    }

    internal static Expression<Func<MessageReadModel, bool>> ApplySearchGlobalCursor(
        Expression<Func<MessageReadModel, bool>> predicate,
        GetMessagesQuery query)
    {
        if (query.OffsetRate <= 0)
        {
            return predicate;
        }

        var offsetRate = query.OffsetRate;
        var offsetRateId = query.OffsetRateId;
        var offsetPeerId = query.OffsetPeerId;

        return offsetPeerId != 0
            ? predicate.And(p => p.Date < offsetRate ||
                                 (p.Date == offsetRate &&
                                  (p.ToPeerId < offsetPeerId ||
                                   (p.ToPeerId == offsetPeerId && p.MessageId < offsetRateId))))
            : predicate.And(p => p.Date < offsetRate || (p.Date == offsetRate && p.MessageId < offsetRateId));
    }

    internal static Expression<Func<MessageTokenReadModel, bool>> ApplySearchGlobalTokenCursor(
        Expression<Func<MessageTokenReadModel, bool>> predicate,
        GetMessagesQuery query)
    {
        if (query.OffsetRate <= 0)
        {
            return predicate;
        }

        var offsetRate = query.OffsetRate;
        var offsetRateId = query.OffsetRateId;
        var offsetPeerId = query.OffsetPeerId;

        return offsetPeerId != 0
            ? predicate.And(p => p.Date < offsetRate ||
                                 (p.Date == offsetRate &&
                                  (p.ToPeerId < offsetPeerId ||
                                   (p.ToPeerId == offsetPeerId && p.MessageId < offsetRateId))))
            : predicate.And(p => p.Date < offsetRate || (p.Date == offsetRate && p.MessageId < offsetRateId));
    }

    internal static Expression<Func<MessageReadModel, bool>> BuildPredicate(GetMessagesQuery query)
    {
        Expression<Func<MessageReadModel, bool>> predicate = BuildScopePredicate(query);

        predicate = predicate
            .WhereIf(query.MessageActionType.HasValue, p => p.MessageActionType == query.MessageActionType)
            .WhereIf(!string.IsNullOrEmpty(query.Q), p => Regex.IsMatch(p.Message, Regex.Escape(query.Q!), RegexOptions.IgnoreCase));

        predicate = ApplyFilterPredicate(predicate, query);

        predicate = predicate
            .WhereIf(query.MessageIdList?.Count > 0, p => query.MessageIdList!.Contains(p.MessageId))
            .WhereIf(query.ChannelHistoryMinId > 0, p => p.MessageId > query.ChannelHistoryMinId)
            .WhereIf(query.Pts > 0, p => p.Pts > query.Pts)
            .WhereIf(query.Peer != null && query.Peer.PeerType != PeerType.Empty,
                p => p.ToPeerType == query.Peer!.PeerType && p.ToPeerId == query.Peer.PeerId)
            .WhereIf(query.FromPeerId != 0,
                p => p.SenderUserId == query.FromPeerId || (p.SendAs != null && p.SendAs.PeerId == query.FromPeerId))
            .WhereIf(query.ReplyToMsgId > 0, p => p.ReplyToMsgId == query.ReplyToMsgId)
            // Messages of a thread (forum topic or comment section) reference the root by top_msg_id or reply_to_msg_id
            .WhereIf(query.BroadcastsOnly, p => p.ToPeerType == PeerType.Channel && p.Post)
            .WhereIf(query.GroupsOnly, p => p.ToPeerType == PeerType.Channel && !p.Post)
            .WhereIf(query.UsersOnly, p => p.ToPeerType == PeerType.User)
            .WhereIf(!query.HasFolderFilter && query.ExcludedFolderUserPeerIds?.Count > 0,
                p => p.ToPeerType == PeerType.Channel || !query.ExcludedFolderUserPeerIds!.Contains(p.ToPeerId))
            // Non-admins of a monoforum only see their own topic and messages without a topic
            ;

        return predicate;
    }

    internal static Expression<Func<MessageTokenReadModel, bool>> BuildTokenPredicate(GetMessagesQuery query)
    {
        Expression<Func<MessageTokenReadModel, bool>> predicate = BuildTokenScopePredicate(query);

        if (query.Tokens?.Count > 0)
        {
            foreach (var token in query.Tokens)
            {
                var currentToken = token;
                predicate = predicate.And(p => p.Tokens.Contains(currentToken));
            }
        }

        predicate = ApplyTokenFilterPredicate(predicate, query);

        predicate = predicate
            .WhereIf(query.MessageIdList?.Count > 0, p => query.MessageIdList!.Contains(p.MessageId))
            .WhereIf(query.ChannelHistoryMinId > 0, p => p.MessageId > query.ChannelHistoryMinId)
            .WhereIf(query.Peer != null && query.Peer.PeerType != PeerType.Empty,
                p => p.ToPeerType == query.Peer!.PeerType && p.ToPeerId == query.Peer.PeerId)
            .WhereIf(query.FromPeerId != 0, p => p.SenderUserId == query.FromPeerId)
            .WhereIf(query.ReplyToMsgId > 0, p => p.ReplyToMsgId == query.ReplyToMsgId)
            // Messages of a thread (forum topic or comment section) reference the root by top_msg_id or reply_to_msg_id
            .WhereIf(query.BroadcastsOnly, p => p.ToPeerType == PeerType.Channel && p.Post)
            .WhereIf(query.GroupsOnly, p => p.ToPeerType == PeerType.Channel && !p.Post)
            .WhereIf(query.UsersOnly, p => p.ToPeerType == PeerType.User)
            .WhereIf(!query.HasFolderFilter && query.ExcludedFolderUserPeerIds?.Count > 0,
                p => p.ToPeerType == PeerType.Channel || !query.ExcludedFolderUserPeerIds!.Contains(p.ToPeerId))
            // Non-admins of a monoforum only see their own topic and messages without a topic
            ;

        return predicate;
    }

    private static Expression<Func<MessageReadModel, bool>> BuildScopePredicate(GetMessagesQuery query)
    {
        if (!query.IsSearchGlobal)
        {
            return x => x.OwnerPeerId == query.OwnerPeerId;
        }

        if (query.HasFolderFilter)
        {
            if (query.FolderUserPeerIds?.Count > 0)
            {
                Expression<Func<MessageReadModel, bool>> folderPredicate =
                    x => x.OwnerPeerId == query.OwnerPeerId && query.FolderUserPeerIds.Contains(x.ToPeerId);
                if (query.JoinedChannelIdList?.Count > 0)
                {
                    folderPredicate = folderPredicate.Or(p => query.JoinedChannelIdList.Contains(p.OwnerPeerId));
                }
                return folderPredicate;
            }

            if (query.JoinedChannelIdList?.Count > 0)
            {
                return p => query.JoinedChannelIdList.Contains(p.OwnerPeerId);
            }

            return _ => false;
        }

        Expression<Func<MessageReadModel, bool>> predicate = x => x.OwnerPeerId == query.OwnerPeerId;
        if (query.JoinedChannelIdList?.Count > 0)
        {
            predicate = predicate.Or(p => query.JoinedChannelIdList.Contains(p.OwnerPeerId));
        }

        return predicate;
    }

    private static Expression<Func<MessageTokenReadModel, bool>> BuildTokenScopePredicate(GetMessagesQuery query)
    {
        if (!query.IsSearchGlobal)
        {
            return x => x.OwnerPeerId == query.OwnerPeerId;
        }

        if (query.HasFolderFilter)
        {
            if (query.FolderUserPeerIds?.Count > 0)
            {
                Expression<Func<MessageTokenReadModel, bool>> folderPredicate =
                    x => x.OwnerPeerId == query.OwnerPeerId && query.FolderUserPeerIds.Contains(x.ToPeerId);
                if (query.JoinedChannelIdList?.Count > 0)
                {
                    folderPredicate = folderPredicate.Or(p => query.JoinedChannelIdList.Contains(p.OwnerPeerId));
                }
                return folderPredicate;
            }

            if (query.JoinedChannelIdList?.Count > 0)
            {
                return p => query.JoinedChannelIdList.Contains(p.OwnerPeerId);
            }

            return _ => false;
        }

        Expression<Func<MessageTokenReadModel, bool>> predicate = x => x.OwnerPeerId == query.OwnerPeerId;
        if (query.JoinedChannelIdList?.Count > 0)
        {
            predicate = predicate.Or(p => query.JoinedChannelIdList.Contains(p.OwnerPeerId));
        }

        return predicate;
    }

    private static MessageSearchFilterType GetEffectiveFilter(GetMessagesQuery query)
    {
        if (query.SearchFilter != MessageSearchFilterType.None)
        {
            return query.SearchFilter;
        }

        return query.MessageType switch
        {
            MessageType.Photo => MessageSearchFilterType.Photos,
            MessageType.Video => MessageSearchFilterType.Video,
            MessageType.Document => MessageSearchFilterType.Document,
            MessageType.Url => MessageSearchFilterType.Url,
            MessageType.Gif => MessageSearchFilterType.Gif,
            MessageType.Voice => MessageSearchFilterType.Voice,
            MessageType.Music => MessageSearchFilterType.Music,
            MessageType.MyMentions => MessageSearchFilterType.MyMentions,
            MessageType.Pinned => MessageSearchFilterType.Pinned,
            MessageType.Poll => MessageSearchFilterType.Poll,
            MessageType.Contacts => MessageSearchFilterType.Contacts,
            _ => MessageSearchFilterType.None
        };
    }

    private static Expression<Func<MessageReadModel, bool>> ApplyFilterPredicate(
        Expression<Func<MessageReadModel, bool>> predicate,
        GetMessagesQuery query)
    {
        return GetEffectiveFilter(query) switch
        {
            MessageSearchFilterType.Photos => predicate.And(p => p.MessageType == MessageType.Photo),
            MessageSearchFilterType.Video => predicate.And(p => p.MessageType == MessageType.Video),
            MessageSearchFilterType.PhotoVideo => predicate.And(p => p.MessageType == MessageType.Photo || p.MessageType == MessageType.Video),
            MessageSearchFilterType.Document => predicate.And(p => p.MessageType == MessageType.Document),
            MessageSearchFilterType.Gif => predicate.And(p => p.MessageType == MessageType.Gif),
            MessageSearchFilterType.Voice => predicate.And(p => p.MessageType == MessageType.Voice),
            MessageSearchFilterType.Music => predicate.And(p => p.MessageType == MessageType.Music),
            MessageSearchFilterType.ChatPhotos => predicate.And(p => p.MessageActionType == MessageActionType.ChatEditPhoto),
            MessageSearchFilterType.MyMentions => predicate.And(p => p.MentionedUserIds != null && p.MentionedUserIds.Contains(query.SelfUserId)),
            MessageSearchFilterType.Pinned => predicate.And(p => p.Pinned),
            MessageSearchFilterType.Poll => predicate.And(p => p.MessageType == MessageType.Poll),
            MessageSearchFilterType.Contacts => predicate.And(p => p.MessageType == MessageType.Contacts),
            _ => query.MediaOnly
                ? predicate.And(p => p.MessageType != MessageType.Text &&
                                     p.MessageType != MessageType.Unknown)
                : predicate
        };
    }

    private static Expression<Func<MessageTokenReadModel, bool>> ApplyTokenFilterPredicate(
        Expression<Func<MessageTokenReadModel, bool>> predicate,
        GetMessagesQuery query)
    {
        return GetEffectiveFilter(query) switch
        {
            MessageSearchFilterType.Photos => predicate.And(p => p.MessageType == MessageType.Photo),
            MessageSearchFilterType.Video => predicate.And(p => p.MessageType == MessageType.Video),
            MessageSearchFilterType.PhotoVideo => predicate.And(p => p.MessageType == MessageType.Photo || p.MessageType == MessageType.Video),
            MessageSearchFilterType.Document => predicate.And(p => p.MessageType == MessageType.Document),
            MessageSearchFilterType.Gif => predicate.And(p => p.MessageType == MessageType.Gif),
            MessageSearchFilterType.Voice => predicate.And(p => p.MessageType == MessageType.Voice),
            MessageSearchFilterType.Music => predicate.And(p => p.MessageType == MessageType.Music),
            MessageSearchFilterType.Pinned => predicate.And(p => p.Pinned),
            MessageSearchFilterType.Poll => predicate.And(p => p.MessageType == MessageType.Poll),
            MessageSearchFilterType.Contacts => predicate.And(p => p.MessageType == MessageType.Contacts),
            _ => query.MediaOnly
                ? predicate.And(p => p.MessageType != MessageType.Text &&
                                     p.MessageType != MessageType.Unknown)
                : predicate
        };
    }

    private async Task<IReadOnlyCollection<IMessageReadModel>> SearchByKeywordAsync(GetMessagesQuery query, CancellationToken cancellationToken)
    {
        var predicate = BuildTokenPredicate(query);
        List<TempMessageToken> tokens;

        if (query.Offset != null && !query.IsSearchGlobal)
        {
            tokens = await OffsetPagination.FindAsync<MessageTokenReadModel, TempMessageToken>(query.Offset,
                predicate,
                p => p.MessageId,
                p => p.Date,
                (filter, skip, limit, ascending) => messageTokenStore.FindAsync(filter,
                    p => new TempMessageToken(p.OwnerPeerId, p.MessageId),
                    skip,
                    limit,
                    sort: new SortOptions<MessageTokenReadModel>(p => p.MessageId, ascending ? SortType.Ascending : SortType.Descending),
                    cancellationToken: cancellationToken));
        }
        else
        {
            if (query.IsSearchGlobal)
            {
                predicate = ApplySearchGlobalTokenCursor(predicate, query);
            }

            if (query.Offset != null)
            {
                predicate = OffsetPagination.ApplyFilters(predicate, query.Offset, p => p.MessageId, p => p.Date);
            }

            var sortOptions = query.IsSearchGlobal
                ? new SortOptions<MessageTokenReadModel>(p => p.Date, SortType.Descending)
                    .ThenBy(p => p.ToPeerId, SortType.Descending)
                    .ThenBy(p => p.MessageId, SortType.Descending)
                : new SortOptions<MessageTokenReadModel>(p => p.MessageId, SortType.Descending);
            var result = await messageTokenStore.FindAsync(predicate,
                p => new TempMessageToken(p.OwnerPeerId, p.MessageId),
                0,
                query.Offset?.Limit ?? query.Limit,
                sort: sortOptions,
                cancellationToken: cancellationToken);
            tokens = result.ToList();
        }

        if (tokens.Count == 0)
        {
            return [];
        }

        var messageIds = tokens.Select(p => MessageId.Create(p.OwnerPeerId, p.MessageId).Value).ToList();
        var messages = await store.FindAsync(p => messageIds.Contains(p.Id), cancellationToken: cancellationToken);

        return query.IsSearchGlobal
            ? messages.OrderByDescending(p => p.Date).ThenByDescending(p => p.ToPeerId).ThenByDescending(p => p.MessageId).ToList()
            : messages.OrderByDescending(p => p.MessageId).ToList();
    }
}

public record TempMessageToken(long OwnerPeerId, int MessageId);
