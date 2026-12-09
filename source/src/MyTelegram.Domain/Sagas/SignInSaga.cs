namespace MyTelegram.Domain.Sagas;

public class SignInSaga :
    MyInMemoryAggregateSaga<SignInSaga, SignInSagaId, SignInSagaLocator>,
    ISagaIsStartedBy<AppCodeAggregate, AppCodeId, CheckSignInCodeCompletedEvent>,
    ISagaHandles<UserAggregate, UserId, CheckUserStatusCompletedEvent>
{
    private readonly SignInSagaState _state = new();

    public SignInSaga(SignInSagaId id, IEventStore eventStore) : base(id, eventStore)
    {
        Register(_state);
    }

    public Task HandleAsync(IDomainEvent<UserAggregate, UserId, CheckUserStatusCompletedEvent> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        Emit(new SignInSuccessSagaEvent(_state.RequestInfo,
            _state.RequestInfo.AuthKeyId,
            _state.RequestInfo.PermAuthKeyId,
            domainEvent.AggregateEvent.UserId,
            domainEvent.AggregateEvent.AccessHash,
            domainEvent.AggregateEvent.UserId == 0,
            domainEvent.AggregateEvent.PhoneNumber,
            domainEvent.AggregateEvent.FirstName,
            domainEvent.AggregateEvent.LastName));

        return CompleteAsync(cancellationToken);
    }

    public async Task HandleAsync(IDomainEvent<AppCodeAggregate, AppCodeId, CheckSignInCodeCompletedEvent> domainEvent,
        ISagaContext sagaContext,
        CancellationToken cancellationToken)
    {
        await CheckUserStatusAsync(domainEvent.AggregateEvent.RequestInfo, domainEvent.AggregateEvent.IsCodeValid,
            domainEvent.AggregateEvent.UserId);
    }

    private async Task CheckUserStatusAsync(RequestInfo requestInfo, bool isCodeValid, long userId)
    {
        if (!isCodeValid)
        {
            await CompleteAsync();
            //return;
            RpcErrors.RpcErrors400.PhoneCodeInvalid.ThrowRpcError();
        }

        if (userId == 0)
        {
            Emit(new SignUpRequiredSagaEvent(requestInfo));
            await CompleteAsync();
            return;
        }

        Emit(new SignInStartedSagaEvent(requestInfo));
        var checkUserStatusCommand = new CheckUserStatusCommand(UserId.Create(userId),
            requestInfo);
        Publish(checkUserStatusCommand);
    }
}
