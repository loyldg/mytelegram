namespace MyTelegram.Converters.TLObjects.Interfaces;

public interface IMessageServiceConverter : ILayeredConverter
{
    TMessageService ToMessage(MessageItem messageItem);
    TMessageService ToMessage(IMessageReadModel messageReadModel);
}