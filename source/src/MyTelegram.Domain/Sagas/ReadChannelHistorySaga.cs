namespace MyTelegram.Domain.Sagas;

public class ReadChannelHistorySaga : MyInMemoryAggregateSaga<ReadChannelHistorySaga, ReadChannelHistorySagaId,
        ReadChannelHistorySagaLocator>,
    ISagaIsStartedBy<DialogAggregate, DialogId, UpdateReadChannelInboxEvent>
{
    private readonly ReadChannelHistorySagaState _state = new();

    public ReadChannelHistorySaga(ReadChannelHistorySagaId id
        , IEventStore eventStore) : base(id, eventStore)
    {
        Register(_state);
    }

    public Task HandleAsync(IDomainEvent<DialogAggregate, DialogId, UpdateReadChannelInboxEvent> domainEvent,
        ISagaContext sagaContext, CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        Emit(new ReadChannelHistoryStartedSagaEvent(aggregateEvent.RequestInfo, aggregateEvent.ChannelId));

        // The reader gets its rpc result from the inbox event, the outbox of each sender is moved independently
        if (!aggregateEvent.AlreadyRead)
        {
            CreateReadingHistory(aggregateEvent.ChannelId, aggregateEvent.MaxId);

            foreach (var senderUserId in aggregateEvent.OutboxSenderUserIds ?? [])
            {
                var command = new UpdateReadChannelOutboxCommand(
                    DialogId.Create(senderUserId, PeerType.Channel, aggregateEvent.ChannelId),
                    _state.RequestInfo,
                    aggregateEvent.MaxId);
                Publish(command);
            }
        }

        return CompleteAsync(cancellationToken);
    }

    private void CreateReadingHistory(long channelId, int messageId)
    {
        var command = new CreateReadingHistoryCommand(
            ReadingHistoryId.Create(_state.RequestInfo.UserId, channelId, messageId), _state.RequestInfo.UserId,
            channelId,
            messageId, DateTime.UtcNow.ToTimestamp());
        Publish(command);
    }
}
