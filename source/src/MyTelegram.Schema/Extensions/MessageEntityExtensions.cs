namespace MyTelegram.Schema.Extensions;

public static class MessageEntityExtensions
{
    public static IList<IMessageEntity>? ToCodeMessageEntityEntities(this string text, string command)
    {
        var entity = text.ToCodeMessageEntity(command);
        if (entity != null)
        {
            return [entity];
        }

        return null;
    }

    public static IList<IMessageEntity>? AddCodeMessageEntity(this IList<IMessageEntity>? entities,
        string text, string code)
    {
        return entities.AddMessageEntity(text.ToCodeMessageEntity(code));
    }

    public static IList<IMessageEntity>? AddBoldMessageEntity(this IList<IMessageEntity>? entities,
        string text, string boldText)
    {
        return entities.AddMessageEntity(text.ToBoldMessageEntity(boldText));
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="entities"></param>
    /// <param name="text"></param>
    /// <param name="mentionName">Name, without @</param>
    /// <returns></returns>
    public static IList<IMessageEntity>? AddMentionMessageEntity(this IList<IMessageEntity>? entities,
        string text, string mentionName)
    {
        return entities.AddMessageEntity(text.ToMentionMessageEntity(mentionName));
    }

    public static IList<IMessageEntity>? AddTextUrlMessageEntity(this IList<IMessageEntity>? entities,
        string text, string textForUrl, string? url = null)
    {
        return entities.AddMessageEntity(text.ToTextUrlMessageEntity(textForUrl, url ?? textForUrl));
    }

    public static IList<IMessageEntity>? AddUrlMessageEntity(this IList<IMessageEntity>? entities,
        string text, string url)
    {
        return entities.AddMessageEntity(text.ToUrlMessageEntity(url));
    }

    public static IList<IMessageEntity>? AddBotCommandMessageEntity(this IList<IMessageEntity>? entities,
        string text, string botCommand)
    {
        return entities.AddMessageEntity(text.ToBotCommandMessageEntity(botCommand));
    }

    public static IList<IMessageEntity>? AddMessageEntity(this IList<IMessageEntity>? entities, IMessageEntity? messageEntity)
    {
        if (messageEntity != null)
        {
            if (entities == null)
            {
                return [messageEntity];
            }

            entities.Add(messageEntity);
            entities = entities.OrderBy(p => p.Offset).ToList();
        }

        return entities;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="text"></param>
    /// <param name="mentionName">Name, without @</param>
    /// <returns></returns>
    public static IList<IMessageEntity>? ToMentionMessageEntities(this string text, string mentionName)
    {
        var entity = ToMentionMessageEntity(text, mentionName);
        if (entity != null)
        {
            return [entity];
        }

        return null;
    }

    public static IList<IMessageEntity>? ToBoldMessageEntities(this string text, string boldText)
    {
        var entity = ToBoldMessageEntity(text, boldText);
        if (entity != null)
        {
            return [entity];
        }

        return null;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="text"></param>
    /// <param name="mentionName">Name, without @</param>
    /// <returns></returns>
    public static IMessageEntity? ToMentionMessageEntity(this string text, string mentionName)
    {
        var offset = text.IndexOf(mentionName, StringComparison.OrdinalIgnoreCase);
        if (offset != -1)
        {
            return new TMessageEntityMention()
            {
                Offset = offset - 1,
                Length = mentionName.Length + 1
            };
        }

        return null;
    }

    //public static IMessageEntity? ToMessageEntityMentionName(this string text, string mentionName)
    //{
    //    var offset = text.IndexOf(mentionName, StringComparison.OrdinalIgnoreCase);
    //    if (offset != -1)
    //    {
    //        return new TMessageEntityMentionName()
    //        {
    //            Offset = offset,
    //            Length = mentionName.Length
    //        };
    //    }

    //    return null;
    //}

    public static IMessageEntity? ToTextUrlMessageEntity(this string text, string textForUrl, string? url = null)
    {
        var offset = text.IndexOf(textForUrl, StringComparison.OrdinalIgnoreCase);
        if (offset != -1)
        {
            url ??= textForUrl;
            return new TMessageEntityTextUrl
            {
                Offset = offset,
                Length = url.Length,
                Url = url
            };
        }

        return null;
    }

    public static IMessageEntity? ToCodeMessageEntity(this string text, string code)
    {
        var offset = text.IndexOf(code, StringComparison.OrdinalIgnoreCase);
        if (offset != -1)
        {
            return new TMessageEntityCode
            {
                Offset = offset,
                Length = code.Length
            };
        }

        return null;
    }


    public static IList<IMessageEntity>? ToBotCommandMessageEntities(this string text, string command)
    {
        var entity = text.ToBotCommandMessageEntity(command);
        if (entity != null)
        {
            return [entity];
        }

        return null;
    }

    public static IMessageEntity? ToBotCommandMessageEntity(this string text, string command)
    {
        var offset = text.IndexOf(command, StringComparison.OrdinalIgnoreCase);
        if (offset != -1)
        {
            return new TMessageEntityBotCommand
            {
                Offset = offset,
                Length = command.Length
            };
        }

        return null;
    }

    public static IMessageEntity? ToBoldMessageEntity(this string text, string boldText)
    {
        var offset = text.IndexOf(boldText, StringComparison.OrdinalIgnoreCase);
        if (offset != -1)
        {
            return new TMessageEntityBold
            {
                Offset = offset,
                Length = boldText.Length
            };
        }

        return null;
    }

    public static IMessageEntity? ToUrlMessageEntity(this string text, string url)
    {
        var offset = text.IndexOf(url, StringComparison.OrdinalIgnoreCase);
        if (offset != -1)
        {
            return new TMessageEntityUrl()
            {
                Offset = offset,
                Length = url.Length,
            };
        }

        return null;
    }
}