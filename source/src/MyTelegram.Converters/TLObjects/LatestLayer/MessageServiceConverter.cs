namespace MyTelegram.Converters.TLObjects.LatestLayer;

internal sealed class MessageServiceConverter(IObjectMapper objectMapper)
    : IMessageServiceConverter, ITransientDependency
{
    
    public int Layer => Layers.LayerLatest;

    public TMessageService ToMessage(MessageItem messageItem)
    {
        return objectMapper.Map<MessageItem, TMessageService>(messageItem);
    }

    public TMessageService ToMessage(IMessageReadModel messageReadModel)
    {
        return objectMapper.Map<IMessageReadModel, TMessageService>(messageReadModel);
    }
}