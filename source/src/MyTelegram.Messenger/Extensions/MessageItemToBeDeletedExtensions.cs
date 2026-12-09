namespace MyTelegram.Messenger.Extensions;

public static class MessageItemToBeDeletedExtensions
{
    /// <summary>
    /// The top message of every private dialog the messages are deleted from, once they are deleted.
    /// The messages may belong to several dialogs and, when deleted for everyone, to several owners.
    /// </summary>
    /// <param name="shouldDeleteDialog">Whether a dialog without messages left is removed from the dialog list.</param>
    public static async Task<List<DialogTopMessageItem>> GetDialogTopMessageItemsAsync(
        this IReadOnlyCollection<MessageItemToBeDeleted> messageItems,
        IQueryProcessor queryProcessor,
        Func<long, bool>? shouldDeleteDialog = null)
    {
        var dialogTopMessageItems = new List<DialogTopMessageItem>();
        // The top message of group chats is not set here
        foreach (var group in messageItems.Where(p => p.ToPeerType is PeerType.User or PeerType.Self)
                     .GroupBy(p => (p.OwnerUserId, p.ToPeerType, p.ToPeerId)))
        {
            var (ownerUserId, toPeerType, toPeerId) = group.Key;
            var deletedMessageIds = group.Select(p => p.MessageId).ToList();
            var topMessageId = await queryProcessor.ProcessAsync(new GetTopMessageIdQuery(ownerUserId, toPeerId,
                deletedMessageIds));
            var deleteDialog = topMessageId == 0 && (shouldDeleteDialog?.Invoke(ownerUserId) ?? false);
            dialogTopMessageItems.Add(new DialogTopMessageItem(ownerUserId, new Peer(toPeerType, toPeerId), topMessageId,
                deleteDialog, deletedMessageIds, group.Where(p => !p.IsOut).Select(p => p.MessageId).ToList()));
        }

        return dialogTopMessageItems;
    }
}
