using System.Diagnostics.CodeAnalysis;

namespace MyTelegram.Converters.Mappers.LatestLayer;

internal sealed class MessageMapper
    : IObjectMapper<IMessageReadModel, TMessage>,
        IObjectMapper<MessageItem, TMessage>,
        ILayeredMapper,
        ITransientDependency
{
    public int Layer => Layers.LayerLatest;
    

    public TMessage Map(IMessageReadModel source)
    {
        return Map(source, new TMessage());
    }

    public TMessage Map(
        IMessageReadModel source,
        TMessage destination
    )
    {
        destination.Out = source.Out;
        destination.Silent = source.Silent;
        destination.Post = source.Post;
        destination.EditHide = source.EditHide;
        destination.Pinned = source.Pinned;
        destination.InvertMedia = source.InvertMedia;
        destination.Id = source.MessageId;
        destination.PeerId = new Peer(source.ToPeerType, source.ToPeerId).ToPeer();
        destination.ReplyTo = source.ReplyTo.ToMessageReplyHeader();
        destination.Date = source.Date;
        destination.Message = source.Message;
        destination.Media = source.Media2 ?? source.Media.ToTObject<IMessageMedia>();
        destination.Entities = source.Entities2 ?? source.Entities.ToTObject<TVector<IMessageEntity>>();
        destination.Views = source.Views;
        destination.Forwards = source.Views.HasValue ? 0 : null;
        destination.EditDate = source.EditDate;
        destination.PostAuthor = source.PostAuthor;
        destination.GroupedId = source.GroupedId;
        if (destination.GroupedId == 0)
        {
            destination.GroupedId = null;
        }

        if (destination.QuickReplyShortcutId != null)
        {
            destination.Date = 0;
        }

        return destination;
    }

    [return: NotNullIfNotNull("source")]
    public TMessage? Map(MessageItem source)
    {
        return Map(source, new TMessage());
    }

    [return: NotNullIfNotNull("source")]
    public TMessage? Map(MessageItem source, TMessage destination)
    {
        destination.Out = source.IsOut;
        destination.Silent = source.Silent;
        destination.Post = source.Post;
        destination.EditHide = source.EditHide;
        destination.Pinned = source.Pinned;
        destination.InvertMedia = source.InvertMedia;
        destination.Id = source.MessageId;
        destination.PeerId = source.ToPeer.ToPeer();
        destination.ReplyTo = source.InputReplyTo.ToMessageReplyHeader();
        destination.Date = source.Date;
        destination.Message = source.Message;
        destination.Media = source.Media;
        destination.ReplyMarkup = source.ReplyMarkup;
        destination.Entities = source.Entities;
        destination.Views = source.Views;
        destination.Forwards = source.Views.HasValue ? 0 : null;
        destination.EditDate = source.EditDate;
        destination.PostAuthor = source.PostAuthor;
        destination.GroupedId = source.GroupId;
        if (destination.GroupedId == 0)
        {
            destination.GroupedId = null;
        }

        return destination;
    }
}