using System.Security.Cryptography;
using System.Text;

namespace MyTelegram.Domain.Aggregates.AppCode;

[EnableAutoGeneration]
public class AppCodeAggregate : SnapshotAggregateRoot<AppCodeAggregate, AppCodeId, AppCodeSnapshot>
{
    private readonly int _expireMinutes = 10;
    private readonly int _maxAllowedSendCountPerDay = 100;
    private readonly int _maxFailedCount = 5;
    private readonly int _maxResendCount = 3;
    private readonly AppCodeState _state = new();

    public AppCodeAggregate(AppCodeId id) : base(id, SnapshotEveryFewVersionsStrategy.Default)
    {
        Register(_state);
    }

    public void CheckChangePhoneNumberCode(RequestInfo requestInfo, string code)
    {
        if (IsNew || _state.AppCodeType != AppCodeType.ChangePhoneNumber || _state.UserId != requestInfo.UserId)
        {
            RpcErrors.RpcErrors400.PhoneCodeInvalid.ThrowRpcError();
        }

        var isCodeValid = CheckCodeCore(code,
        _maxFailedCount,
        RpcErrors.RpcErrors400.PhoneCodeInvalid,
        RpcErrors.RpcErrors400.PhoneCodeExpired);

        Emit(new CheckChangePhoneNumberCodeCompletedEvent(requestInfo,
            isCodeValid,
            _state.PhoneNumber,
            _state.UserId));
    }

    public void CheckConfirmPhoneCode(RequestInfo requestInfo, string code)
    {
        if (IsNew || _state.AppCodeType != AppCodeType.ConfirmPhone || _state.UserId != requestInfo.UserId)
        {
            RpcErrors.RpcErrors400.CodeHashInvalid.ThrowRpcError();
        }

        var isCodeValid = CheckCodeCore(code,
            _maxFailedCount,
            RpcErrors.RpcErrors400.PhoneCodeInvalid,
            RpcErrors.RpcErrors400.PhoneCodeExpired);

        Emit(new CheckConfirmPhoneCodeCompletedEvent(requestInfo, isCodeValid, _state.UserId));
    }

    public void CancelCode(RequestInfo requestInfo,
        string phoneNumber,
        string phoneCodeHash)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        Emit(new AppCodeCanceledEvent(requestInfo, phoneNumber, phoneCodeHash));
    }

    public void CheckCode(RequestInfo requestInfo, string code)
    {
        var isValidCode = CheckCodeCore(code, _maxFailedCount);
        Emit(new CheckAppCodeCompletedEvent(requestInfo, isValidCode));
    }

    public void CheckSignInCode(RequestInfo requestInfo,
        string code,
        long userId)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);

        var isCodeValid = CheckCodeCore(code,
            _maxFailedCount,
            RpcErrors.RpcErrors400.PhoneCodeInvalid,
            RpcErrors.RpcErrors400.PhoneCodeExpired);

        Emit(new CheckSignInCodeCompletedEvent(requestInfo,
            isCodeValid,
            userId));
    }

    public void CheckSignUpCode(RequestInfo requestInfo,
        long userId,
        string phoneCodeHash,
        long accessHash,
        string phoneNumber,
        string firstName,
        string? lastName)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);

        // auth.signUp has no phone code, it is only allowed after auth.signIn verified the code
        // and returned auth.authorizationSignUpRequired
        if (!_state.IsSignUpAllowed && !_state.IsUsed && !_state.Canceled)
        {
            RpcErrors.RpcErrors400.PhoneCodeInvalid.ThrowRpcError();
        }

        var isCodeValid = CheckCodeCore(_state.Code,
            _maxFailedCount,
            RpcErrors.RpcErrors400.PhoneCodeInvalid,
            RpcErrors.RpcErrors400.PhoneCodeExpired);

        Emit(new CheckSignUpCodeCompletedEvent(requestInfo,
            isCodeValid,
            userId,
            accessHash,
            phoneNumber,
            firstName,
            lastName
        ));
    }

    public void CreateAppCode(RequestInfo requestInfo,
        long userId,
        string phoneNumber,
        string code,
        string phoneCodeHash,
        long creationTime,
        AppCodeType appCodeType
        )
    {
        Specs.AggregateIsNew.ThrowDomainErrorIfNotSatisfied(this);
        var expire = GetExpirationMinutes();

        Emit(new AppCodeCreatedEvent(requestInfo,
            userId,
            phoneNumber,
            code,
            expire,
            phoneCodeHash,
            creationTime,
            appCodeType
            ));
    }

    public void ResendAppCode(RequestInfo requestInfo, string code)
    {
        Specs.AggregateIsCreated.ThrowDomainErrorIfNotSatisfied(this);
        if (_state.Canceled || _state.IsUsed || DateTime.UtcNow.ToTimestamp() > _state.Expire)
        {
            RpcErrors.RpcErrors400.PhoneCodeExpired.ThrowRpcError();
        }

        if (_state.ResendCount >= _maxResendCount || _state.TodaySentCount >= _maxAllowedSendCountPerDay)
        {
            RpcErrors.RpcErrors406.SendCodeUnavailable.ThrowRpcError();
        }

        var expire = GetExpirationMinutes();
        Emit(new AppCodeResentEvent(requestInfo, _state.UserId, _state.PhoneNumber, code, expire, _state.PhoneCodeHash, _state.AppCodeType));
    }

    protected override Task<AppCodeSnapshot> CreateSnapshotAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(new AppCodeSnapshot(_state.UserId, _state.Expire, _state.FailedCount, _state.PhoneNumber, _state.PhoneCodeHash, _state.Code, _state.LastSmsCodeSendDate, _state.TotalSentCount,
            _state.TodaySentCount, _state.AppCodeType, _state.Canceled, _state.IsUsed, _state.IsSignUpAllowed,
              _state.ResendCount));
    }

    protected override Task LoadSnapshotAsync(AppCodeSnapshot snapshot, ISnapshotMetadata metadata,
        CancellationToken cancellationToken)
    {
        _state.LoadSnapshot(snapshot);

        return Task.CompletedTask;
    }

    private bool CheckCodeCore(string code, int maxFailedCount,
                RpcError? invalidCodeError = null,
        RpcError? codeExpiredError = null
    )
    {
        if (code.IsNullOrEmpty())
        {
            RpcErrors.RpcErrors400.PhoneCodeEmpty.ThrowRpcError();
        }

        if (_state.FailedCount >= maxFailedCount)
        {
            (invalidCodeError ?? RpcErrors.RpcErrors400.CodeInvalid).ThrowRpcError();
        }

        var now = DateTime.UtcNow.ToTimestamp();
        if (now > _state.Expire || _state.Canceled || _state.IsUsed)
        {
            (codeExpiredError ?? RpcErrors.RpcErrors400.PasswordRecoveryExpired).ThrowRpcError();
        }

        var expectedBytes = Encoding.UTF8.GetBytes(_state.Code.ToUpperInvariant());
        var actualBytes = Encoding.UTF8.GetBytes(code.ToUpperInvariant());
        return CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private int GetExpirationMinutes()
    {
        return DateTime.UtcNow.AddMinutes(_expireMinutes).ToTimestamp();
    }
}