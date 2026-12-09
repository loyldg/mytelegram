namespace MyTelegram.Domain.Sagas;

public class VoteSaga : MyInMemoryAggregateSaga<VoteSaga, VoteSagaId, VoteSagaLocator>,
    ISagaIsStartedBy<PollAggregate, PollId, VoteSucceededEvent>
{
    private readonly VoteState _state = new();

    public VoteSaga(VoteSagaId id,
        IEventStore eventStore) : base(id, eventStore)
    {
        Register(_state);
    }

    public Task HandleAsync(IDomainEvent<PollAggregate, PollId, VoteSucceededEvent> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        var addedOptions = domainEvent.AggregateEvent.AddedOptions ?? domainEvent.AggregateEvent.Options;
        foreach (var option in addedOptions)
        {
            var correct = domainEvent.AggregateEvent.CorrectAnswers?.Contains(option);
            var command = new CreatePollVoterCommand(PollVoterId.Create(domainEvent.AggregateEvent.PollId, option, domainEvent.AggregateEvent.VoteUserPeerId),
                domainEvent.AggregateEvent.PollId,
                option,
                domainEvent.AggregateEvent.VoteUserPeerId,
                correct ?? false);
            Publish(command);
        }

        if (domainEvent.AggregateEvent.RetractVoteOptions?.Count > 0)
        {
            foreach (var option in domainEvent.AggregateEvent.RetractVoteOptions)
            {
                var command = new DeletePollVoterCommand(PollVoterId.Create(domainEvent.AggregateEvent.PollId, option,
                    domainEvent.AggregateEvent.VoteUserPeerId));
                Publish(command);
            }
        }

        var aggregateEvent = domainEvent.AggregateEvent;
        if (aggregateEvent is { PublicVoters: true, CreatorMessageId: > 0, AddedOptions.Count: > 0 } &&
            aggregateEvent.CreatorUid != aggregateEvent.VoteUserPeerId)
        {
            //// The dialog of the poll creator, it is the voter for private chats
            //var dialogPeer = aggregateEvent.ToPeer.PeerType == PeerType.User
            //    ? aggregateEvent.VoteUserPeerId.ToUserPeer()
            //    : aggregateEvent.ToPeer;
            //Publish(new AddUnreadPollVoteCommand(DialogId.Create(aggregateEvent.CreatorUid, dialogPeer),
            //    aggregateEvent.CreatorMessageId));
        }

        Emit(new VoteSagaCompletedSagaEvent(domainEvent.AggregateEvent.RequestInfo,
            domainEvent.AggregateEvent.PollId,
            domainEvent.AggregateEvent.VoteUserPeerId,
            domainEvent.AggregateEvent.Options,
            domainEvent.AggregateEvent.ToPeer));

        return CompleteAsync(cancellationToken);
    }
}
