using System.Buffers.Binary;
using MyTelegram.Schema.Serializer;

namespace MyTelegram.Schema.Extensions;

public static class SpanExtensions
{
    private static readonly BooleanSerializer BooleanSerializer = new();
    private static readonly BytesSerializer BytesSerializer = new();

    extension(ref Span<byte> span)
    {
        public void Write(byte value)
        {
            span[0] = value;
            span = span[1..];
        }

        public void WriteRawBytes(byte[] value)
        {
            value.CopyTo(span);
            span = span[value.Length..];
        }

        public void WriteRawBytes(ReadOnlySpan<byte> value)
        {
            value.CopyTo(span);
            span = span[value.Length..];
        }

        public void Write(bool value)
        {
            var count = BooleanSerializer.Serialize(value, span);
            span = span[count..];
        }

        public void Write(int value)
        {
            BinaryPrimitives.WriteInt32LittleEndian(span, value);
            const int size = sizeof(int);
            span = span[size..];
        }

        public void Write(long value)
        {
            BinaryPrimitives.WriteInt64LittleEndian(span, value);
            const int size = sizeof(long);
            span = span[size..];
        }

        public void Write(ReadOnlySpan<byte> value)
        {
            var count = BytesSerializer.Serialize(value, span);
            span = span[count..];
        }
    }
}