namespace MyTelegram.Messenger.Converters.ConverterServices.Messages;

internal sealed class SendVoteConverterService(IPollConverterService pollConverterService) : ISendVoteConverterService, ITransientDependency
{
    public IUpdates ToSelfUpdates(long userId, IPollReadModel pollReadModel, List<string> chosenOptions)
    {
        var updateMessagePoll = new TUpdateMessagePoll
        {
            Poll = pollConverterService.ToPoll(pollReadModel, userId),
            PollId = pollReadModel.PollId,
            Results = pollConverterService.ToPollResults(userId, pollReadModel, chosenOptions)
        };

        return ToUpdates(updateMessagePoll);
    }

    public IUpdates ToUpdates(long userId, IPollReadModel pollReadModel, List<string> chosenOptions, bool includePoll = false)
    {
        var pollResults = pollConverterService.ToPollResults(userId, pollReadModel, chosenOptions);
        pollResults.Min = true;
        var updateMessagePoll = new TUpdateMessagePoll
        {
            PollId = pollReadModel.PollId,
            Poll = includePoll ? pollConverterService.ToPoll(pollReadModel, userId) : null,
            Results = pollResults
        };

        return ToUpdates(updateMessagePoll);
    }

    private static TUpdates ToUpdates(TUpdateMessagePoll updateMessagePoll)
    {
        return new TUpdates
        {
            Updates = [updateMessagePoll],
            Chats = [],
            Users = [],
            Date = DateTime.UtcNow.ToTimestamp()
        };
    }
}
