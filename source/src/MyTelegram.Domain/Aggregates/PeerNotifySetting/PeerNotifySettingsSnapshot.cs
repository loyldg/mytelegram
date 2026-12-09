namespace MyTelegram.Domain.Aggregates.PeerNotifySetting;

public class PeerNotifySettingsSnapshot(
    MyTelegram.PeerNotifySettings peerNotifySettings,
    IPeerNotifySettings? peerNotifySettings2 = null) : ISnapshot
{
    public MyTelegram.PeerNotifySettings PeerNotifySettings { get; } = peerNotifySettings;
    public IPeerNotifySettings? PeerNotifySettings2 { get; } = peerNotifySettings2;
}
