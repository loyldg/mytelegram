namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IChannelConverter : ILayeredConverter
{
    TChannel ToChannel(IChannelReadModel channelReadModel);
}