namespace MyTelegram.Domain.Aggregates.Messaging;

public class MessageTokenId(string value) : Identity<MessageTokenId>(value)
{
    public static MessageTokenId Create(long ownerPeerId, int messageId, bool quickReplyMessage = false)
    {
        var name = $"messagetoken_{ownerPeerId}_{messageId}";
        if (quickReplyMessage)
        {
            name = $"quick_reply_messagetoken_{ownerPeerId}_{messageId}";
        }

        return NewDeterministic(GuidFactories.Deterministic.Namespaces.Commands, name);
    }
}

public class MessageTokenState : AggregateState<MessageTokenAggregate, MessageTokenId, MessageTokenState>,
    IApply<MessageTokenCreatedEvent>,
    IApply<MessageTokenDeletedEvent>,
    IApply<MessageTokenPinnedUpdatedEvent>
{
    public bool IsCreated { get; private set; }

    public void Apply(MessageTokenCreatedEvent aggregateEvent)
    {
        IsCreated = true;
    }

    public void Apply(MessageTokenDeletedEvent aggregateEvent)
    {
        IsCreated = false;
    }

    public void Apply(MessageTokenPinnedUpdatedEvent aggregateEvent)
    {
    }

}

[EnableAutoGeneration]
public class MessageTokenAggregate : AggregateRoot<MessageTokenAggregate, MessageTokenId>
{
    private readonly MessageTokenState _state = new();
    public MessageTokenAggregate(MessageTokenId id) : base(id)
    {
        Register(_state);
    }

    public void CreateMessageToken(long ownerPeerId,
        int messageId,
        PeerType toPeerType,
        long toPeerId,
        long senderUserId,
        Peer? savedPeerId,
        int? topMsgId,
        int? replyToMsgId,
        MessageType messageType,
        bool pinned,
        bool post,
        int date,
        bool publicPosts,
        List<string>? hashtags,
        List<long> tokens,
        bool hasUrl = false,
        MessageActionType messageActionType = MessageActionType.None)
    {
        Emit(new MessageTokenCreatedEvent(ownerPeerId, messageId,
            toPeerType,
            toPeerId,
            senderUserId,
            savedPeerId,
            topMsgId,
            replyToMsgId,
            messageType,
            pinned,
            post,
            date,
            publicPosts,
            hashtags ?? [],
            tokens,
            hasUrl,
            messageActionType
            ));
    }

    public void UpdateMessageTokenPinned(bool pinned)
    {
        if (!_state.IsCreated)
        {
            return;
        }

        Emit(new MessageTokenPinnedUpdatedEvent(pinned));
    }
    public void DeleteMessageToken(/*long ownerPeerId, int messageId*/)
    {
        if (!_state.IsCreated)
        {
            return;
        }

        Emit(new MessageTokenDeletedEvent());
    }
}