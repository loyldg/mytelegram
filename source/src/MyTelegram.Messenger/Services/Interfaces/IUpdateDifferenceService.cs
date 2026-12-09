namespace MyTelegram.Messenger.Services.Interfaces;

public enum UpdateDifferenceKind
{
    /// <summary>
    /// Nothing new, the client keeps its state.
    /// </summary>
    Empty,

    Difference,

    /// <summary>
    /// More updates follow the state (updates.differenceSlice, or a non-final channel difference).
    /// </summary>
    Slice,

    /// <summary>
    /// The updates after the client pts are not available, the client must reset its state to <see cref="UpdateDifference.StatePts"/>.
    /// </summary>
    TooLong
}

/// <param name="Users">Ids of the users the updates refer to.</param>
/// <param name="Chats">Ids of the channels the updates refer to.</param>
public sealed record UpdateDifference(
    UpdateDifferenceKind Kind,
    int StatePts,
    IReadOnlyList<IMessage> NewMessages,
    IReadOnlyList<IUpdate> OtherUpdates,
    IReadOnlyList<long> Users,
    IReadOnlyList<long> Chats,
    int StateSeq = 0,
    int StateQts = 0,
    IReadOnlyList<IEncryptedMessage>? NewEncryptedMessages = null);

/// <param name="Date">The date of the client state, int.MaxValue when the client only fills a gap of its pts.</param>
/// <param name="SupportsTooLong">False for clients that can not handle updates.differenceTooLong (tdesktop).</param>
public sealed record UserDifferenceRequest(
    long UserId,
    int Pts,
    int Date,
    int? PtsLimit,
    int? PtsTotalLimit,
    bool SupportsTooLong,
    IReadOnlyCollection<long> JoinedChannelIds,
    int Qts = -1,
    int? QtsLimit = null,
    long PermAuthKeyId = 0);

public sealed record ChannelDifferenceRequest(
    long UserId,
    long ChannelId,
    int Pts,
    int Limit,
    IChannelMessagesFilter? Filter = null);

/// <summary>
/// Builds updates.getDifference / updates.getChannelDifference results from the update log.
/// </summary>
public interface IUpdateDifferenceService
{
    /// <summary>
    /// The committed pts of the common box of the user.
    /// </summary>
    Task<int> GetUserPtsAsync(long userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The committed seq of the updates sequence of the user, <see cref="MyTelegramConsts.InitialSeq"/> before its first update.
    /// </summary>
    Task<int> GetUserSeqAsync(long userId, CancellationToken cancellationToken = default);

    Task<UpdateDifference> GetUserDifferenceAsync(UserDifferenceRequest request, CancellationToken cancellationToken = default);

    Task<UpdateDifference> GetChannelDifferenceAsync(ChannelDifferenceRequest request,
        CancellationToken cancellationToken = default);
}
