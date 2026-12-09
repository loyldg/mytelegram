// ReSharper disable once CheckNamespace

using MyTelegram.Abstractions;

namespace MyTelegram;

/// <summary>
///     The request information
/// </summary>
public interface IRequestInput : IRequestWithAccessHashKeyId
{
    string ConnectionId { get; }
    ConnectionType ConnectionType { get; }

    //int DcId { get; }
    /// <summary>
    ///     Temp auth key id
    /// </summary>
    long AuthKeyId { get; }

    /// <summary>
    ///     Request object id
    /// </summary>
    uint ObjectId { get; set; }

    /// <summary>
    ///     Request permanent auth key id
    /// </summary>
    long PermAuthKeyId { get; }

    /// <summary>
    ///     Request message id
    /// </summary>
    long ReqMsgId { get; }
    int SeqNumber { get; }

    ///// <summary>
    /////     Request user id
    ///// </summary>
    //long UserId { get; }

    //int Layer { get; set; }
    Guid RequestId { get; }
    long Date { get; }
    DeviceType DeviceType { get; set; }
    string ClientIp { get; }
    long SessionId { get; }
    ConnectedBotData? ConnectedBotData { get; set; }
    //long AccessHashKeyId { get; }
    long InvokeAfterMsgId { get; set; }
    int DcId { get; }

    /// <summary>
    ///     Takeout session id when the request was wrapped in invokeWithTakeout, 0 otherwise
    /// </summary>
    long TakeoutId { get; set; }
}

public record ConnectedBotData(
    long UserId,
    long BotUserId,
    string ConnectionId,
    IBusinessBotRights Rights,
    IBusinessBotRecipients Recipients,
    IReadOnlyCollection<long>? PausedUserIds = null);

public interface IRequestWithAccessHashKeyId
{
    /// <summary>
    /// Request user id
    /// </summary>
    long UserId { get; }

    long AccessHashKeyId { get; }

    /// <summary>
    /// Client layer version, used to determine which API layer are supported by the client
    /// </summary>
    int Layer { get; set; }
}