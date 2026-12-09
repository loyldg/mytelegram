using MyTelegram.Domain.Aggregates.Poll;
using MyTelegram.Messenger.Services.Interfaces;

namespace MyTelegram.Messenger.QueryServer.DomainEventHandlers;

public class VoteDomainEventHandler(
    IObjectMessageSender objectMessageSender,
    ICommandBus commandBus,
    IIdGenerator idGenerator,
    IQueryProcessor queryProcessor,
    ISendVoteConverterService sendVoteConverterService,
    IUpdateLogWriter updateLogWriter
    )
    :
        DomainEventHandlerBase(objectMessageSender, commandBus, idGenerator, updateLogWriter),
        ISubscribeAsynchronousTo<VoteSaga, VoteSagaId, VoteSagaCompletedSagaEvent>,
        ISubscribeAsynchronousTo<PollAggregate, PollId, PollClosedEvent>
{
    public async Task HandleAsync(IDomainEvent<VoteSaga, VoteSagaId, VoteSagaCompletedSagaEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var aggregateEvent = domainEvent.AggregateEvent;
        var pollReadModel = await queryProcessor
            .ProcessAsync(new GetPollQuery(aggregateEvent.PollId), cancellationToken);
        if (pollReadModel == null)
        {
            return;
        }

        var voterUserId = aggregateEvent.RequestInfo.UserId;
        var selfUpdates = sendVoteConverterService.ToSelfUpdates(
            voterUserId,
            pollReadModel,
            aggregateEvent.ChosenOptions.ToList());
        await SendRpcMessageToClientAsync(aggregateEvent.RequestInfo, selfUpdates);

        await PushUpdatesToPeerAsync(voterUserId.ToUserPeer(),
            selfUpdates,
            aggregateEvent.RequestInfo.PermAuthKeyId);

        await PushResultsToMembersAsync(pollReadModel, aggregateEvent.ToPeer, voterUserId, false);
    }

    public async Task HandleAsync(IDomainEvent<PollAggregate, PollId, PollClosedEvent> domainEvent,
        CancellationToken cancellationToken)
    {
        var pollReadModel = await queryProcessor
            .ProcessAsync(new GetPollQuery(domainEvent.AggregateEvent.PollId), cancellationToken);
        if (pollReadModel == null)
        {
            return;
        }

        // Events stored before the request info was added have none
        var requestInfo = domainEvent.AggregateEvent.RequestInfo;
        if (requestInfo != null)
        {
            var updates = sendVoteConverterService.ToUpdates(requestInfo.UserId, pollReadModel, [], true);
            await SendRpcMessageToClientAsync(requestInfo, updates);
        }

        await PushResultsToMembersAsync(pollReadModel, domainEvent.AggregateEvent.ToPeer, null, true);
    }

    private async Task PushResultsToMembersAsync(IPollReadModel pollReadModel, Peer toPeer, long? voterUserId,
        bool includePoll)
    {
        var creatorUserId = pollReadModel.CreatorUserId ?? 0;
        var updatesForMember = sendVoteConverterService.ToUpdates(0, pollReadModel, [], includePoll);
        // The creator can see the results of a poll that hides the results until it is closed
        var sendCreatorResultsSeparately = pollReadModel.HideResultsUntilClose && creatorUserId != 0 &&
                                           creatorUserId != voterUserId;

        if (toPeer.PeerType == PeerType.User)
        {
            // In a private chat the poll belongs to both the sender and the receiver
            var userIds = new HashSet<long> { toPeer.PeerId };
            if (creatorUserId != 0)
            {
                userIds.Add(creatorUserId);
            }

            foreach (var userId in userIds)
            {
                if (userId == voterUserId || (sendCreatorResultsSeparately && userId == creatorUserId))
                {
                    continue;
                }

                await PushUpdatesToPeerAsync(userId.ToUserPeer(), updatesForMember);
            }
        }
        else
        {
            var excludeUserIds = new List<long>();
            if (voterUserId.HasValue)
            {
                excludeUserIds.Add(voterUserId.Value);
            }

            if (sendCreatorResultsSeparately)
            {
                excludeUserIds.Add(creatorUserId);
            }

            await PushUpdatesToPeerAsync(toPeer, updatesForMember, excludeUserIds: excludeUserIds);
        }

        if (sendCreatorResultsSeparately)
        {
            var updatesForCreator = sendVoteConverterService.ToUpdates(creatorUserId, pollReadModel, [], includePoll);
            await PushUpdatesToPeerAsync(creatorUserId.ToUserPeer(), updatesForCreator);
        }
    }
}
