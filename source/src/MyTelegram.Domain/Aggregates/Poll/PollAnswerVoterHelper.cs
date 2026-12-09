namespace MyTelegram.Domain.Aggregates.Poll;

public static class PollAnswerVoterHelper
{
    public const int MaxRecentVoters = 3;

    public static List<PollAnswerVoter> Clone(IEnumerable<PollAnswerVoter> answerVoters)
    {
        return answerVoters.Select(p => new PollAnswerVoter(p.Correct, p.Option, p.Voters, [.. p.RecentVoters ?? []]))
            .ToList();
    }

    /// <summary>
    /// Returns a new list with the voter moved to the front, keeping at most <see cref="MaxRecentVoters"/> voters
    /// </summary>
    public static List<long> AddRecentVoter(IEnumerable<long> recentVoters, long voterPeerId)
    {
        var newRecentVoters = new List<long>(MaxRecentVoters) { voterPeerId };
        foreach (var peerId in recentVoters)
        {
            if (newRecentVoters.Count == MaxRecentVoters)
            {
                break;
            }

            if (peerId != voterPeerId)
            {
                newRecentVoters.Add(peerId);
            }
        }

        return newRecentVoters;
    }
}
