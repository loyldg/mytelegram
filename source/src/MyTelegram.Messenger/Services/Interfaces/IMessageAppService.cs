namespace MyTelegram.Messenger.Services.Interfaces;

public interface IMessageAppService
{
    Task CheckSendAsAsync(long requestUserId, Peer toPeer, Peer? sendAs);

    /// <summary>
    /// Checks that the forwarded messages can be sent to the target peer, with the same rules as sending them directly.
    /// </summary>
    Task CheckForwardMessagesCanBeSentAsync(RequestInfo requestInfo, Peer toPeer,
        IReadOnlyCollection<ForwardedMessageContent> messages);

    Task<GetMessageOutput> GetChannelDifferenceAsync(GetDifferenceInput input);
    Task<GetMessageOutput> GetDifferenceAsync(GetDifferenceInput input);

    /// <summary>
    /// The users and chats (with their photos, contacts, privacy and memberships) as <paramref name="selfUserId"/>
    /// sees them, without messages.
    /// </summary>
    Task<GetMessageOutput> GetPeersAsync(long selfUserId, IReadOnlyCollection<long> users, IReadOnlyCollection<long> chats);
    Task<GetMessageOutput> GetHistoryAsync(GetHistoryInput input);
    Task<GetMessageOutput> GetMessagesAsync(GetMessagesInput input);
    Task<GetMessageOutput> GetRepliesAsync(GetRepliesInput input);

    Task<GetMessageOutput> SearchAsync(SearchInput input);
    Task<GetMessageOutput> SearchGlobalAsync(SearchGlobalInput input);
    Task SendMessageAsync(List<SendMessageInput> inputs);

    /// <summary>
    /// beforePublishAsync runs after all checks passed and before the messages are sent,
    /// it creates the data the messages depend on (e.g. polls), so nothing is created for rejected messages.
    /// </summary>
    Task SendMessageAsync(List<SendMessageInput> inputs, Func<Task>? beforePublishAsync);
    Task<SearchPostsResult> SearchPostsAsync(long selfUserId, SearchPostsQuery searchPostsQuery);
    (HashSet<long> userIds, HashSet<long> channelIds) GetExtraPeerIds(
        IReadOnlyCollection<IMessageReadModel> messageReadModels);

    Task<bool> CanSendAsPeerAsync(long channelId, long userId);

    /// <summary>
    /// Resolves the signature (post_author) and the sendAs of a post in a broadcast channel.
    /// Posting as the channel itself is a plain post, with "Show authors' profiles" the author becomes the sender.
    /// </summary>
    Task<(string? PostAuthor, Peer? SendAs)> GetChannelPostAuthorAsync(IChannelReadModel? channelReadModel,
        long userId, Peer? sendAs);

    /// <summary>
    /// Gets the peer the user acts as in a channel: the passed sendAs, the default sendAs, or the channel itself for anonymous admins
    /// </summary>
    Task<Peer?> GetDefaultSendAsAsync(long requestUserId, long senderUserId, Peer toPeer, Peer? sendAs);
    Task<List<long>> ProcessMessageEntitiesAsync(string? message, TVector<IMessageEntity>? entities, Peer toPeer);
    List<string> GetHashtags(string? message);
    Task<bool> IsValidSendAsPeerAsync(long requestUserId, Peer toPeer, Peer? sendAsPeer);
    Task<(List<long> mentionedUserIds, TVector<IMessageEntity>? entities)> ParseMessageEntitiesAsync(string? message,
        TVector<IMessageEntity>? existsEntities, Peer toPeer);
    /// <summary>
    /// Encrypts the text of a message for its owner with the current message key, null when encryption is disabled.
    /// </summary>
    byte[]? EncryptMessage(long ownerPeerId, string message);

    /// <summary>
    /// Checks that <paramref name="userId"/> can edit a message of a channel or supergroup.
    /// Broadcast channels: the author needs the post_messages or edit_messages right, other admins need edit_messages.
    /// Supergroups: only the author can edit its messages (admins can edit the messages sent as the group),
    /// with the same membership and banned rights as sending the new content.
    /// Returns whether the user can edit the message after the edit time limit: admins with the edit_messages right
    /// in broadcast channels, and admins with the pin_messages right in supergroups.
    /// </summary>
    Task<bool> CheckChannelMessageEditRightsAsync(long userId, IMessageReadModel messageReadModel, string? newMessage,
        IMessageMedia? newMedia);
}