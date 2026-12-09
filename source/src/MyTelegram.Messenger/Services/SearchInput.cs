namespace MyTelegram.Messenger.Services;

public class SearchInput : GetPagedListInput
{
    public MessageType MessageType { get; set; }
    public long OwnerPeerId { get; set; }
    public Peer Peer { get; set; } = default!;
    public string Q { get; set; } = default!;
    public long SelfUserId { get; set; }
    public List<long>? Tokens { get; set; }
    public int? TopMsgId { get; set; }
    public int ChannelHistoryMinId { get; set; }
    public long FromPeerId { get; set; }
    public MessageSearchFilterType SearchFilter { get; set; }
}