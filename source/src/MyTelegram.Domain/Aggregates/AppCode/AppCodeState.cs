namespace MyTelegram.Domain.Aggregates.AppCode;

public class AppCodeState : AggregateState<AppCodeAggregate, AppCodeId, AppCodeState>,
    IApply<AppCodeCreatedEvent>,
    IApply<AppCodeResentEvent>,
    IApply<AppCodeCanceledEvent>,
    IApply<SignUpRequiredSagaEvent>,
    IApply<CheckSignUpCodeCompletedEvent>,
    IApply<CheckSignInCodeCompletedEvent>,
    IApply<CheckAppCodeCompletedEvent>,
    IApply<CheckChangePhoneNumberCodeCompletedEvent>,
    IApply<CheckConfirmPhoneCodeCompletedEvent>

{
    public bool Canceled { get; private set; }
    public string Code { get; private set; } = default!;
    public int Expire { get; private set; }
    public int FailedCount { get; private set; }
    /// <summary>
    /// The code has been consumed by a successful sign in, sign up or email verification and cannot be used again
    /// </summary>
    public bool IsUsed { get; private set; }
    /// <summary>
    /// The phone code has been verified by auth.signIn for a phone number that is not registered yet
    /// </summary>
    public bool IsSignUpAllowed { get; private set; }
    public DateTime LastSmsCodeSendDate { get; private set; }
    public string? PhoneNumber { get; private set; }
    public string PhoneCodeHash { get; private set; } = default!;
    public int ResendCount { get; private set; }
    public int TodaySentCount { get; private set; }
    public int TotalSentCount { get; private set; }
    public AppCodeType AppCodeType { get; private set; }
    public long UserId { get; private set; }
    public void Apply(AppCodeCanceledEvent aggregateEvent)
    {
        Canceled = true;
    }

    public void Apply(AppCodeCreatedEvent aggregateEvent)
    {
        UserId = aggregateEvent.UserId;
        PhoneNumber = aggregateEvent.PhoneNumber;
        PhoneCodeHash = aggregateEvent.PhoneCodeHash;
        Code = aggregateEvent.Code;
        Expire = aggregateEvent.Expire;
        AppCodeType = aggregateEvent.AppCodeType;
        LastSmsCodeSendDate = DateTime.UtcNow;
        TodaySentCount = 1;
        TotalSentCount = 1;
        FailedCount = 0;
    }

    public void Apply(AppCodeResentEvent aggregateEvent)
    {
        Code = aggregateEvent.Code;
        Expire = aggregateEvent.Expire;
        var now = DateTime.UtcNow;
        if (LastSmsCodeSendDate.Date == now.Date)
        {
            TodaySentCount++;
        }
        else
        {
            TodaySentCount = 1;
        }
        TotalSentCount++;
        LastSmsCodeSendDate = now;
        FailedCount = 0;
        ResendCount++;
    }

    public void Apply(CheckSignInCodeCompletedEvent aggregateEvent)
    {
        if (!aggregateEvent.IsCodeValid)
        {
            FailedCount++;
            return;
        }

        if (aggregateEvent.UserId == 0)
        {
            IsSignUpAllowed = true;
        }
        else
        {
            IsUsed = true;
        }
    }

    public void Apply(CheckSignUpCodeCompletedEvent aggregateEvent)
    {
        if (!aggregateEvent.IsCodeValid)
        {
            FailedCount++;
            return;
        }

        IsUsed = true;
        IsSignUpAllowed = false;
    }

    public void Apply(SignUpRequiredSagaEvent aggregateEvent)
    {
    }

    public void Apply(CheckAppCodeCompletedEvent aggregateEvent)
    {
        if (!aggregateEvent.IsValidCode)
        {
            FailedCount++;
            return;
        }

        IsUsed = true;
    }

    public void LoadSnapshot(AppCodeSnapshot snapshot)
    {
        UserId = snapshot.UserId;
        Expire = snapshot.Expire;
        FailedCount = snapshot.FailedCount;
        PhoneNumber = snapshot.PhoneNumber;
        PhoneCodeHash = snapshot.PhoneCodeHash;
        Code = snapshot.Code;
        LastSmsCodeSendDate = snapshot.LastSmsCodeSendDate;
        TotalSentCount = snapshot.TotalSentCount;
        TodaySentCount = snapshot.TodaySentCount;
        AppCodeType = snapshot.AppCodeType;
        Canceled = snapshot.Canceled;
        IsUsed = snapshot.IsUsed;
        IsSignUpAllowed = snapshot.IsSignUpAllowed;
        ResendCount = snapshot.ResendCount;
    }

    public void Apply(CheckChangePhoneNumberCodeCompletedEvent aggregateEvent)
    {
        if (!aggregateEvent.IsCodeValid)
        {
            FailedCount++;
            return;
        }

        IsUsed = true;
    }

    public void Apply(CheckConfirmPhoneCodeCompletedEvent aggregateEvent)
    {
        if (!aggregateEvent.IsCodeValid)
        {
            FailedCount++;
            return;
        }

        IsUsed = true;
    }
}
