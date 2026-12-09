namespace MyTelegram;

/// <param name="IsOut">The message was sent by the owner.</param>
/// <param name="SavedPeerId">The saved dialog peer when the message belongs to Saved Messages.</param>
public record MessageItemToBeDeleted(
    long OwnerUserId,
    int MessageId,
    PeerType ToPeerType,
    long ToPeerId,
    bool IsOut = false,
    Peer? SavedPeerId = null);
