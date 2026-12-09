namespace MyTelegram.Domain.Aggregates.PeerNotifySetting;

public class PeerNotifySettingsState :
    AggregateState<PeerNotifySettingsAggregate, PeerNotifySettingsId, PeerNotifySettingsState>,
    IApply<PeerNotifySettingsUpdatedEvent>,
    IApply<PeerNotifySettingsUpdatedEvent2>
{
    public MyTelegram.PeerNotifySettings PeerNotifySettings { get; private set; } = default!;
    public IPeerNotifySettings? PeerNotifySettings2 { get; private set; }

    public void Apply(PeerNotifySettingsUpdatedEvent aggregateEvent)
    {
        PeerNotifySettings = aggregateEvent.PeerNotifySettings;
    }

    public void LoadSnapshot(PeerNotifySettingsSnapshot snapshot)
    {
        PeerNotifySettings = snapshot.PeerNotifySettings;
        PeerNotifySettings2 = snapshot.PeerNotifySettings2;
    }

    public void Apply(PeerNotifySettingsUpdatedEvent2 aggregateEvent)
    {
        PeerNotifySettings2 = aggregateEvent.PeerNotifySettings;
    }
}
