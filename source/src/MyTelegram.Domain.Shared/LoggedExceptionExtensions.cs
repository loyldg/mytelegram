namespace MyTelegram;

/// <summary>
/// Marks an exception as already logged with full context, so outer catch blocks that only rethrow or act as a
/// safety net can skip logging the same stack trace again.
/// </summary>
public static class LoggedExceptionExtensions
{
    // Keep in sync with MyTelegram.EventFlow.LoggedExceptionMarker.Key
    private const string LoggedKey = "MyTelegram.Logged";

    public static TException MarkAsLogged<TException>(this TException exception) where TException : Exception
    {
        exception.Data[LoggedKey] = true;
        return exception;
    }

    public static bool IsLogged(this Exception exception)
    {
        return exception.Data[LoggedKey] is true ||
               (exception.InnerException is { } inner && inner.IsLogged());
    }
}
