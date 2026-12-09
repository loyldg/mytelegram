namespace MyTelegram.Messenger;

public class UpdateLogOptions
{
    /// <summary>
    /// A hole older than this (measured from the entry after it) is voided when no slow path still writes it:
    /// the pts were allocated but the update was never written (crash, aborted operation, lost id segment).
    /// It must be longer than the normal delay between allocating a pts and writing its entry; a slower delivery
    /// through the update outbox is detected by <see cref="IUpdateLogPendingWriteChecker"/> and never voided.
    /// </summary>
    public TimeSpan HoleTimeout { get; set; } = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Entries read per round when the horizon is advanced.
    /// </summary>
    public int HorizonBatchSize { get; set; } = 200;

    /// <summary>
    /// The largest pts range of one entry. Larger void ranges are split, which bounds the overlap search.
    /// </summary>
    public int MaxEntryPtsCount { get; set; } = 1000;

    /// <summary>
    /// Entries per updates.getDifference page when the client does not pass pts_limit.
    /// </summary>
    public int DifferencePageSize { get; set; } = 100;

    public int MaxDifferencePageSize { get; set; } = 1000;

    /// <summary>
    /// The largest pts_total_limit accepted: a client further behind gets updates.differenceTooLong.
    /// </summary>
    public int MaxPtsTotalLimit { get; set; } = 100_000;

    /// <summary>
    /// A client further behind in a channel gets updates.channelDifferenceTooLong.
    /// </summary>
    public int ChannelDifferenceMaxPts { get; set; } = 10_000;

    /// <summary>
    /// Channels with an update committed after (client date - margin) get updateChannelTooLong in getDifference.
    /// Absorbs clock differences and pushes in flight.
    /// </summary>
    public TimeSpan ChannelTooLongDateMargin { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// getDifference returns the updates of the updates sequence (seq) written after (client date - margin).
    /// tdesktop moves its date with every push, so it can be later than an update it missed.
    /// </summary>
    public TimeSpan SeqDifferenceDateMargin { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// The most recent updates of the updates sequence returned by one getDifference.
    /// </summary>
    public int SeqDifferenceLimit { get; set; } = 1000;

    public TimeSpan UserBoxRetention { get; set; } = TimeSpan.FromDays(14);

    public TimeSpan ChannelBoxRetention { get; set; } = TimeSpan.FromDays(3);

    public TimeSpan QtsBoxRetention { get; set; } = TimeSpan.FromDays(7);

    public TimeSpan SeqBoxRetention { get; set; } = TimeSpan.FromDays(14);

    /// <summary>
    /// The most pts a box keeps (on top of the time based retention), the oldest entries are deleted beyond it.
    /// </summary>
    public int MaxUserBoxPts { get; set; } = 50_000;

    public int MaxChannelBoxPts { get; set; } = 10_000;

    public int MaxQtsBoxPts { get; set; } = 50_000;

    public int MaxSeqBoxPts { get; set; } = 10_000;

    /// <summary>
    /// A box is trimmed once it exceeds its limit by this many pts, so the deletes are done in batches.
    /// </summary>
    public int TrimBatchSize { get; set; } = 1000;

    public int GetMaxPts(UpdateBoxType boxType) => boxType switch
    {
        UpdateBoxType.Channel => MaxChannelBoxPts,
        UpdateBoxType.Qts => MaxQtsBoxPts,
        UpdateBoxType.Seq => MaxSeqBoxPts,
        _ => MaxUserBoxPts
    };

    public TimeSpan GetRetention(UpdateBoxType boxType) => boxType switch
    {
        UpdateBoxType.Channel => ChannelBoxRetention,
        UpdateBoxType.Qts => QtsBoxRetention,
        UpdateBoxType.Seq => SeqBoxRetention,
        _ => UserBoxRetention
    };
}
