namespace MyTelegram;

/// <summary>
/// The top message of a dialog after messages were deleted from it, 0 when no message is left.
/// </summary>
/// <param name="DeleteDialog">Removes the dialog from the dialog list (messages.deleteHistory without just_clear).</param>
/// <param name="DeletedMessageIds">The deleted messages of the owner, the top message only changes when it is one of them.</param>
/// <param name="DeletedIncomingMessageIds">The deleted messages the owner received, unread ones are no longer counted.</param>
public record DialogTopMessageItem(long OwnerUserId, Peer ToPeer, int TopMessageId, bool DeleteDialog = false,
    List<int>? DeletedMessageIds = null, List<int>? DeletedIncomingMessageIds = null);
