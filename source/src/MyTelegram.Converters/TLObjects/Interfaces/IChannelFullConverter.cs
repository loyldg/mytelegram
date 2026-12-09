namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IChannelFullConverter : ILayeredConverter
{
    TChannelFull ToChannelFull(IChannelFullReadModel channelFullReadModel);
}