namespace MyTelegram.Domain.Aggregates.Poll;

public record PollSnapshot(
    long PollId,
    List<string> Options,
    List<IPollAnswer> Answers2,
    bool Closed,
    bool Quiz,
    bool MultipleChoice,
    HashSet<long> VotedPeerIds,
    Peer ToPeer,
    long CreatorUid = 0,
    bool PublicVoters = false,
    int? CloseDate = null,
    List<string>? CorrectAnswers = null,
    List<PollAnswer>? Answers = null,
    bool OpenAnswers = false,
    bool RevotingDisabled = false,
    bool HideResultsUntilClose = false,
    List<PollAnswerVoter>? AnswerVoters = null,
    Dictionary<long, List<string>>? VoterOptions = null,
    List<long>? RecentVoters = null,
    int NextOptionIndex = 0) : ISnapshot;

[EnableAutoGeneration]
public class PollAggregate : SnapshotAggregateRoot<PollAggregate, PollId, PollSnapshot>
{
    private readonly PollState _state = new();

    public PollAggregate(PollId id) : base(id, SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);
    }

    public void UpdatePollVoters(List<PollAnswerVoter> answerVoters)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new PollVotersUpdatedEvent(_state.PollId, answerVoters));
    }

    public void DeletePollAnswer(RequestInfo requestInfo, Peer peer, string option, int messageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.IsClosed(DateTime.UtcNow.ToTimestamp()))
        {
            RpcErrors.RpcErrors400.MessagePollClosed.ThrowRpcError();
        }

        var addedPollAnswer = _state.Answers2
            .OfType<TPollAnswer>()
            .FirstOrDefault(p => string.Equals(p.Option, option, StringComparison.Ordinal) && p.AddedBy != null);
        if (addedPollAnswer == null)
        {
            RpcErrors.RpcErrors400.PollOptionInvalid.ThrowRpcError();
            return;
        }

        var isCreator = requestInfo.UserId == _state.CreatorUid;
        if (!isCreator)
        {
            if (addedPollAnswer.AddedBy is not TPeerUser addedBy || addedBy.UserId != requestInfo.UserId)
            {
                RpcErrors.RpcErrors403.MessageAuthorRequired.ThrowRpcError();
            }

            if ((addedPollAnswer.Date ?? 0) + MyTelegramConsts.PollAnswerDeletePeriod < DateTime.UtcNow.ToTimestamp())
            {
                RpcErrors.RpcErrors400.MessageEditTimeExpired.ThrowRpcError();
            }
        }

        IPollAnswer? pollAnswer = addedPollAnswer;
        var answers = _state.Answers2.Where(p => !ReferenceEquals(p, addedPollAnswer)).ToList();
        var deletedVoterPeerIds = _state.VoterOptions.Where(p => p.Value.Contains(option)).Select(p => p.Key).ToList();
        var totalVoters = _state.VoterOptions.Count(p => p.Value.Any(x => x != option));

        Emit(new PollAnswerDeletedEvent(requestInfo, peer, _state.PollId, answers, pollAnswer, messageId, option,
            deletedVoterPeerIds, totalVoters));
    }

    public void AddPollAnswer(RequestInfo requestInfo, Peer peer, IPollAnswer pollAnswer, int messageId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.IsClosed(DateTime.UtcNow.ToTimestamp()))
        {
            RpcErrors.RpcErrors400.MessagePollClosed.ThrowRpcError();
        }

        if (!_state.OpenAnswers)
        {
            RpcErrors.RpcErrors400.PollAnswerInvalid.ThrowRpcError();
        }

        if (pollAnswer is not TPollAnswer newPollAnswer || string.IsNullOrWhiteSpace(newPollAnswer.Text?.Text))
        {
            RpcErrors.RpcErrors400.PollAnswerInvalid.ThrowRpcError();
            return;
        }

        if (_state.Answers2.Count >= MyTelegramConsts.MaxVoteOptions)
        {
            RpcErrors.RpcErrors400.OptionsTooMuch.ThrowRpcError();
        }

        var text = newPollAnswer.Text.Text.Trim();
        if (_state.Answers2.OfType<TPollAnswer>()
            .Any(p => string.Equals(p.Text?.Text?.Trim(), text, StringComparison.OrdinalIgnoreCase)))
        {
            RpcErrors.RpcErrors400.PollOptionDuplicate.ThrowRpcError();
        }

        var addedPollAnswer = new TPollAnswer
        {
            Text = newPollAnswer.Text,
            Option = $"{_state.NextOptionIndex}",
            Media = newPollAnswer.Media,
            AddedBy = newPollAnswer.AddedBy ?? new TPeerUser { UserId = requestInfo.UserId },
            Date = newPollAnswer.Date ?? DateTime.UtcNow.ToTimestamp()
        };
        List<IPollAnswer> answers = [.. _state.Answers2, addedPollAnswer];
        pollAnswer = addedPollAnswer;

        Emit(new PollAnswerAddedEvent(requestInfo, peer, _state.PollId, answers, pollAnswer, messageId));
    }

    public void Vote(RequestInfo requestInfo, long voteUserPeerId, IReadOnlyCollection<string> options, int creatorMessageId = 0)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.IsClosed(DateTime.UtcNow.ToTimestamp()))
        {
            RpcErrors.RpcErrors400.MessagePollClosed.ThrowRpcError();
        }

        // A quiz answer can not be changed or retracted
        var previousOptions = _state.GetVoteOptionsByUserId(voteUserPeerId);
        if (previousOptions.Count > 0 && (_state.Quiz || _state.RevotingDisabled))
        {
            RpcErrors.RpcErrors400.RevoteNotAllowed.ThrowRpcError();
        }

        var newOptions = options.Distinct(StringComparer.Ordinal).ToList();
        if (!_state.MultipleChoice && newOptions.Count > 1)
        {
            RpcErrors.RpcErrors400.OptionInvalid.ThrowRpcError();
        }

        foreach (var option in newOptions)
        {
            if (!_state.Options.Contains(option))
            {
                RpcErrors.RpcErrors400.OptionInvalid.ThrowRpcError();
            }
        }

        var retractVoteOptions = previousOptions.Except(newOptions).ToList();
        var addedOptions = newOptions.Except(previousOptions).ToList();

        var answerVoters = PollAnswerVoterHelper.Clone(_state.AnswerVoters);
        foreach (var answerVoter in answerVoters)
        {
            if (retractVoteOptions.Contains(answerVoter.Option))
            {
                answerVoter.Voters = Math.Max(0, answerVoter.Voters - 1);
                answerVoter.RecentVoters.Remove(voteUserPeerId);
            }
            else if (addedOptions.Contains(answerVoter.Option))
            {
                answerVoter.Voters++;
                var optionRecentVoters = PollAnswerVoterHelper.AddRecentVoter(answerVoter.RecentVoters, voteUserPeerId);
                answerVoter.RecentVoters.Clear();
                answerVoter.RecentVoters.AddRange(optionRecentVoters);
            }
        }

        var totalVoters = _state.TotalVoters;
        var recentVoters = _state.RecentVoters.ToList();
        options = newOptions;
        if (newOptions.Count == 0)
        {
            if (previousOptions.Count > 0)
            {
                totalVoters--;
            }

            recentVoters.Remove(voteUserPeerId);
        }
        else
        {
            if (previousOptions.Count == 0)
            {
                totalVoters++;
            }

            recentVoters = PollAnswerVoterHelper.AddRecentVoter(recentVoters, voteUserPeerId);
        }

        Emit(new VoteSucceededEvent(
            requestInfo,
            _state.PollId,
            voteUserPeerId,
            options,
            _state.Answers,
            _state.CorrectAnswers,
            answerVoters,
            _state.ToPeer,
            retractVoteOptions,
            totalVoters,
            recentVoters,
            addedOptions,
            _state.PublicVoters,
            _state.CreatorUid,
            creatorMessageId
        ));
    }

    /// <summary>
    /// Closes the poll (messages.editMessage with poll.closed set), the closed poll is the result of the request.
    /// </summary>
    public void ClosePoll(RequestInfo requestInfo, int closeDate, int messageId = 0)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.Closed)
        {
            RpcErrors.RpcErrors400.MessageNotModified.ThrowRpcError();
        }

        Emit(new PollClosedEvent(requestInfo, _state.ToPeer, _state.PollId, closeDate, messageId));
    }

    public void CreatePoll(Peer toPeer,
        long pollId,
        bool multipleChoice,
        bool quiz,
        bool publicVoters,
        string question,
        List<PollAnswer> answers,
        IReadOnlyCollection<string>? correctAnswers,
        string? solution,
        //byte[]? solutionEntities,
        //byte[]? questionEntities
        IList<IMessageEntity>? solutionEntities,
        IList<IMessageEntity>? questionEntities,
        long creatorUserId)
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        if (answers.Count > MyTelegramConsts.MaxVoteOptions)
        {
            RpcErrors.RpcErrors400.OptionsTooMuch.ThrowRpcError();
        }

        Emit(new PollCreatedEvent(toPeer,
            pollId,
            multipleChoice,
            quiz,
            publicVoters,
            question,
            answers,
            correctAnswers,
            solution,
            solutionEntities,
            questionEntities,
            creatorUserId
        ));
    }

    public void CreatePoll2(Peer toPeer,
        long pollId,
        bool multipleChoice,
        bool quiz,
        bool publicVoters,
        string question,
        List<PollAnswer> answers,
        IReadOnlyCollection<string>? correctAnswers,
        string? solution,
        //byte[]? solutionEntities,
        //byte[]? questionEntities
        IList<IMessageEntity>? solutionEntities,
        IList<IMessageEntity>? questionEntities,
        long creatorUserId,
        int? closeDate,
        int? closePeriod,
        bool openAnswers,
        bool revotingDisabled,
        bool shuffleAnswers,
        bool hideResultsUntilClose,
        IMessageMedia? attachedMedia,
        IMessageMedia? solutionMedia,
        List<IPollAnswer> answers2,
        bool subscribersOnly = false,
        List<string>? countriesIso2 = null)
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        if (answers.Count > MyTelegramConsts.MaxVoteOptions || answers2.Count > MyTelegramConsts.MaxVoteOptions)
        {
            RpcErrors.RpcErrors400.OptionsTooMuch.ThrowRpcError();
        }

        if (answers2.Count == 0)
        {
            RpcErrors.RpcErrors400.PollAnswersInvalid.ThrowRpcError();
        }

        List<string> options = answers2.OfType<TPollAnswer>().Select(p => p.Option).ToList();
        if (options.Count != answers2.Count || options.Distinct(StringComparer.Ordinal).Count() != options.Count)
        {
            RpcErrors.RpcErrors400.PollAnswersInvalid.ThrowRpcError();
        }

        if (quiz)
        {
            if (correctAnswers == null || correctAnswers.Count == 0)
            {
                RpcErrors.RpcErrors400.QuizCorrectAnswersEmpty.ThrowRpcError();
            }

            if (!multipleChoice && correctAnswers!.Count > 1)
            {
                RpcErrors.RpcErrors400.QuizCorrectAnswersTooMuch.ThrowRpcError();
            }

            if (correctAnswers!.Any(p => !options.Contains(p)))
            {
                RpcErrors.RpcErrors400.QuizCorrectAnswerInvalid.ThrowRpcError();
            }
        }

        var date = DateTime.UtcNow.ToTimestamp();

        Emit(new PollCreatedV2Event(toPeer,
            pollId,
            multipleChoice,
            quiz,
            publicVoters,
            question,
            answers,
            correctAnswers,
            solution,
            solutionEntities,
            questionEntities,
            creatorUserId,
            closeDate,
            closePeriod,
            openAnswers,
            revotingDisabled,
            shuffleAnswers,
            hideResultsUntilClose,
            attachedMedia,
            solutionMedia,
            answers2,
            options,
            date,
            subscribersOnly,
            countriesIso2
            ));
    }

    public void CreateVoteAnswer(long pollId,
        long voterPeerId,
        string option,
        bool correct)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        var date = DateTime.UtcNow.ToTimestamp();
        Emit(new VoteAnswerCreatedEvent(pollId, voterPeerId, option, correct, date));
    }

    public void DeleteVoteAnswer(long pollId,
        long voterPeerId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new VoteAnswerDeletedEvent(pollId, voterPeerId));
    }

    protected override Task<PollSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(_state.CreateSnapshot());
    }

    protected override Task LoadSnapshotAsync(PollSnapshot snapshot, ISnapshotMetadata metadata, CancellationToken cancellationToken)
    {
        _state.LoadSnapshot(snapshot);

        return Task.CompletedTask;
    }
}