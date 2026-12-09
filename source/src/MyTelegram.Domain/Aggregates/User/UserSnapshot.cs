namespace MyTelegram.Domain.Aggregates.User;

public class UserSnapshot(
    long userId,
    long accessHash,
    string firstName,
    string? lastName,
    string phoneNumber,
    string? userName,
    byte[]? photo,
    bool isDeleted,
    long? photoId,
    long? fallbackPhotoId,
    PeerColor? color,
    PeerColor? profileColor,
    //GlobalPrivacySettings? globalPrivacySettings,
    bool premium,
    long? personalChannelId,
    //Birthday? birthday,
    int? profilePhotoUpdateDate,
    int? userNameUpdateDate,
    string? about
    )
    : ISnapshot
{
    public long AccessHash { get; } = accessHash;
    public string FirstName { get; } = firstName;

    public string? LastName { get; } = lastName;

    public string PhoneNumber { get; } = phoneNumber;
    public byte[]? Photo { get; } = photo;
    public bool IsDeleted { get; } = isDeleted;
    public long? PhotoId { get; } = photoId;
    public long? FallbackPhotoId { get; } = fallbackPhotoId;
    public PeerColor? Color { get; } = color;
    public PeerColor? ProfileColor { get; } = profileColor;
    //public GlobalPrivacySettings? GlobalPrivacySettings { get; } = globalPrivacySettings;
    public bool Premium { get; } = premium;
    public long? PersonalChannelId { get; } = personalChannelId;
    //public Birthday? Birthday { get; } = birthday;
    public int? ProfilePhotoUpdateDate { get; } = profilePhotoUpdateDate;
    public int? UserNameUpdateDate { get; } = userNameUpdateDate;
    public string? About { get; } = about;
    public long UserId { get; } = userId;
    public string? UserName { get; } = userName;
}
