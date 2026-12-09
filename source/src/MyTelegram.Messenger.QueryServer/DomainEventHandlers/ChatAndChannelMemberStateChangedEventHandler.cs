using MyTelegram.Messenger.Services.Interfaces;
namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class ChatAndChannelMemberStateChangedEventHandler(IEventBus eventBus,
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IUpdateLogWriter updateLogWriter
    ) : DomainEventHandlerBase(objectMessageSender, commandBus, idGenerator, updateLogWriter),
    ISubscribeAsynchronousTo<ChannelAggregate, ChannelId, ChannelCreatedEvent>,
    ISubscribeAsynchronousTo<ChannelMemberAggregate, ChannelMemberId, ChannelMemberCreatedEvent>,
    ISubscribeAsynchronousTo<ChannelMemberAggregate, ChannelMemberId, ChannelMemberBannedRightsChangedEvent>,
    ISubscribeAsynchronousTo<ChannelMemberAggregate, ChannelMemberId, ChannelMemberLeftEvent>,
    ISubscribeAsynchronousTo<ChannelMemberAggregate, ChannelMemberId, ChannelMemberLeftEvent2>
{
    public Task HandleAsync(IDomainEvent<ChannelAggregate, ChannelId, ChannelCreatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return eventBus.PublishAsync(new ChannelMemberChangedEvent(domainEvent.AggregateEvent.ChannelId,
            MemberStateChangeType.Add,
            [domainEvent.AggregateEvent.CreatorId]));
    }

    public Task HandleAsync(
        IDomainEvent<ChannelMemberAggregate, ChannelMemberId, ChannelMemberBannedRightsChangedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return eventBus.PublishAsync(new ChannelMemberBannedEvent(domainEvent.AggregateEvent.ChannelId,
            domainEvent.AggregateEvent.MemberUserId, domainEvent.AggregateEvent.BannedRights.ToIntValue(),
            domainEvent.AggregateEvent.BannedRights.UntilDate));
    }

    public async Task HandleAsync(
        IDomainEvent<ChannelMemberAggregate, ChannelMemberId, ChannelMemberCreatedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        await eventBus.PublishAsync(new ChannelMemberChangedEvent(domainEvent.AggregateEvent.ChannelId,
            MemberStateChangeType.Add,
            [domainEvent.AggregateEvent.UserId]));
    }

    public Task HandleAsync(IDomainEvent<ChannelMemberAggregate, ChannelMemberId, ChannelMemberLeftEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        return eventBus.PublishAsync(new ChannelMemberChangedEvent(domainEvent.AggregateEvent.ChannelId,
            MemberStateChangeType.Remove,
            [domainEvent.AggregateEvent.MemberUserId]));
    }

    public Task HandleAsync(IDomainEvent<ChannelMemberAggregate, ChannelMemberId, ChannelMemberLeftEvent2> domainEvent,
        CancellationToken cancellationToken)
    {
        return eventBus.PublishAsync(new ChannelMemberChangedEvent(domainEvent.AggregateEvent.ChannelId,
            MemberStateChangeType.Remove,
            [domainEvent.AggregateEvent.MemberUserId]));
    }
}
