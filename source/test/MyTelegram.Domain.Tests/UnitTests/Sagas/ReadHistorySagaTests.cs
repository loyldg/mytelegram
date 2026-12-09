using AutoFixture;
using EventFlow;
using EventFlow.Aggregates.ExecutionResults;
using EventFlow.Commands;
using EventFlow.Core;
using MyTelegram.Domain.Aggregates.Dialog;
using MyTelegram.Domain.Aggregates.Messaging;
using MyTelegram.Domain.Aggregates.Temp;
using MyTelegram.Domain.Sagas;
using MyTelegram.Domain.Sagas.Identities;

namespace MyTelegram.Domain.Tests.UnitTests.Sagas;

public class ReadHistorySagaTests : TestsFor<ReadHistorySaga>
{
    private const long ReaderUserId = 1001;
    private const long SenderUserId = 1002;

    private readonly Mock<IIdGenerator> _idGenerator;

    public ReadHistorySagaTests()
    {
        _idGenerator = InjectMock<IIdGenerator>();
        _idGenerator.Setup(p => p.NextIdAsync(IdType.Pts, It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(31);
        Fixture.Customize<ReadHistorySagaId>(c => c.FromFactory(() => new ReadHistorySagaId($"read-{Guid.Empty}")));
    }

    [Fact]
    public async Task Already_Read_Inbox_Completes_Without_Consuming_Pts()
    {
        await HandleInboxAsync(SenderUserId, 40, alreadyRead: true);

        var completed = Sut.UncommittedEvents.Select(e => e.AggregateEvent).OfType<UpdateInboxMaxIdCompletedSagaEvent>().ShouldHaveSingleItem();
        completed.AlreadyRead.ShouldBeTrue();
        _idGenerator.Verify(p => p.NextIdAsync(It.IsAny<IdType>(), It.IsAny<long>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        Sut.PeekPendingCommandTypes().ShouldBeEmpty();
        Sut.State.ShouldBe(SagaState.Completed);
    }

    [Fact]
    public async Task Bot_Sender_Outbox_Is_Not_Moved()
    {
        await HandleInboxAsync(MyTelegramConsts.BotUserIdBase + 1, 40, alreadyRead: false);

        Sut.UncommittedEvents.Select(e => e.AggregateEvent).OfType<UpdateInboxMaxIdCompletedSagaEvent>().ShouldHaveSingleItem().Pts.ShouldBe(31);
        Sut.PeekPendingCommandTypes().ShouldBeEmpty();
        Sut.State.ShouldBe(SagaState.Completed);
    }

    [Fact]
    public async Task User_Sender_Outbox_Is_Moved()
    {
        await HandleInboxAsync(SenderUserId, 40, alreadyRead: false);

        Sut.PeekPendingCommandTypes().ShouldContain(nameof(UpdateReadOutboxMaxIdCommand));
        Sut.State.ShouldNotBe(SagaState.Completed);
    }

    [Fact]
    public async Task Already_Read_Outbox_Completes_Without_Consuming_Pts()
    {
        await HandleInboxAsync(SenderUserId, 40, alreadyRead: false);

        await Sut.HandleAsync(
            ToDomainEvent<DialogAggregate, DialogId, ReadOutboxMaxIdUpdatedEvent>(
                new ReadOutboxMaxIdUpdatedEvent(RequestInfo.Empty, SenderUserId, ReaderUserId, 40, true),
                DialogId.Create(SenderUserId, PeerType.User, ReaderUserId)),
            new Mock<ISagaContext>().Object,
            CancellationToken.None);

        Sut.UncommittedEvents.Select(e => e.AggregateEvent).OfType<UpdateOutboxMaxIdCompletedSagaEvent>().ShouldBeEmpty();
        // Only the reader's pts was consumed
        _idGenerator.Verify(p => p.NextIdAsync(IdType.Pts, SenderUserId, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        Sut.State.ShouldBe(SagaState.Completed);
    }

    private Task HandleInboxAsync(long senderUserId, int senderMessageId, bool alreadyRead)
    {
        var requestInfo = RequestInfo.Empty with { UserId = ReaderUserId, RequestId = Guid.NewGuid() };
        var inboxUpdated = new ReadInboxMaxIdUpdatedEvent(requestInfo, ReaderUserId, senderUserId, 50, senderUserId,
            senderMessageId, 0, alreadyRead);

        return Sut.HandleAsync(
            ToDomainEvent<DialogAggregate, DialogId, ReadInboxMaxIdUpdatedEvent>(
                inboxUpdated,
                DialogId.Create(ReaderUserId, PeerType.User, senderUserId)),
            new Mock<ISagaContext>().Object,
            CancellationToken.None);
    }

    internal static IDomainEvent<TAggregate, TIdentity, TEvent> ToDomainEvent<TAggregate, TIdentity, TEvent>(
        TEvent aggregateEvent,
        TIdentity identity)
        where TAggregate : IAggregateRoot<TIdentity>
        where TIdentity : IIdentity
        where TEvent : IAggregateEvent<TAggregate, TIdentity>
    {
        return new DomainEvent<TAggregate, TIdentity, TEvent>(
            aggregateEvent,
            new Metadata { EventId = global::EventFlow.Aggregates.EventId.New },
            DateTimeOffset.UtcNow,
            identity,
            1);
    }
}

public class ReadChannelHistorySagaTests : TestsFor<ReadChannelHistorySaga>
{
    private const long ReaderUserId = 1001;
    private const long ChannelId = MyTelegramConsts.ChannelIdBase + 1;

    public ReadChannelHistorySagaTests()
    {
        Fixture.Customize<ReadChannelHistorySagaId>(c => c.FromFactory(() => new ReadChannelHistorySagaId($"read-channel-{Guid.Empty}")));
    }

    [Fact]
    public async Task Outbox_Of_Every_Sender_Is_Moved_And_Saga_Completes()
    {
        await HandleInboxAsync([2001, 2002], alreadyRead: false);

        var commandBus = new Mock<ICommandBus>();
        var outboxCommands = new List<UpdateReadChannelOutboxCommand>();
        commandBus.Setup(p => p.PublishAsync(It.IsAny<UpdateReadChannelOutboxCommand>(), It.IsAny<CancellationToken>()))
            .Callback<ICommand<DialogAggregate, DialogId, IExecutionResult>, CancellationToken>((cmd, _) => outboxCommands.Add((UpdateReadChannelOutboxCommand)cmd))
            .ReturnsAsync(ExecutionResult.Success());
        commandBus.Setup(p => p.PublishAsync(It.IsAny<ICommand<ReadingHistoryAggregate, ReadingHistoryId, IExecutionResult>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ExecutionResult.Success());

        Sut.State.ShouldBe(SagaState.Completed);
        await Sut.PublishAsync(commandBus.Object, CancellationToken.None);

        outboxCommands.Select(p => p.AggregateId.Value).ShouldBe([
            DialogId.Create(2001, PeerType.Channel, ChannelId).Value,
            DialogId.Create(2002, PeerType.Channel, ChannelId).Value
        ]);
        outboxCommands.ShouldAllBe(p => p.MaxId == 100);
    }

    [Fact]
    public async Task Already_Read_Inbox_Moves_Nothing()
    {
        await HandleInboxAsync([], alreadyRead: true);

        Sut.PeekPendingCommandTypes().ShouldBeEmpty();
        Sut.State.ShouldBe(SagaState.Completed);
    }

    private Task HandleInboxAsync(List<long> outboxSenderUserIds, bool alreadyRead)
    {
        var requestInfo = RequestInfo.Empty with { UserId = ReaderUserId, RequestId = Guid.NewGuid() };

        return Sut.HandleAsync(
            ReadHistorySagaTests.ToDomainEvent<DialogAggregate, DialogId, UpdateReadChannelInboxEvent>(
                new UpdateReadChannelInboxEvent(requestInfo, ChannelId, outboxSenderUserIds, 100, alreadyRead),
                DialogId.Create(ReaderUserId, PeerType.Channel, ChannelId)),
            new Mock<ISagaContext>().Object,
            CancellationToken.None);
    }
}
