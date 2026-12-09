namespace MyTelegram.Messenger.Services.Interfaces;

public enum UpdateBoxType
{
    /// <summary>
    /// The common pts box of a user (private chats).
    /// </summary>
    UserCommon = 0,

    Channel = 1,

    Qts = 2,

    Seq = 3
}

/// <summary>
/// Identifies an update box: one pts sequence with its own log.
/// </summary>
public readonly record struct UpdateBoxKey(UpdateBoxType Type, long OwnerId)
{
    /// <summary>
    /// The box of the pts allocated with <see cref="IdType.Pts"/> for the peer: the channel box or the user common box.
    /// </summary>
    public static UpdateBoxKey ForPts(long ownerPeerId) => ownerPeerId > MyTelegramConsts.ChannelIdBase
        ? new UpdateBoxKey(UpdateBoxType.Channel, ownerPeerId)
        : new UpdateBoxKey(UpdateBoxType.UserCommon, ownerPeerId);

    public static UpdateBoxKey ForQts(long userId) => new(UpdateBoxType.Qts, userId);

    public static UpdateBoxKey ForSeq(long userId) => new(UpdateBoxType.Seq, userId);

    /// <summary>
    /// The id type used to allocate the pts (or seq) of the box, null when the box has no id counter.
    /// </summary>
    public IdType? CounterIdType => Type switch
    {
        UpdateBoxType.UserCommon or UpdateBoxType.Channel => IdType.Pts,
        UpdateBoxType.Qts => IdType.Qts,
        UpdateBoxType.Seq => IdType.Seq,
        _ => null
    };

    public override string ToString() => $"{Type}:{OwnerId}";
}

public enum UpdateLogEntryType
{
    Updates = 0,

    /// <summary>
    /// Pts values that were allocated but never used (aborted operation, crash, lost id segment).
    /// </summary>
    Void = 1
}

/// <summary>
/// One pts-consuming change of a box, as the box owner sees it. The entry covers the pts range [PtsStart, Pts].
/// </summary>
public sealed record UpdateLogEntry
{
    public UpdateBoxKey Box { get; init; }

    /// <summary>
    /// The pts after the change.
    /// </summary>
    public int Pts { get; init; }

    public int PtsCount { get; init; } = 1;

    public int Date { get; init; }

    public UpdateLogEntryType Type { get; init; }

    /// <summary>
    /// The business operation that produced the entry, the same for every delivery of it.
    /// Tells a repeated delivery apart from a different entry that got the same pts.
    /// </summary>
    public string? SourceId { get; init; }

    /// <summary>
    /// The layer of the schema the snapshots were created with.
    /// </summary>
    public int Layer { get; init; }

    /// <summary>
    /// Updates with their snapshots, e.g. updateNewMessage carries the message. Null when the snapshots were redacted.
    /// </summary>
    public IList<IUpdate>? Updates { get; init; }

    public List<long>? Users { get; init; }

    public List<long>? Chats { get; init; }

    /// <summary>
    /// Ids of the messages (in the box) whose snapshots the entry carries, used to redact them when the messages are deleted.
    /// </summary>
    public List<int>? SnapshotMessageIds { get; init; }

    /// <summary>
    /// Only this user can see the entry (channel boxes), null when every member can see it.
    /// </summary>
    public long? OnlyVisibleToUserId { get; init; }

    /// <summary>
    /// Only this permanent auth key can see the entry (e.g. secret chat qts/seq entries), null when every device of the user can see it.
    /// </summary>
    public long? OnlyVisibleToAuthKeyId { get; init; }

    /// <summary>
    /// Excludes this permanent auth key from seeing the entry (e.g. encryptedChatDiscarded pushed to other devices of the accepting user).
    /// </summary>
    public long? ExcludeAuthKeyId { get; init; }

    /// <summary>
    /// Unix time in milliseconds when the entry was appended.
    /// </summary>
    public long CreatedAt { get; init; }

    /// <summary>
    /// The entry is removed by the retention after this time (UTC).
    /// </summary>
    public DateTime ExpireAt { get; init; }

    public int PtsStart => Pts - PtsCount + 1;
}

/// <param name="FloorPts">The log has no entries at or below this pts (pts handed out before the log existed).</param>
/// <param name="CommittedPts">Every pts in (FloorPts, CommittedPts] has an entry or a void entry.</param>
/// <param name="LastCommitDate">Unix time in seconds of the last committed entry.</param>
/// <param name="CreatedAt">Unix time in milliseconds when the box was created.</param>
public sealed record UpdateBoxState(UpdateBoxKey Box, int FloorPts, int CommittedPts, int LastCommitDate, long CreatedAt);

/// <param name="Existing">The entry that already has the pts, null when the entry was inserted.</param>
public readonly record struct UpdateLogInsertResult(UpdateLogEntry? Existing)
{
    public bool IsInserted => Existing == null;

    public static UpdateLogInsertResult Inserted => new(null);
}

/// <summary>
/// Storage of the per-box update log. The pts of an entry is unique within its box.
/// </summary>
public interface IUpdateLogStore
{
    /// <summary>
    /// Inserts the entry, returns the stored entry when its pts is already taken.
    /// </summary>
    Task<UpdateLogInsertResult> TryInsertAsync(UpdateLogEntry entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Unexpired entries with Pts &gt; afterPts, sorted by pts.
    /// </summary>
    Task<IReadOnlyList<UpdateLogEntry>> GetEntriesAsync(UpdateBoxKey box, int afterPts, int limit,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Entries whose pts range intersects [ptsStart, pts]. Entries cover at most
    /// <paramref name="maxPtsCount"/> pts, which bounds the search.
    /// </summary>
    Task<IReadOnlyList<UpdateLogEntry>> GetOverlappingEntriesAsync(UpdateBoxKey box, int ptsStart, int pts, int maxPtsCount,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the entry with the pts only when it still has the given type and source.
    /// </summary>
    Task DeleteEntryAsync(UpdateBoxKey box, int pts, UpdateLogEntryType type, string? sourceId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The update entry of the box with the source id, null when there is none.
    /// </summary>
    Task<UpdateLogEntry?> FindBySourceIdAsync(UpdateBoxKey box, string sourceId, CancellationToken cancellationToken = default);

    Task<UpdateBoxState?> GetBoxAsync(UpdateBoxKey box, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UpdateBoxState>> GetBoxesAsync(IReadOnlyCollection<UpdateBoxKey> boxes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates the box with the given floor when it does not exist, returns the stored box.
    /// </summary>
    Task<UpdateBoxState> CreateBoxAsync(UpdateBoxKey box, int floorPts, long createdAt,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the committed pts forward, never backwards.
    /// </summary>
    Task AdvanceCommittedPtsAsync(UpdateBoxKey box, int committedPts, int lastCommitDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Moves the floor forward, never backwards. Called before the entries below it are deleted, so a reader never
    /// takes the missing entries for a complete range.
    /// </summary>
    Task RaiseFloorAsync(UpdateBoxKey box, int floorPts, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the entries with Pts &lt;= <paramref name="pts"/>, returns the number deleted.
    /// </summary>
    Task<long> DeleteEntriesUpToAsync(UpdateBoxKey box, int pts, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the snapshots of the entries whose snapshot messages are all in <paramref name="messageIds"/>,
    /// returns the number of entries changed. The entries stay, they still cover their pts.
    /// </summary>
    Task<long> RedactSnapshotsAsync(UpdateBoxKey box, IReadOnlyCollection<int> messageIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears the encrypted update payloads for a device up to <paramref name="maxQts"/> while keeping the entries
    /// so the qts sequence remains contiguous for other devices.
    /// </summary>
    Task<long> RedactQtsEntriesAsync(UpdateBoxKey box, long permAuthKeyId, int maxQts,
        CancellationToken cancellationToken = default);
}
