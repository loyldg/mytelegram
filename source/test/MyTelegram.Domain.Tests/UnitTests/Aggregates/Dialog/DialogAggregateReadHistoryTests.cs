using AutoFixture;
using MyTelegram.Domain.Aggregates.Dialog;

namespace MyTelegram.Domain.Tests.UnitTests.Aggregates.Dialog;

public class DialogAggregateReadHistoryTests : TestsFor<DialogAggregate>
{
    private const long OwnerUserId = 1001;
    private const long PeerUserId = 1002;
    private const long ChannelId = MyTelegramConsts.ChannelIdBase + 1;

    public DialogAggregateReadHistoryTests()
    {
        Fixture.Customize<DialogId>(c => c.FromFactory(() => DialogId.Create(OwnerUserId, ChannelId.ToChannelPeer())));
    }

    [Fact]
    public void Reading_An_Older_Inbox_Max_Id_Keeps_The_Read_Position()
    {
        CreateDialog(PeerUserId.ToUserPeer());

        Sut.UpdateReadInboxMaxId(A<RequestInfo>(), 12, PeerUserId, 12, 1);
        Sut.UpdateReadInboxMaxId(A<RequestInfo>(), 11, PeerUserId, 11, 2);

        var events = Emitted<ReadInboxMaxIdUpdatedEvent>();
        events[0].AlreadyRead.ShouldBeFalse();
        events[1].AlreadyRead.ShouldBeTrue();
        events[1].ReadInboxMaxId.ShouldBe(12);
        events[1].UnreadCount.ShouldBe(1);
    }

    [Fact]
    public void Reading_The_Same_Inbox_Max_Id_Twice_Is_Already_Read()
    {
        CreateDialog(PeerUserId.ToUserPeer());

        Sut.UpdateReadInboxMaxId(A<RequestInfo>(), 12, PeerUserId, 12, 0);
        Sut.UpdateReadInboxMaxId(A<RequestInfo>(), 12, PeerUserId, 12, 0);

        Emitted<ReadInboxMaxIdUpdatedEvent>()[1].AlreadyRead.ShouldBeTrue();
    }

    [Fact]
    public void Reading_The_Inbox_Resets_The_Unread_Count()
    {
        CreateDialog(PeerUserId.ToUserPeer());
        ReceiveMessages(10, 11, 12);

        Sut.UpdateReadInboxMaxId(A<RequestInfo>(), 12, PeerUserId, 12, 0);
        // A message deleted after the read was not unread any more
        Sut.RemoveDeletedMessages(11, [12], [12]);

        Emitted<DialogMessagesDeletedEvent>().Single().DeletedUnreadCount.ShouldBe(0);
        Sut.UpdateReadInboxMaxId(A<RequestInfo>(), 5, PeerUserId, 5, 9);
        Emitted<ReadInboxMaxIdUpdatedEvent>()[1].UnreadCount.ShouldBe(0);
    }

    [Fact]
    public void Reading_An_Older_Outbox_Max_Id_Keeps_The_Read_Position()
    {
        CreateDialog(PeerUserId.ToUserPeer());

        Sut.UpdateReadOutboxMaxId(A<RequestInfo>(), 20);
        Sut.UpdateReadOutboxMaxId(A<RequestInfo>(), 15);

        var events = Emitted<ReadOutboxMaxIdUpdatedEvent>();
        events[0].AlreadyRead.ShouldBeFalse();
        events[1].AlreadyRead.ShouldBeTrue();
        events[1].ReadOutboxMaxId.ShouldBe(20);
    }

    [Fact]
    public void Reading_An_Older_Channel_Inbox_Max_Id_Does_Not_Move_Any_Outbox()
    {
        CreateDialog(ChannelId.ToChannelPeer());

        Sut.UpdateReadChannelInbox(A<RequestInfo>(), ChannelId, [5, 6], 100);
        Sut.UpdateReadChannelInbox(A<RequestInfo>(), ChannelId, [7], 80);

        var events = Emitted<UpdateReadChannelInboxEvent>();
        events[0].AlreadyRead.ShouldBeFalse();
        events[0].OutboxSenderUserIds.ShouldBe([5, 6]);
        events[1].AlreadyRead.ShouldBeTrue();
        events[1].MaxId.ShouldBe(100);
        events[1].OutboxSenderUserIds.ShouldBeEmpty();
    }

    [Fact]
    public void Channel_Outbox_Never_Moves_Backwards()
    {
        CreateDialog(ChannelId.ToChannelPeer());

        Sut.UpdateReadChannelOutbox(A<RequestInfo>(), 100);
        Sut.UpdateReadChannelOutbox(A<RequestInfo>(), 80);
        Sut.UpdateReadChannelOutbox(A<RequestInfo>(), 100);

        Emitted<UpdateReadChannelOutboxEvent>().ShouldHaveSingleItem().MaxId.ShouldBe(100);
    }

    [Fact]
    public void Channel_Outbox_Of_A_Dialog_That_Was_Never_Created_Is_Ignored()
    {
        Sut.UpdateReadChannelOutbox(A<RequestInfo>(), 100);

        Sut.UncommittedEvents.ShouldBeEmpty();
    }

    private List<TEvent> Emitted<TEvent>() =>
        Sut.UncommittedEvents.Select(p => p.AggregateEvent).OfType<TEvent>().ToList();

    private void CreateDialog(Peer toPeer)
    {
        Sut.ApplyEvents([
            ADomainEvent<DialogAggregate, DialogId, DialogCreatedEvent>(
                new DialogCreatedEvent(OwnerUserId, toPeer, 0, 0, DateTime.UtcNow), 1)
        ]);
    }

    private void ReceiveMessages(params int[] messageIds)
    {
        var sequence = Sut.Version;
        Sut.ApplyEvents(messageIds.Select(messageId => (IDomainEvent)ADomainEvent<DialogAggregate, DialogId, InboxMessageReceivedEvent>(
            new InboxMessageReceivedEvent(A<RequestInfo>(), messageId, OwnerUserId, PeerUserId.ToUserPeer(), 1),
            ++sequence)).ToList());
    }
}
