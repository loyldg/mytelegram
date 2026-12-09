namespace MyTelegram.Domain.Sagas;

public class
    ImportChatInviteSagaState : AggregateState<ImportChatInviteSaga, ImportChatInviteSagaId, ImportChatInviteSagaState>,
    IApply<ImportChatInviteStartedSagaEvent>,
    IApply<ImportChatInviteCompletedSagaEvent>
{
    public ChatInviteImportType ImportType { get; private set; }
    public int TopMessageId { get; private set; }
    public int ChannelHistoryMinId { get; private set; }

    public void Apply(ImportChatInviteStartedSagaEvent aggregateEvent)
    {
        ImportType = aggregateEvent.ImportType;
        TopMessageId = aggregateEvent.TopMessageId;
        ChannelHistoryMinId = aggregateEvent.ChannelHistoryMinId;
    }

    public void Apply(ImportChatInviteCompletedSagaEvent aggregateEvent)
    {

    }
}

public class ImportChatInviteStartedSagaEvent(
    ChatInviteImportType importType = ChatInviteImportType.Normal,
    int topMessageId = 0,
    int channelHistoryMinId = 0) : AggregateEvent<ImportChatInviteSaga, ImportChatInviteSagaId>
{
    public ChatInviteImportType ImportType { get; } = importType;
    public int TopMessageId { get; } = topMessageId;
    public int ChannelHistoryMinId { get; } = channelHistoryMinId;
}

public class ImportChatInviteCompletedSagaEvent(RequestInfo requestInfo, long channelId, bool broadcast,
    ChatInviteImportType importType = ChatInviteImportType.Normal) : AggregateEvent<ImportChatInviteSaga, ImportChatInviteSagaId>
{
    public RequestInfo RequestInfo { get; } = requestInfo;
    public long ChannelId { get; } = channelId;
    public bool Broadcast { get; } = broadcast;
    public ChatInviteImportType ImportType { get; } = importType;
}

public class ImportChatInviteSaga :
    MyInMemoryAggregateSaga<ImportChatInviteSaga, ImportChatInviteSagaId, ImportChatInviteSagaLocator>,
    ISagaIsStartedBy<ChatInviteAggregate, ChatInviteId, ChatInviteImportedEvent>,
    ISagaHandles<ChannelMemberAggregate, ChannelMemberId, ChannelMemberCreatedEvent>
{
    private readonly ImportChatInviteSagaState _state = new();
    private readonly IIdGenerator _idGenerator;

    public ImportChatInviteSaga(ImportChatInviteSagaId id, IEventStore eventStore, IIdGenerator idGenerator) : base(id, eventStore)
    {
        _idGenerator = idGenerator;
        Register(_state);
    }

    public async Task HandleAsync(IDomainEvent<ChatInviteAggregate, ChatInviteId, ChatInviteImportedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        Emit(new ImportChatInviteStartedSagaEvent(
            domainEvent.AggregateEvent.ImportType,
            domainEvent.AggregateEvent.TopMessageId,
            domainEvent.AggregateEvent.ChannelHistoryMinId));
        if (domainEvent.AggregateEvent.ChatInviteRequestState == ChatInviteRequestState.NoApprovalRequired)
        {
            var inviterId = domainEvent.AggregateEvent.AdminId;
            if (domainEvent.AggregateEvent.IsBroadcast)
            {
                inviterId = domainEvent.AggregateEvent.RequestInfo.UserId;
            }

            var command = new CreateChannelMemberCommand(
                ChannelMemberId.Create(domainEvent.AggregateEvent.ChannelId,
                    domainEvent.AggregateEvent.RequestInfo.UserId),
                domainEvent.AggregateEvent.RequestInfo,
                domainEvent.AggregateEvent.ChannelId,
                domainEvent.AggregateEvent.RequestInfo.UserId,
                inviterId,
                DateTime.UtcNow.ToTimestamp(),
                domainEvent.AggregateEvent.InviteId,
                domainEvent.AggregateEvent.IsBroadcast,
                ChatJoinType.ByChatInvite
            );
            Publish(command);

        }
        else
        {
            var command = new CreateJoinChannelRequestCommand(
                JoinChannelId.Create(domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.RequestInfo.UserId),
                domainEvent.AggregateEvent.RequestInfo,
                domainEvent.AggregateEvent.ChannelId,
                domainEvent.AggregateEvent.InviteId
                );
            Publish(command);

            await CompleteAsync(cancellationToken);
        }
    }

    public async Task HandleAsync(IDomainEvent<ChannelMemberAggregate, ChannelMemberId, ChannelMemberCreatedEvent> domainEvent, ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        var incrementParticipantCountCommand = new IncrementParticipantCountCommand(ChannelId.Create(domainEvent.AggregateEvent.ChannelId));
        Publish(incrementParticipantCountCommand);

        var toPeer = new Peer(PeerType.Channel, domainEvent.AggregateEvent.ChannelId);
        var createDialogCommand = new CreateDialogCommand(
            DialogId.Create(domainEvent.AggregateEvent.UserId, toPeer),
            domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.UserId,
            toPeer,
            _state.ChannelHistoryMinId,
            _state.TopMessageId
        );
        Publish(createDialogCommand);

        if (!domainEvent.AggregateEvent.IsBroadcast)
        {
            var ownerPeerId = domainEvent.AggregateEvent.ChannelId;
            var outMessageId = await _idGenerator.NextIdAsync(IdType.MessageId, ownerPeerId, cancellationToken: cancellationToken);
            var ownerPeer = ownerPeerId.ToChannelPeer();
            var senderPeer = domainEvent.AggregateEvent.RequestInfo.UserId.ToUserPeer();

            var messageItem = new MessageItem(
                ownerPeer,
                ownerPeer,
                senderPeer,
                domainEvent.AggregateEvent.UserId,
                outMessageId,
                string.Empty,
                DateTime.UtcNow.ToTimestamp(),
                Random.Shared.NextInt64(),
                true,
                SendMessageType.MessageService,
                MessageType.Text,
                MessageSubType.ChatJoinByChatInvite,
                MessageAction: new TMessageActionChatJoinedByLink
                {
                    InviterId = domainEvent.AggregateEvent.InviterId
                },
                MessageActionType: MessageActionType.ChatJoinedByChatInvite
            );
            var command = new StartSendMessageCommand(TempId.New,
                domainEvent.AggregateEvent.RequestInfo,
                [new SendMessageItem(messageItem)]);
            Publish(command);
        }
        Emit(new ImportChatInviteCompletedSagaEvent(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.ChannelId, domainEvent.AggregateEvent.IsBroadcast, _state.ImportType));

        await CompleteAsync(cancellationToken);
    }
}