namespace MyTelegram.Converters.Mappers.LatestLayer;

internal sealed class DialogMapper
    : IObjectMapper<IDialogReadModel, TDialog>,
        ILayeredMapper,
        ITransientDependency
{
    public int Layer => Layers.LayerLatest;
    

    public TDialog Map(IDialogReadModel source)
    {
        return Map(source, new TDialog());
    }

    public TDialog Map(
        IDialogReadModel source,
        TDialog destination
    )
    {
        destination.Pts = source.Pts;
        destination.TopMessage = source.TopMessage;
        destination.Pinned = source.Pinned;
        destination.UnreadCount = source.UnreadCount;
        destination.ReadInboxMaxId = source.ReadInboxMaxId;
        destination.ReadOutboxMaxId = source.ReadOutboxMaxId;
        destination.Peer = new Peer(source.ToPeerType, source.ToPeerId).ToPeer();
       
        if (source.NotifySettings != null)
        {
            destination.NotifySettings = new TPeerNotifySettings
            {
                AndroidSound = new TNotificationSoundDefault(),
                IosSound = new TNotificationSoundDefault(),
                MuteUntil = source.NotifySettings.MuteUntil,
                OtherSound = new TNotificationSoundDefault(),
                ShowPreviews = source.NotifySettings.ShowPreviews,
                Silent = source.NotifySettings.Silent
            };
        }
        else
        {
            destination.NotifySettings = new TPeerNotifySettings();
        }

        destination.UnreadMentionsCount = source.UnreadMentionsCount;
        destination.FolderId = source.FolderId;

        return destination;
    }
}