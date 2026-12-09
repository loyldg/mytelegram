namespace MyTelegram.Services.Services;

public interface IRequestHelper
{
    /// <summary>
    ///     Check for duplicate requests within 60 seconds
    /// </summary>
    /// <param name="requestInfo"></param>
    /// <returns></returns>
    Task<bool> CheckRequestAsync(IRequestInput requestInfo);

    /// <summary>
    /// Removes a request entry when processing failed before committing persistent side effects,
    /// allowing legitimate client retries without waiting for the duplicate window to expire.
    /// </summary>
    void ReleaseRequest(IRequestInput requestInfo) { }
}