using AutoFixture;
using EventFlow;
using EventFlow.Aggregates.ExecutionResults;
using EventFlow.Commands;
using EventFlow.Core;
using MyTelegram.Domain.Aggregates.Dialog;
using MyTelegram.Domain.Aggregates.Temp;
using MyTelegram.Domain.Sagas.Events;

namespace MyTelegram.Domain.Tests.UnitTests.Sagas;

public class SendMessageSagaTests : TestsFor<SendMessageSaga>
{
    private const long SelfUserId = 3001;
    private const long TargetUserId = 3002;

    private readonly Mock<ISagaContext> _sagaContext;

    public SendMessageSagaTests()
    {
        Fixture.Customize<SendMessageSagaId>(c => c.FromFactory(() => new SendMessageSagaId($"sendmessagesaga-{Guid.NewGuid()}")));
        Fixture.Inject<IIdGenerator>(new SimpleInMemoryIdGenerator());
        _sagaContext = InjectMock<ISagaContext>();
    }

    private static RequestInfo Request => RequestInfo.Empty with { UserId = SelfUserId, ReqMsgId = 1 };

    [Fact]
    public async Task Forward_To_Saved_Messages_Updates_Dialog_Of_Owner_Not_Original_Author()
    {
        var selfPeer = new Peer(PeerType.Self, SelfUserId);
        // A forwarded message keeps the original author as sender
        var messageItem = new MessageItem(SelfUserId.ToUserPeer(), selfPeer, TargetUserId.ToUserPeer(), TargetUserId, 0, "text", 1, 100, true);

        var command = await SendOutboxMessageAsync(messageItem);

        command.AggregateId.ShouldBe(DialogId.Create(SelfUserId, selfPeer));
        command.OwnerUserId.ShouldBe(SelfUserId);
    }

    [Fact]
    public async Task Private_Message_Updates_Dialog_Of_Sender()
    {
        var messageItem = new MessageItem(SelfUserId.ToUserPeer(), TargetUserId.ToUserPeer(), SelfUserId.ToUserPeer(), SelfUserId, 0, "text", 1, 100, true);

        var command = await SendOutboxMessageAsync(messageItem);

        command.AggregateId.ShouldBe(DialogId.Create(SelfUserId, TargetUserId.ToUserPeer()));
        command.OwnerUserId.ShouldBe(SelfUserId);
    }

    private async Task<UpdateDialogCommand> SendOutboxMessageAsync(MessageItem messageItem)
    {
        var startedEvent = new SendMessageStartedEvent(Request, [new SendMessageItem(messageItem)], false, false, false);
        await Sut.HandleAsync(ToDomainEvent<TempAggregate, TempId, SendMessageStartedEvent>(startedEvent, TempId.New),
            _sagaContext.Object, CancellationToken.None);
        var outboxItem = Sut.UncommittedEvents.Select(p => p.AggregateEvent).OfType<SendMessageStartedSagaEvent>().Single()
            .SendMessageItems.Single().MessageItem;

        var outboxCreatedEvent = new OutboxMessageCreatedEvent(Request, outboxItem, [], null, false, 1, null, []);
        await Sut.HandleAsync(ToDomainEvent<MessageAggregate, MessageId, OutboxMessageCreatedEvent>(outboxCreatedEvent,
                MessageId.Create(SelfUserId, outboxItem.MessageId)),
            _sagaContext.Object, CancellationToken.None);

        var commands = new List<UpdateDialogCommand>();
        var commandBus = new Mock<ICommandBus>();
        commandBus.Setup(p => p.PublishAsync(It.IsAny<UpdateDialogCommand>(), It.IsAny<CancellationToken>()))
            .Callback<ICommand<DialogAggregate, DialogId, IExecutionResult>, CancellationToken>((command, _) => commands.Add((UpdateDialogCommand)command))
            .ReturnsAsync(ExecutionResult.Success());
        await Sut.PublishAsync(commandBus.Object, CancellationToken.None);

        return commands.ShouldHaveSingleItem();
    }

    private static IDomainEvent<TAggregate, TIdentity, TEvent> ToDomainEvent<TAggregate, TIdentity, TEvent>(TEvent aggregateEvent,
        TIdentity identity)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TEvent : IAggregateEvent<TAggregate, TIdentity>
    {
        return new DomainEvent<TAggregate, TIdentity, TEvent>(aggregateEvent,
            new Metadata { EventId = global::EventFlow.Aggregates.EventId.New },
            DateTimeOffset.UtcNow,
            identity,
            1);
    }
}
