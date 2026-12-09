namespace MyTelegram.Schema.Serializer;

/// <summary>
/// If L(bytes length) &lt;= 253, the serialization contains one byte with the value of L, then L bytes of the string followed by 0 to 3
/// characters containing 0, such that the overall length of the value be divisible by 4, whereupon all of this is interpreted
/// as a sequence of int(L/4)+1 32-bit numbers.
/// If L &gt;= 254, the serialization contains byte 254, followed by 3 bytes with the string length L, followed by L bytes of
/// the string, further followed by 0 to 3 null padding bytes.
/// <seealso href="https://core.telegram.org/mtproto/serialize">https://core.telegram.org/mtproto/serialize</seealso>
/// </summary>
public class BytesSerializer : ISerializer<byte[]>
{
    public void Serialize(byte[] value,
        IBufferWriter<byte> writer)
    {
        int padding;
        if (value.Length < 254)
        {
            padding = (value.Length + 1) % 4;
            writer.Write((byte)value.Length);
            writer.WriteRawBytes(value);
        }
        else
        {
            padding = value.Length % 4;
            writer.Write((byte)254);
            writer.Write((byte)value.Length);
            writer.Write((byte)(value.Length >> 8));
            writer.Write((byte)(value.Length >> 16));
            writer.WriteRawBytes(value);
        }

        if (padding != 0)
        {
            padding = 4 - padding;
        }

        for (var i = 0; i < padding; i++)
        {
            writer.Write((byte)0);
        }
    }

    public void Serialize(ReadOnlyMemory<byte> value, IBufferWriter<byte> writer)
    {
        Serialize(value.Span, writer);
    }

    public int Serialize(ReadOnlySpan<byte> value, Span<byte> dest)
    {
        int padding;
        int offset;
        if (value.Length < 254)
        {
            padding = (value.Length + 1) % 4;
            dest[0] = (byte)value.Length;
            value.CopyTo(dest[1..]);
            offset = 1 + value.Length;
        }
        else
        {
            padding = value.Length % 4;
            dest[0] = 254;
            dest[1] = (byte)value.Length;
            dest[2] = (byte)(value.Length >> 8);
            dest[3] = (byte)(value.Length >> 16);
            value.CopyTo(dest[4..]);

            offset = 4 + value.Length;
        }

        if (padding != 0)
        {
            padding = 4 - padding;
        }

        for (var i = 0; i < padding; i++)
        {
            dest[offset + i] = 0;
        }

        return offset + padding;
    }

    public void Serialize(ReadOnlySpan<byte> value,
        IBufferWriter<byte> writer)
    {
        int padding;
        if (value.Length < 254)
        {
            padding = (value.Length + 1) % 4;
            writer.Write((byte)value.Length);
            writer.WriteRawBytes(value);
        }
        else
        {
            padding = value.Length % 4;
            writer.Write((byte)254);
            writer.Write((byte)value.Length);
            writer.Write((byte)(value.Length >> 8));
            writer.Write((byte)(value.Length >> 16));
            writer.WriteRawBytes(value);
        }

        if (padding != 0)
        {
            padding = 4 - padding;
        }

        for (var i = 0; i < padding; i++)
        {
            writer.Write((byte)0);
        }
    }

    public (int startIndex, int count) ReadCount(ref ReadOnlyMemory<byte> buffer)
    {
        if (buffer.IsEmpty)
        {
            throw new InvalidDataException("Unexpected end of buffer while reading TL bytes length.");
        }

        var firstByte = buffer.Span[0];
        if (firstByte == 255)
        {
            throw new InvalidDataException("Invalid TL bytes length prefix 255.");
        }

        buffer = buffer[1..];
        int startIndex;
        int length;
        int padding;

        if (firstByte == 254)
        {
            if (buffer.Length < 3)
            {
                throw new InvalidDataException("Unexpected end of buffer while reading extended TL bytes length.");
            }

            startIndex = 4;
            var lengthBytes = buffer.Span.Slice(0, 3);
            length = lengthBytes[0] | (lengthBytes[1] << 8) | (lengthBytes[2] << 16);
            padding = length % 4;
            buffer = buffer[3..];
        }
        else
        {
            startIndex = 1;
            length = firstByte;
            padding = (length + 1) % 4;
        }

        var paddingBytes = padding > 0 ? 4 - padding : 0;
        if (buffer.Length < length + paddingBytes)
        {
            throw new InvalidDataException($"Invalid TL bytes length {length}, remaining bytes {buffer.Length}.");
        }

        buffer = buffer[(length + paddingBytes)..];
        return (startIndex, length);
    }

    public byte[] Deserialize(ref ReadOnlyMemory<byte> buffer)
    {
        return DeserializeMemory(ref buffer).ToArray();
    }

    public ReadOnlyMemory<byte> DeserializeMemory(ref ReadOnlyMemory<byte> buffer)
    {
        if (buffer.IsEmpty)
        {
            throw new InvalidDataException("Unexpected end of buffer while reading TL bytes.");
        }

        var firstByte = buffer.Span[0];
        if (firstByte == 255)
        {
            throw new InvalidDataException("Invalid TL bytes length prefix 255.");
        }

        buffer = buffer[1..];
        int length;
        int padding;

        if (firstByte == 254)
        {
            if (buffer.Length < 3)
            {
                throw new InvalidDataException("Unexpected end of buffer while reading extended TL bytes length.");
            }

            var lengthBytes = buffer.Slice(0, 3).Span;
            length = lengthBytes[0] | (lengthBytes[1] << 8) | (lengthBytes[2] << 16);
            padding = length % 4;
            buffer = buffer[3..];
        }
        else
        {
            length = firstByte;
            padding = (length + 1) % 4;
        }

        var paddingBytes = padding > 0 ? 4 - padding : 0;
        if (buffer.Length < length + paddingBytes)
        {
            throw new InvalidDataException($"Invalid TL bytes length {length}, remaining bytes {buffer.Length}.");
        }

        var memory = buffer[..length];
        buffer = buffer[(length + paddingBytes)..];

        return memory;
    }
}

public class ReadOnlyMemorySerializer : ISerializer<ReadOnlyMemory<byte>>
{
    private static readonly BytesSerializer BytesSerializer = new();
    public void Serialize(ReadOnlyMemory<byte> value, IBufferWriter<byte> writer)
    {
        BytesSerializer.Serialize(value, writer);
    }

    public ReadOnlyMemory<byte> Deserialize(ref ReadOnlyMemory<byte> buffer)
    {
        return BytesSerializer.Deserialize(ref buffer);
    }
}