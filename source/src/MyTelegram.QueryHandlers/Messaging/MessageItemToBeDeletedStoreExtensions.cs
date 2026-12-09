namespace MyTelegram.QueryHandlers.Messaging;

internal static class MessageItemToBeDeletedStoreExtensions
{
    /// <summary>
    /// The messages of <paramref name="ownerPeerId"/> matching <paramref name="filter"/>, newest first, and with
    /// <paramref name="revoke"/> the copies of the other participants of the same private chats.
    /// The own messages are always returned first.
    /// </summary>
    public static async Task<IReadOnlyCollection<MessageItemToBeDeleted>> FindMessageItemsToBeDeletedAsync(
        this IQueryOnlyReadModelStore<MessageReadModel> store,
        long ownerPeerId,
        Expression<Func<MessageReadModel, bool>> filter,
        bool revoke,
        int limit,
        CancellationToken cancellationToken)
    {
        var sort = new SortOptions<MessageReadModel>(p => p.MessageId, SortType.Descending);
        var ownFilter = filter.WhereIf(true, p => p.OwnerPeerId == ownerPeerId);
        var ownMessages = await store.FindAsync(ownFilter,
            p => new { p.MessageId, p.ToPeerType, p.ToPeerId, p.BatchId, p.Out, p.SavedPeerId },
            limit: limit,
            sort: sort,
            cancellationToken: cancellationToken);
        var ownItems = ownMessages
            .Select(p => new MessageItemToBeDeleted(ownerPeerId, p.MessageId, p.ToPeerType, p.ToPeerId, p.Out, p.SavedPeerId))
            .ToList();
        if (!revoke || ownItems.Count == 0)
        {
            return ownItems;
        }

        // Messages without a batch id can't be matched with the copies of other participants,
        // Guid.Empty would match the messages of every user
        var batchIds = ownMessages.Select(p => p.BatchId).Where(p => p != Guid.Empty).Distinct().ToList();
        if (batchIds.Count == 0)
        {
            return ownItems;
        }

        var toPeerIds = ownMessages.Select(p => p.ToPeerId).Distinct().ToList();
        var otherParticipantItems = await store.FindAsync(
            p => batchIds.Contains(p.BatchId) &&
                 p.OwnerPeerId != ownerPeerId &&
                 (p.ToPeerId == ownerPeerId || toPeerIds.Contains(p.ToPeerId)),
            p => new MessageItemToBeDeleted(p.OwnerPeerId, p.MessageId, p.ToPeerType, p.ToPeerId, p.Out),
            cancellationToken: cancellationToken);

        return [.. ownItems, .. otherParticipantItems];
    }
}
