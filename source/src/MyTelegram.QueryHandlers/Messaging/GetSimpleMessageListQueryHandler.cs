namespace MyTelegram.QueryHandlers.Messaging;

public class
    GetSimpleMessageListQueryHandler(IQueryOnlyReadModelStore<MessageReadModel> store) : IQueryHandler<GetSimpleMessageListQuery, IReadOnlyCollection<SimpleMessageItem>>
{
    public async Task<IReadOnlyCollection<SimpleMessageItem>> ExecuteQueryAsync(GetSimpleMessageListQuery query, CancellationToken cancellationToken)
    {
        if (query.ToPeer.PeerType == PeerType.Channel)
        {
            Expression<Func<MessageReadModel, bool>> getChannelMessagesPredicate = p => p.OwnerPeerId == query.ToPeer.PeerId;
            getChannelMessagesPredicate = getChannelMessagesPredicate.WhereIf(query.Pinned.HasValue, p => p.Pinned == query.Pinned!.Value)
                    .WhereIf(query.MessageIds?.Count > 0, p => query.MessageIds!.Contains(p.MessageId))
                    .WhereIf(query.TopMsgId > 0, p => p.TopMsgId == query.TopMsgId || p.ReplyToMsgId == query.TopMsgId || p.MessageId == query.TopMsgId)
                    .WhereIf(query.SavedPeerId > 0, p => p.SavedPeerId != null && p.SavedPeerId.PeerId == query.SavedPeerId)
                ;

            return await store.FindAsync(getChannelMessagesPredicate,
                p => new SimpleMessageItem(p.OwnerPeerId, p.MessageId, p.ToPeerType, p.ToPeerId), limit: query.Limit,
                cancellationToken: cancellationToken);
        }

        Expression<Func<MessageReadModel, bool>> predicate = p => p.OwnerPeerId == query.OwnerPeerId && p.ToPeerId == query.ToPeer.PeerId;
        predicate = predicate
                .WhereIf(query.Pinned.HasValue, p => p.Pinned == query.Pinned!.Value)
                .WhereIf(query.MessageIds?.Count > 0, p => query.MessageIds!.Contains(p.MessageId))
                .WhereIf(query.SavedPeerId > 0, p => p.SavedPeerId != null && p.SavedPeerId.PeerId == query.SavedPeerId)
            ;

        if (!query.IncludeOtherParticipantMessages)
        {
            return await store.FindAsync(predicate,
                p => new SimpleMessageItem(p.OwnerPeerId, p.MessageId, p.ToPeerType, p.ToPeerId),
                limit: query.Limit, cancellationToken: cancellationToken
            );
        }

        var batchIds = await store.FindAsync(
            predicate,
            p => p.BatchId,
            limit: query.Limit, cancellationToken: cancellationToken);

        if (batchIds.Count == 0)
        {
            return [];
        }

        if (batchIds.Contains(Guid.Empty))
        {
            // Messages without a batch id can't be matched with the copies of other participants
            return await store.FindAsync(predicate,
                p => new SimpleMessageItem(p.OwnerPeerId, p.MessageId, p.ToPeerType, p.ToPeerId),
                limit: query.Limit, cancellationToken: cancellationToken);
        }

        Expression<Func<MessageReadModel, bool>> batchPredicate = p => batchIds.Contains(p.BatchId);
        // The copies of the owner already matched the first predicate, only the copies of other participants are filtered here
        batchPredicate = batchPredicate.WhereIf(query.OtherParticipantPinned.HasValue,
            p => p.OwnerPeerId == query.OwnerPeerId || p.Pinned == query.OtherParticipantPinned!.Value);

        return await store.FindAsync(batchPredicate,
            p => new SimpleMessageItem(p.OwnerPeerId, p.MessageId, p.ToPeerType, p.ToPeerId),
            cancellationToken: cancellationToken);
    }
}
