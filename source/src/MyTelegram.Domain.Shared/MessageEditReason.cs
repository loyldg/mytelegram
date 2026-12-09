namespace MyTelegram;

/// <summary>
/// Why a message was edited. Only content edits are made by users with messages.editMessage,
/// the other edits are made by the server and are not logged or synced as user edits.
/// </summary>
public enum MessageEditReason
{
    Content,
    Rank,
    LinkedChannelPostSync,
    Todo,
    SuggestedPost,
    MessageAction,
    System
}
