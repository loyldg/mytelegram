using System.Text;

namespace MyTelegram.Converters.TLObjects.LatestLayer;

internal sealed class PollResultsConverter(IObjectMapper objectMapper) : IPollResultsConverter, ITransientDependency
{

    public int Layer => Layers.LayerLatest;

    public IPollResults ToPollResults(long userId, IPollReadModel pollReadModel, IList<string>? chosenOptions)
    {
        var pollResults = objectMapper.Map<IPollReadModel, TPollResults>(pollReadModel);
        chosenOptions ??= [];
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var closed = pollReadModel.Closed || (pollReadModel.CloseDate > 0 && pollReadModel.CloseDate <= now);
        var isCreator = userId != 0 && pollReadModel.CreatorUserId == userId;
        var voted = chosenOptions.Count > 0;
        var hideResults = !closed && pollReadModel.HideResultsUntilClose && !isCreator;
        // The correct answers and the explanation of a quiz are only revealed after voting or closing
        var revealQuizAnswers = pollReadModel.Quiz && (voted || closed || isCreator);
        var showRecentVoters = pollReadModel.PublicVoters && !hideResults;

        var answerVoterDict = pollReadModel.AnswerVoters?.ToDictionary(p => p.Option) ?? [];
        var options = GetOptions(pollReadModel);
        pollResults.Results = [];
        foreach (var option in options)
        {
            answerVoterDict.TryGetValue(option, out var answerVoter);
            var voter = new TPollAnswerVoters
            {
                Option = Encoding.UTF8.GetBytes(option),
                Chosen = chosenOptions.Contains(option),
                Correct = revealQuizAnswers && (pollReadModel.CorrectAnswers?.Contains(option) ?? false)
            };
            if (!hideResults)
            {
                voter.Voters = answerVoter?.Voters ?? 0;
                // voters and recent_voters share the same flag
                voter.RecentVoters = showRecentVoters && answerVoter?.RecentVoters?.Count > 0
                    ? [.. answerVoter.RecentVoters.Select(p => p.ToPeer().ToPeer())]
                    : [];
            }

            pollResults.Results.Add(voter);
        }

        pollResults.TotalVoters = pollReadModel.TotalVoters;

        if (!revealQuizAnswers || string.IsNullOrEmpty(pollReadModel.Solution))
        {
            pollResults.Solution = null;
            pollResults.SolutionEntities = null;
            pollResults.SolutionMedia = null;
        }
        else
        {
            pollResults.SolutionEntities ??= [];
        }

        return pollResults;
    }

    private static IEnumerable<string> GetOptions(IPollReadModel pollReadModel)
    {
        if (pollReadModel.Answers2?.Count > 0)
        {
            return pollReadModel.Answers2.OfType<TPollAnswer>().Select(p => p.Option);
        }

        if (pollReadModel.Answers?.Count > 0)
        {
            return pollReadModel.Answers.Select(p => p.Option);
        }

        return pollReadModel.AnswerVoters?.Select(p => p.Option) ?? [];
    }
}