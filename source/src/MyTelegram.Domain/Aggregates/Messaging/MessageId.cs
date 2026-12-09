namespace MyTelegram.Domain.Aggregates.Messaging;

[JsonConverter(typeof(SystemTextJsonSingleValueObjectConverter<MessageId>))]
public class MessageId(string value) : Identity<MessageId>(value)
{
    public static MessageId Create(long ownerPeerId, int messageId)
    {
        var name = $"message_{ownerPeerId}_{messageId}";

        return NewDeterministic(GuidFactories.Deterministic.Namespaces.Commands, name);
    }
}