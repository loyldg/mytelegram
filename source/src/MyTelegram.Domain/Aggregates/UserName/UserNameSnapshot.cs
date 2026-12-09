namespace MyTelegram.Domain.Aggregates.UserName;

public class UserNameSnapshot(
    string? userName,
    bool isDeleted,
    Peer? peer = null) : ISnapshot
{
    public bool IsDeleted { get; } = isDeleted;

    public string? UserName { get; } = userName;

    public Peer? Peer { get; } = peer;
}
