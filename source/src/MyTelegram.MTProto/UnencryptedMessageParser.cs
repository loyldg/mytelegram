namespace MyTelegram.MTProto;

public class UnencryptedMessageParser : IUnencryptedMessageParser, ITransientDependency
{
    // auth_key_id (8) + message_id (8) + message_data_length (4) + constructor id (4)
    private const int MinLength = 8 + 8 + 4 + 4;

    public UnencryptedMessage Parse(ReadOnlyMemory<byte> data)
    {
        if (data.Length < MinLength)
        {
            throw new MtpTransportException($"Unencrypted message is too short: {data.Length}");
        }

        var span = data.Span;
        var offset = 0;
        var authKeyId = BinaryPrimitives.ReadInt64LittleEndian(span.Slice(offset, 8));
        offset += 8;
        var messageId = BinaryPrimitives.ReadInt64LittleEndian(span.Slice(offset, 8));
        offset += 8;
        var messageDataLength = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(offset, 4));
        offset += 4;
        if (messageDataLength < 4 || messageDataLength > data.Length - offset)
        {
            throw new MtpTransportException(
                $"Invalid unencrypted message_data_length: {messageDataLength}, available: {data.Length - offset}");
        }

        var messageData = data.Slice(offset, messageDataLength);
        var objectId = BinaryPrimitives.ReadUInt32LittleEndian(messageData.Span);
        return new UnencryptedMessage(authKeyId,
            string.Empty,
            string.Empty,
            ConnectionType.UnKnown,
            0,
            messageData,
            messageDataLength,
            messageId,
            objectId,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        );
    }
}
