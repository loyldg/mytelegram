namespace MyTelegram.Messenger;

/// <summary>
/// Domain events of the update outbox that this query server received and did not finish handling yet (queued or
/// running). The redelivery skips them: a record older than the redelivery delay is not lost when it is only waiting
/// in a busy queue or handled by a slow subscriber, delivering it again would handle it twice.
/// </summary>
public static class UpdateOutboxInFlightTracker
{
    // An event dropped by a full queue never finishes: after this time it is delivered again by the outbox
    private static readonly long MaxInFlightMilliseconds = (long)TimeSpan.FromMinutes(10).TotalMilliseconds;

    private static readonly ConcurrentDictionary<string, long> InFlightEvents = new(StringComparer.Ordinal);

    public static void Begin(string eventId)
    {
        InFlightEvents[eventId] = Environment.TickCount64;
    }

    public static void End(string eventId)
    {
        InFlightEvents.TryRemove(eventId, out _);
    }

    public static bool IsInFlight(string eventId)
    {
        return InFlightEvents.TryGetValue(eventId, out var startedAt) &&
               Environment.TickCount64 - startedAt < MaxInFlightMilliseconds;
    }

    public static void RemoveExpired()
    {
        var now = Environment.TickCount64;
        foreach (var kv in InFlightEvents)
        {
            if (now - kv.Value >= MaxInFlightMilliseconds)
            {
                InFlightEvents.TryRemove(kv);
            }
        }
    }
}
