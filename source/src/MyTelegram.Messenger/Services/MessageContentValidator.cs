namespace MyTelegram.Messenger.Services;

/// <summary>
/// Validates the text and the entities of the messages sent by clients.
/// Entity offsets and lengths are counted in UTF-16 code units, the same unit as string.Length.
/// https://core.telegram.org/api/entities#entity-length
/// </summary>
public static class MessageContentValidator
{
    public static void ValidateMessage(string? message, TVector<IMessageEntity>? entities, bool allowEmpty = false)
    {
        if (string.IsNullOrEmpty(message))
        {
            if (!allowEmpty)
            {
                RpcErrors.RpcErrors400.MessageEmpty.ThrowRpcError();
            }
        }
        else if (message.Length > MyTelegramConsts.MessageLengthMax)
        {
            RpcErrors.RpcErrors400.MessageTooLong.ThrowRpcError();
        }

        ValidateEntities(message, entities);
    }

    public static void ValidateCaption(string? caption, TVector<IMessageEntity>? entities, bool isPremium = false)
    {
        var maxLength = isPremium ? MyTelegramConsts.CaptionLengthMaxPremium : MyTelegramConsts.CaptionLengthMaxDefault;
        if (caption?.Length > maxLength)
        {
            RpcErrors.RpcErrors400.MediaCaptionTooLong.ThrowRpcError();
        }

        ValidateEntities(caption, entities);
    }

    public static void ValidateEntities(string? message, IList<IMessageEntity>? entities)
    {
        if (entities == null || entities.Count == 0)
        {
            return;
        }

        if (entities.Count > MyTelegramConsts.MessageEntitiesMax)
        {
            RpcErrors.RpcErrors400.EntitiesTooLong.ThrowRpcError();
        }

        var messageLength = message?.Length ?? 0;
        foreach (var entity in entities)
        {
            if (!IsInBounds(entity, messageLength))
            {
                RpcErrors.RpcErrors400.EntityBoundsInvalid.ThrowRpcError();
            }
        }
    }

    public static bool IsInBounds(IMessageEntity entity, int messageLength)
    {
        return entity.Offset >= 0 && entity.Length > 0 && (long)entity.Offset + entity.Length <= messageLength;
    }
}
