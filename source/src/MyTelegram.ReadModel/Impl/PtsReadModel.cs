namespace MyTelegram.ReadModel.Impl;

/// <summary>
/// Legacy read-only projection kept solely so <c>IdFloorProvider</c> can read existing PTS/QTS floors
/// when migrating counters and update boxes from older databases.
/// </summary>
public class PtsReadModel : ReadModelBase, IPtsReadModel
{
    public virtual int Date { get; private set; }
    public virtual string Id { get; private set; } = null!;
    public virtual long PeerId { get; private set; }
    public virtual int Pts { get; private set; }
    public virtual int Qts { get; private set; }
    public virtual int UnreadCount { get; private set; }
    public virtual long? Version { get; set; }

    public virtual int MaxMessageId { get; set; }
}