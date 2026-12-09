using System.ComponentModel.DataAnnotations;

namespace MyTelegram.Messenger;
#nullable disable
public class MyTelegramMessengerServerOptions
{
    public string FileServerGrpcServiceUrl { get; set; }


    [RegularExpression("^([\\d]{3,6})|(\\s*)$")]
    public string FixedVerifyCode { get; set; }

    [Range(3, 6)]
    public int VerificationCodeLength { get; set; } = 5;

    [Range(60, int.MaxValue)]
    public int VerificationCodeExpirationSeconds { get; set; } = 300;

    [Range(1, int.MaxValue)]
    public int QrCodeExpireSeconds { get; set; } = MyTelegramConsts.QrCodeExpireSeconds;

    /// <summary>
    /// Maximum number of login codes that can be sent to one phone number in 24 hours, 0 means unlimited
    /// </summary>
    [Range(0, int.MaxValue)]
    public int MaxVerificationCodesPerPhoneNumberPerDay { get; set; } = 20;
    public string JoinChatDomain { get; set; }

    public int ChannelGetDifferenceIntervalSeconds { get; set; }

    public bool UseInMemoryFilters { get; set; }
    public int EditTimeLimit { get; set; }
    public List<WebRtcConnection> WebRtcConnections { get; set; }
    public int ThisDcId { get; set; }
    public List<DcOption> DcOptions { get; set; }
    public bool AutoCreateSuperGroup { get; set; }
    public bool EnableFutureAuthToken { get; set; }
    public bool SetPremiumToTrueAfterUserCreated { get; set; }
    public bool SendWelcomeMessageAfterUserSignIn { get; set; }
    public bool SetupPasswordRequired { get; set; }
    public bool EnableEmailLogin { get; set; }

    [RegularExpression("^([\\d]{6})|(\\s*)$")]
    public string? FixedEmailVerificationCode { get; set; }

    public long? SupportUserId { get; set; }
    public bool CheckPhoneNumberFormat { get; set; }
    public bool EnableSearchNonContacts { get; set; }
    public int MaxInMemoryContactCount { get; set; }
    public int RpcResultExpirationMinutes { get; set; }
    public EncryptionConfig EncryptionConfig { get; set; }
    /// <summary>
    /// Seconds after which a messageActionNoForwardsRequest expires (appConfig.no_forwards_request_expire_period)
    /// </summary>
    [Range(1, int.MaxValue)]
    public int NoForwardsRequestExpirePeriod { get; set; } = 86400;
    public int MaxChannelCount { get; set; }
}

public class EncryptionConfig
{
    public bool Enabled { get; set; }
    public string PhoneKey { get; set; }
    public List<KeyConfig> IndexKeys { get; set; }
    public List<KeyConfig> MessageKeys { get; set; }
}

public class KeyConfig
{
    public int Id { get; set; }
    public string Key { get; set; }
}