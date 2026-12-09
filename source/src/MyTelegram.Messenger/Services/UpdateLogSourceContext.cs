namespace MyTelegram.Messenger.Services;

/// <summary>
/// The domain event being dispatched in the current async flow: the source of the update log entries its subscribers
/// write. Subscriber exceptions can be swallowed by the dispatcher, so failed writes are recorded here as well.
/// </summary>
public static class UpdateLogSourceContext
{
    private static readonly AsyncLocal<Scope?> CurrentScope = new();

    public static string? EventId => CurrentScope.Value?.EventId;

    public static Scope Begin(string eventId)
    {
        var scope = new Scope(eventId, CurrentScope.Value);
        CurrentScope.Value = scope;

        return scope;
    }

    public static void ReportFailedWrite()
    {
        if (CurrentScope.Value is { } scope)
        {
            scope.HasFailedWrites = true;
        }
    }

    public sealed class Scope(string eventId, Scope? previous) : IDisposable
    {
        public string EventId { get; } = eventId;

        /// <summary>
        /// An update log entry of the event could not be written, the event must be delivered again.
        /// </summary>
        public bool HasFailedWrites { get; internal set; }

        public void Dispose() => CurrentScope.Value = previous;
    }
}
