namespace MyTelegram.ReadModel.Interfaces;

public interface IUserReadModel : IReadModel
{
    string? About { get; }
    long AccessHash { get; }
    int AccountTtl { get; }
    string FirstName { get; }
    string Id { get; }
    string? LastName { get; }
    DateTime LastUpdateDate { get; }
    string PhoneNumber { get; }
    int? PinnedMsgId { get; }
    List<int> PinnedMsgIdList { get; } // = new();
    bool Support { get; }
    long UserId { get; }
    string? UserName { get; }
    bool Verified { get; }
    long? ProfilePhotoId { get; }
    long? PersonalPhotoId { get; }
    long? FallbackPhotoId { get; }
    PeerColor? Color { get; }
    PeerColor? ProfileColor { get; }
    long? PersonalChannelId { get; }
    List<string>? Usernames { get; }
    DateTime? CreationTime { get; }
    int? ProfilePhotoUpdateDate { get; }
    int? UserNameUpdateDate { get; }
    bool IsDeleted { get; }
    Birthday? Birthday { get; }
}