namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IMessageConverter : ILayeredConverter
{
    TMessage ToMessage(IMessageReadModel messageReadModel);
    TMessage ToMessage(MessageItem messageItem);
}