namespace MyTelegram.ReadModel.Interfaces;

public interface IChannelReadModel : IReadModel
{
    string? About { get; }
    long AccessHash { get; }
    //GeoPoint? GeoPoint { get; }
    //string? Address { get; }

    List<ChatAdmin> AdminList { get; }
    bool Broadcast { get; }

    long ChannelId { get; }
    long CreatorId { get; }

    int Date { get; }

    ChatBannedRights? DefaultBannedRights { get; }
    string Id { get; }
    int LastSendDate { get; }

    long LastSenderPeerId { get; }
    bool MegaGroup { get; }
    int? ParticipantsCount { get; }
    int Pts { get; }
    bool Signatures { get; }
    bool SlowModeEnabled { get; }
    string Title { get; }
    int TopMessageId { get; }
    string? UserName { get; }
    long? LinkedChatId { get; }

    long? PhotoId { get; }
    bool NoForwards { get; }
    PeerColor? Color { get; }
    PeerColor? ProfileColor { get; }
    bool HasLink { get; }
    bool IsDeleted { get; }
    bool SignatureProfiles { get; }
    bool HiddenPreHistory { get; }
    bool ParticipantsHidden { get; }
    bool JoinToSend { get; }
    bool JoinRequest { get; }
}