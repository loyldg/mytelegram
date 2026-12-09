namespace MyTelegram.Converters.TLObjects.LatestLayer;

internal sealed class PollConverter(IObjectMapper objectMapper, IPollResultsConverter pollResultsConverter)
    : IPollConverter, ITransientDependency
{
    public int Layer => Layers.LayerLatest;

    public IPoll ToPoll(IPollReadModel readModel, long selfUserId = 0)
    {
        var poll = objectMapper.Map<IPollReadModel, TPoll>(readModel);
        var isCreator = selfUserId != 0 && readModel.CreatorUserId == selfUserId;
        poll.Creator = isCreator;
        if (readModel.ShuffleAnswers && !isCreator && selfUserId != 0 && poll.Answers?.Count > 1)
        {
            // The answer order is shuffled per user and stays the same for the same user
            poll.Answers = [.. poll.Answers.OrderBy(p => GetShuffleKey(readModel.PollId, selfUserId, p))];
        }

        return poll;
    }

    public IPollResults ToPollResults(IPollReadModel pollReadModel, IList<string>? chosenOptions, long selfUserId = 0)
    {
        return pollResultsConverter.ToPollResults(selfUserId, pollReadModel, chosenOptions);
    }

    private static ulong GetShuffleKey(long pollId, long userId, IPollAnswer answer)
    {
        var option = answer is TPollAnswer pollAnswer ? pollAnswer.Option : string.Empty;
        var hash = (ulong)pollId ^ ((ulong)userId * 0x9E3779B97F4A7C15);
        foreach (var c in option)
        {
            hash = (hash ^ c) * 1099511628211;
        }

        hash ^= hash >> 33;
        hash *= 0xff51afd7ed558ccd;
        hash ^= hash >> 33;

        return hash;
    }
}
