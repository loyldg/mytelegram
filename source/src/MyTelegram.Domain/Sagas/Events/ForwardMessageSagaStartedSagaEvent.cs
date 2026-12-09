namespace MyTelegram.Domain.Sagas.Events;

public class ForwardMessageSagaStartedSagaEvent(
    RequestInfo requestInfo,
    Peer fromPeer,
    Peer toPeer,
    IReadOnlyList<int> idList,
    IReadOnlyList<long> randomIdList,
    bool forwardFromLinkedChannel,
    bool post,
    Dictionary<long, string>? fromNames,
    Peer? sendAs,
    IInputReplyTo? replyTo,
    bool dropAuthor,
    bool dropMediaCaptions,
    ForwardTarget? forwardTarget = null,
    bool silent = false,
    bool noForwards = false,
    int? videoTimestamp = null,
    string? postAuthor = null
    )
    : RequestAggregateEvent2<ForwardMessageSaga, ForwardMessageSagaId>(requestInfo)
{
    //public RequestInfo RequestInfo { get; } = requestInfo;
    public Peer FromPeer { get; } = fromPeer;
    public IReadOnlyList<int> IdList { get; } = idList;
    public IReadOnlyList<long> RandomIdList { get; } = randomIdList;
    public bool ForwardFromLinkedChannel { get; } = forwardFromLinkedChannel;
    public bool Post { get; } = post;
    public Dictionary<long, string>? FromNames { get; } = fromNames;
    public Peer ToPeer { get; } = toPeer;
    public Peer? SendAs { get; } = sendAs;
    public IInputReplyTo? ReplyTo { get; } = replyTo;
    public bool DropAuthor { get; } = dropAuthor;
    public bool DropMediaCaptions { get; } = dropMediaCaptions;
    public ForwardTarget? ForwardTarget { get; } = forwardTarget;
    /// <summary>
    /// The silent flag of the request, not the flag of the source messages.
    /// </summary>
    public bool Silent { get; } = silent;

    /// <summary>
    /// The forwarded messages can not be forwarded or saved again (only set for bots).
    /// </summary>
    public bool NoForwards { get; } = noForwards;


    /// <summary>
    /// The start timestamp of the forwarded videos.
    /// </summary>
    public int? VideoTimestamp { get; } = videoTimestamp;


    /// <summary>
    /// The signature of the forwarded posts in the target broadcast channel, resolved by the request handler.
    /// </summary>
    public string? PostAuthor { get; } = postAuthor;
}
