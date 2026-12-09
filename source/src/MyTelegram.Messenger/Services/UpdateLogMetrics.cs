using System.Diagnostics.Metrics;

namespace MyTelegram.Messenger.Services;

/// <summary>
/// Metrics of the update log and the update outbox (meter <c>MyTelegram.UpdateLog</c>), readable with dotnet-counters
/// or an OpenTelemetry metrics exporter.
/// </summary>
public static class UpdateLogMetrics
{
    public const string MeterName = "MyTelegram.UpdateLog";

    private static readonly Meter Meter = new(MeterName);

    private static readonly Counter<long> EntriesAppended =
        Meter.CreateCounter<long>("mytelegram.update_log.entries_appended", description: "Update log entries appended");

    private static readonly Counter<long> HolePtsVoided =
        Meter.CreateCounter<long>("mytelegram.update_log.hole_pts_voided",
            description: "Pts that were allocated but never written, voided after the hole timeout");

    private static readonly Counter<long> EntriesReallocated =
        Meter.CreateCounter<long>("mytelegram.update_log.entries_reallocated",
            description: "Entries that arrived after their pts were voided and got new pts");

    private static readonly Counter<long> EntriesBelowFloor =
        Meter.CreateCounter<long>("mytelegram.update_log.entries_below_floor",
            description: "Entries dropped because their pts is below the floor of the box");

    private static readonly Counter<long> EntriesTrimmed =
        Meter.CreateCounter<long>("mytelegram.update_log.entries_trimmed",
            description: "Entries deleted because the box exceeded its pts limit");

    private static readonly Counter<long> DifferencesTooLong =
        Meter.CreateCounter<long>("mytelegram.update_log.differences_too_long",
            description: "Differences that could not be returned, the client had to reset its state");

    private static readonly Counter<long> OutboxRedeliveries =
        Meter.CreateCounter<long>("mytelegram.update_outbox.redeliveries", description: "Update outbox records delivered again");

    private static readonly Counter<long> OutboxDeadLetters =
        Meter.CreateCounter<long>("mytelegram.update_outbox.dead_letters",
            description: "Update outbox records given up after too many attempts");

    public static void Appended(UpdateBoxType boxType) => EntriesAppended.Add(1, BoxTypeTag(boxType));

    public static void HoleVoided(UpdateBoxType boxType, int ptsCount) => HolePtsVoided.Add(ptsCount, BoxTypeTag(boxType));

    public static void Reallocated(UpdateBoxType boxType) => EntriesReallocated.Add(1, BoxTypeTag(boxType));

    public static void BelowFloor(UpdateBoxType boxType) => EntriesBelowFloor.Add(1, BoxTypeTag(boxType));

    public static void Trimmed(UpdateBoxType boxType, long count) => EntriesTrimmed.Add(count, BoxTypeTag(boxType));

    /// <param name="reason">floor, total_limit or retention.</param>
    public static void TooLong(UpdateBoxType boxType, string reason) =>
        DifferencesTooLong.Add(1, BoxTypeTag(boxType), new KeyValuePair<string, object?>("reason", reason));

    public static void Redelivered() => OutboxRedeliveries.Add(1);

    public static void DeadLetter() => OutboxDeadLetters.Add(1);

    private static KeyValuePair<string, object?> BoxTypeTag(UpdateBoxType boxType) => new("box_type", boxType.ToString());
}
