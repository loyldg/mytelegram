namespace MyTelegram.Domain.Sagas.States;

public class ForwardMessageState : AggregateState<ForwardMessageSaga, ForwardMessageSagaId, ForwardMessageState>,
    IApply<ForwardMessageSagaStartedSagaEvent>,
    IApply<ForwardSingleMessageSuccessSagaEvent>,
    IApply<MessageReplyCreatedSagaEvent>
{
    public int ForwardCount { get; private set; }
    public Peer FromPeer { get; private set; } = null!;
    public IReadOnlyList<int> IdList { get; private set; } = null!;

    public bool IsCompleted => ForwardCount == IdList.Count;
    public IReadOnlyList<long> RandomIdList { get; private set; } = null!;
    public RequestInfo RequestInfo { get; private set; } = default!;
    public Peer ToPeer { get; private set; } = null!;
    public bool ForwardFromLinkedChannel { get; private set; }
    public bool Post { get; private set; }
    public Dictionary<long, string>? FromNames { get; private set; }
    public Peer? SendAs { get; private set; }
    public IInputReplyTo? ReplyTo { get; private set; }
    public bool DropAuthor { get; private set; }
    public bool DropMediaCaptions { get; private set; }
    public ForwardTarget? ForwardTarget { get; private set; }
    public bool Silent { get; private set; }
    public bool NoForwards { get; private set; }
    public int? VideoTimestamp { get; private set; }
    public string? PostAuthor { get; private set; }
    /// <summary>
    /// The messages sent to the target peer, keyed by the index of the source message in the request.
    /// </summary>
    public SortedDictionary<int, SendMessageItem> ForwardedItems { get; } = new();
    public void Apply(ForwardMessageSagaStartedSagaEvent aggregateEvent)
    {
        RequestInfo = aggregateEvent.RequestInfo;
        FromPeer = aggregateEvent.FromPeer;
        ToPeer = aggregateEvent.ToPeer;
        IdList = aggregateEvent.IdList;
        RandomIdList = aggregateEvent.RandomIdList;
        ForwardFromLinkedChannel = aggregateEvent.ForwardFromLinkedChannel;
        Post = aggregateEvent.Post;
        FromNames = aggregateEvent.FromNames;
        SendAs = aggregateEvent.SendAs;
        ReplyTo = aggregateEvent.ReplyTo;
        DropAuthor = aggregateEvent.DropAuthor;
        DropMediaCaptions = aggregateEvent.DropMediaCaptions;
        ForwardTarget = aggregateEvent.ForwardTarget;
        Silent = aggregateEvent.Silent;
        NoForwards = aggregateEvent.NoForwards;
        VideoTimestamp = aggregateEvent.VideoTimestamp;
        PostAuthor = aggregateEvent.PostAuthor;
    }

    public void Apply(ForwardSingleMessageSuccessSagaEvent aggregateEvent)
    {
        // A repeated MessageForwardedEvent of the same source message replaces the item
        ForwardedItems[aggregateEvent.Index] = aggregateEvent.Item;
    }

    public void Apply(MessageReplyCreatedSagaEvent aggregateEvent)
    {
    }
}
