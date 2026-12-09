namespace MyTelegram.Domain.Aggregates.AppCode;

public record AppCodeSnapshot(
    long UserId,
    int Expire,
    int FailedCount,
    string? PhoneNumber,
    string PhoneCodeHash,
    string Code,
    DateTime LastSmsCodeSendDate,
    int TotalSentCount,
    int TodaySentCount,
    AppCodeType AppCodeType,
    bool Canceled = false,
    bool IsUsed = false,
    bool IsSignUpAllowed = false,
    int ResendCount = 0
    )
    : ISnapshot;
