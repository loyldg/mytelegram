namespace MyTelegram.Converters.TLObjects.LatestLayer;

internal sealed class ChannelConverter(IObjectMapper objectMapper) : IChannelConverter, ITransientDependency
{
    
    public int Layer => Layers.LayerLatest;

    public TChannel ToChannel(IChannelReadModel channelReadModel)
    {
        return objectMapper.Map<IChannelReadModel, TChannel>(channelReadModel);
    }
}