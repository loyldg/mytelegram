namespace MyTelegram;

public static class MessageContentUrlHelper
{
    public static bool HasUrl(MessageType messageType, IMessageMedia? media, IEnumerable<IMessageEntity>? entities)
    {
        if (messageType == MessageType.Url || media is TMessageMediaWebPage)
        {
            return true;
        }

        if (entities == null)
        {
            return false;
        }

        foreach (var entity in entities)
        {
            if (entity is TMessageEntityUrl or TMessageEntityTextUrl or TMessageEntityEmail)
            {
                return true;
            }
        }

        return false;
    }
}
