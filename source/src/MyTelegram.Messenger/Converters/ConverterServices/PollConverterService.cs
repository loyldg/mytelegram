namespace MyTelegram.Messenger.Converters.ConverterServices;

public class PollConverterService(
    IPollConverter pollConverter,
    IPollResultsConverter pollResultsConverter
    ) : IPollConverterService, ITransientDependency
{
    public IPoll ToPoll(IPollReadModel pollReadModel, long selfUserId = 0)
    {
        return pollConverter.ToPoll(pollReadModel, selfUserId);
    }

    public IPollResults ToPollResults(long userId, IPollReadModel pollReadModel, IList<string> chosenOptions)
    {
        return pollResultsConverter.ToPollResults(userId, pollReadModel, chosenOptions);
    }

    public IUpdates ToPollUpdates(long userId, IPollReadModel pollReadModel, IList<string> chosenOptions, bool includePoll = false)
    {
        var pollResults = ToPollResults(userId, pollReadModel, chosenOptions);

        var updateMessagePoll = new TUpdateMessagePoll
        {
            PollId = pollReadModel.PollId,
            Poll = includePoll ? ToPoll(pollReadModel, userId) : null,
            Results = pollResults
        };

        return new TUpdateShort
        {
            Date = DateTime.UtcNow.ToTimestamp(),
            Update = updateMessagePoll
        };
    }
}