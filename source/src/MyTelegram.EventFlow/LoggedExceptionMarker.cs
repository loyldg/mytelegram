namespace MyTelegram.EventFlow;

/// <summary>
/// MyTelegram.EventFlow does not reference MyTelegram.Domain.Shared, so the marker used by
/// MyTelegram.LoggedExceptionExtensions is set here with the same key.
/// </summary>
internal static class LoggedExceptionMarker
{
    public const string Key = "MyTelegram.Logged";

    public static void MarkAsLogged(Exception exception)
    {
        exception.Data[Key] = true;
    }
}
