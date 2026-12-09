namespace MyTelegram.Domain.Aggregates.Poll;

public class PollState : AggregateState<PollAggregate, PollId, PollState>, IApply<PollCreatedEvent>,
    IApply<VoteSucceededEvent>,
    IApply<VoteAnswerCreatedEvent>,
    IApply<VoteAnswerDeletedEvent>,
    IApply<PollClosedEvent>,
    IApply<PollCreatedV2Event>,
    IApply<PollAnswerAddedEvent>,
    IApply<PollAnswerDeletedEvent>,
    IApply<PollVotersUpdatedEvent>
{
    public long PollId { get; private set; }
    public long CreatorUid { get; private set; }
    public bool Closed { get; private set; }
    public bool PublicVoters { get; private set; }
    public bool MultipleChoice { get; private set; }
    public bool Quiz { get; private set; }
    public int? CloseDate { get; private set; }
    public Peer ToPeer { get; private set; } = default!;

    public List<string> Options { get; private set; } = [];
    public IReadOnlyCollection<string>? CorrectAnswers { get; private set; }
    public IReadOnlyCollection<PollAnswer> Answers { get; private set; } = [];
    public List<PollAnswerVoter> AnswerVoters { get; private set; } = [];

    /// <summary>
    /// The options chosen by each voter, keyed by voter peer id
    /// </summary>
    public Dictionary<long, List<string>> VoterOptions { get; private set; } = [];

    /// <summary>
    /// The latest voters of the poll, newest first
    /// </summary>
    public List<long> RecentVoters { get; private set; } = [];

    public bool OpenAnswers { get; private set; }
    public bool RevotingDisabled { get; private set; }
    public bool HideResultsUntilClose { get; private set; }
    public List<IPollAnswer> Answers2 { get; private set; } = [];

    /// <summary>
    /// The index used to build the option of the next answer, it never decreases so a deleted option is never reused
    /// </summary>
    public int NextOptionIndex { get; private set; }

    public int TotalVoters => VoterOptions.Count;

    public void Apply(PollCreatedEvent aggregateEvent)
    {
        PollId = aggregateEvent.PollId;
        Options = aggregateEvent.Answers.Select(p => p.Option).ToList();
        Answers = aggregateEvent.Answers;
        CorrectAnswers = aggregateEvent.CorrectAnswers;
        ToPeer = aggregateEvent.ToPeer;
        Quiz = aggregateEvent.Quiz;
        MultipleChoice = aggregateEvent.MultipleChoice;
        PublicVoters = aggregateEvent.PublicVoters;
        CreatorUid = aggregateEvent.CreatorUserId;
        AnswerVoters = CreateAnswerVoters(Options, CorrectAnswers);
        Answers2 = aggregateEvent.Answers.Select(IPollAnswer (p) => new TPollAnswer
        {
            Option = p.Option,
            Text = new TTextWithEntities
            {
                Text = p.Text,
                Entities = []
            }
        }).ToList();
        NextOptionIndex = Options.Count;
    }

    public void Apply(PollCreatedV2Event aggregateEvent)
    {
        PollId = aggregateEvent.PollId;
        Answers = aggregateEvent.Answers;
        CorrectAnswers = aggregateEvent.CorrectAnswers;
        ToPeer = aggregateEvent.ToPeer;
        Quiz = aggregateEvent.Quiz;
        MultipleChoice = aggregateEvent.MultipleChoice;
        PublicVoters = aggregateEvent.PublicVoters;
        CreatorUid = aggregateEvent.CreatorUserId;
        CloseDate = aggregateEvent.CloseDate;
        OpenAnswers = aggregateEvent.OpenAnswers;
        RevotingDisabled = aggregateEvent.RevotingDisabled;
        HideResultsUntilClose = aggregateEvent.HideResultsUntilClose;
        Answers2 = [.. aggregateEvent.Answers2];
        Options = [.. aggregateEvent.Options];
        AnswerVoters = CreateAnswerVoters(Options, CorrectAnswers);
        NextOptionIndex = Options.Count;
    }

    public void Apply(VoteSucceededEvent aggregateEvent)
    {
        AnswerVoters = PollAnswerVoterHelper.Clone(aggregateEvent.AnswerVoters);
        var voterPeerId = aggregateEvent.VoteUserPeerId;
        if (aggregateEvent.Options.Count == 0)
        {
            VoterOptions.Remove(voterPeerId);
            RecentVoters.Remove(voterPeerId);
        }
        else
        {
            VoterOptions[voterPeerId] = [.. aggregateEvent.Options];
            RecentVoters = aggregateEvent.RecentVoters != null
                ? [.. aggregateEvent.RecentVoters]
                : PollAnswerVoterHelper.AddRecentVoter(RecentVoters, voterPeerId);
        }
    }

    public void Apply(VoteAnswerCreatedEvent aggregateEvent)
    {
    }

    public void Apply(VoteAnswerDeletedEvent aggregateEvent)
    {
        VoterOptions.Remove(aggregateEvent.VoterPeerId);
    }

    public void Apply(PollClosedEvent aggregateEvent)
    {
        Closed = true;
        CloseDate = aggregateEvent.CloseDate;
    }

    public void Apply(PollAnswerAddedEvent aggregateEvent)
    {
        Answers2 = [.. aggregateEvent.Answers];
        if (aggregateEvent.PollAnswer is TPollAnswer pollAnswer && !Options.Contains(pollAnswer.Option))
        {
            Options.Add(pollAnswer.Option);
            AnswerVoters.Add(new PollAnswerVoter(false, pollAnswer.Option, 0, []));
        }

        NextOptionIndex++;
    }

    public void Apply(PollAnswerDeletedEvent aggregateEvent)
    {
        Answers2 = [.. aggregateEvent.Answers];
        Options.Remove(aggregateEvent.Option);
        AnswerVoters.RemoveAll(p => p.Option == aggregateEvent.Option);

        var emptyVoters = new List<long>();
        foreach (var (voterPeerId, options) in VoterOptions)
        {
            if (options.Remove(aggregateEvent.Option) && options.Count == 0)
            {
                emptyVoters.Add(voterPeerId);
            }
        }

        foreach (var voterPeerId in emptyVoters)
        {
            VoterOptions.Remove(voterPeerId);
            RecentVoters.Remove(voterPeerId);
        }
    }

    public void Apply(PollVotersUpdatedEvent aggregateEvent)
    {
        AnswerVoters = PollAnswerVoterHelper.Clone(aggregateEvent.AnswerVoters);
    }

    public List<string> GetVoteOptionsByUserId(long userId)
    {
        return VoterOptions.TryGetValue(userId, out var options) ? [.. options] : [];
    }

    public bool IsClosed(int now)
    {
        return Closed || CloseDate is > 0 && CloseDate <= now;
    }

    public void LoadSnapshot(PollSnapshot snapshot)
    {
        PollId = snapshot.PollId;
        Options = snapshot.Options ?? [];
        Answers2 = snapshot.Answers2 ?? [];
        Closed = snapshot.Closed;
        Quiz = snapshot.Quiz;
        MultipleChoice = snapshot.MultipleChoice;
        ToPeer = snapshot.ToPeer;
        CreatorUid = snapshot.CreatorUid;
        PublicVoters = snapshot.PublicVoters;
        CloseDate = snapshot.CloseDate;
        CorrectAnswers = snapshot.CorrectAnswers;
        Answers = snapshot.Answers ?? [];
        OpenAnswers = snapshot.OpenAnswers;
        RevotingDisabled = snapshot.RevotingDisabled;
        HideResultsUntilClose = snapshot.HideResultsUntilClose;
        AnswerVoters = snapshot.AnswerVoters != null
            ? PollAnswerVoterHelper.Clone(snapshot.AnswerVoters)
            : CreateAnswerVoters(Options, CorrectAnswers);
        VoterOptions = snapshot.VoterOptions?.ToDictionary(p => p.Key, p => p.Value.ToList()) ?? [];
        RecentVoters = snapshot.RecentVoters?.ToList() ?? [];
        NextOptionIndex = snapshot.NextOptionIndex > 0 ? snapshot.NextOptionIndex : Options.Count;
    }

    public PollSnapshot CreateSnapshot()
    {
        return new PollSnapshot(PollId,
            [.. Options],
            [.. Answers2],
            Closed,
            Quiz,
            MultipleChoice,
            [.. VoterOptions.Keys],
            ToPeer,
            CreatorUid,
            PublicVoters,
            CloseDate,
            CorrectAnswers?.ToList(),
            Answers.ToList(),
            OpenAnswers,
            RevotingDisabled,
            HideResultsUntilClose,
            PollAnswerVoterHelper.Clone(AnswerVoters),
            VoterOptions.ToDictionary(p => p.Key, p => p.Value.ToList()),
            [.. RecentVoters],
            NextOptionIndex);
    }

    private static List<PollAnswerVoter> CreateAnswerVoters(IEnumerable<string> options,
        IReadOnlyCollection<string>? correctAnswers)
    {
        return options.Select(p => new PollAnswerVoter(correctAnswers?.Contains(p) ?? false, p, 0, [])).ToList();
    }
}
