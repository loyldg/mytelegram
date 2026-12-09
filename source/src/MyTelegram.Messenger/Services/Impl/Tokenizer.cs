using System.Buffers;
using System.Buffers.Binary;
using System.IO.Hashing;
using System.Text;

namespace MyTelegram.Messenger.Services.Impl;

public class Tokenizer(IOptionsMonitor<MyTelegramMessengerServerOptions> options) : ITokenizer, ITransientDependency
{
    private KeyConfig? _keyConfig;
    private byte[] _indexEncryptionKey = [];

    public List<long>? BuildSearchTokens(string? message)
    {
        var encryptionConfig = options.CurrentValue.EncryptionConfig;
        if (!encryptionConfig.Enabled || encryptionConfig.IndexKeys.Count == 0)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            return null;
        }

        var currentKeyConfig = encryptionConfig.IndexKeys[0];
        if (!ReferenceEquals(_keyConfig, currentKeyConfig) || _indexEncryptionKey.Length == 0)
        {
            _keyConfig = currentKeyConfig;
            _indexEncryptionKey = Encoding.UTF8.GetBytes(currentKeyConfig.Key);
        }

        var maxLength = Encoding.UTF8.GetMaxByteCount(message.Length);
        var tempBytes = ArrayPool<byte>.Shared.Rent(maxLength);
        HashSet<long> tokens;
        try
        {
            var span = tempBytes.AsSpan();
            var count = Encoding.UTF8.GetBytes(message, span);
            tokens = BuildSearchTokens(_indexEncryptionKey, span[..count]);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(tempBytes);
        }

        return tokens.Count == 0 ? null : [.. tokens];
    }

    public HashSet<long> BuildSearchTokens(ReadOnlySpan<byte> key, ReadOnlySpan<byte> utf8Message)
    {
        var tokens = new HashSet<long>();
        if (utf8Message.IsEmpty || key.Length < sizeof(long))
        {
            return tokens;
        }

        var seed = BinaryPrimitives.ReadInt64LittleEndian(key);
        var text = Encoding.UTF8.GetString(utf8Message);

        var wordBuffer = new StringBuilder();
        Rune? previousCjkRune = null;

        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsLetterOrDigit(rune))
            {
                var lower = Rune.ToLowerInvariant(rune);
                if (IsCjkOrIdeograph(lower))
                {
                    FlushWordToken(wordBuffer, seed, tokens);
                    AddRuneToken(lower, seed, tokens);
                    if (previousCjkRune.HasValue)
                    {
                        AddRuneBigramToken(previousCjkRune.Value, lower, seed, tokens);
                    }

                    previousCjkRune = lower;
                }
                else
                {
                    previousCjkRune = null;
                    wordBuffer.Append(lower);
                }
            }
            else
            {
                previousCjkRune = null;
                FlushWordToken(wordBuffer, seed, tokens);
            }
        }

        FlushWordToken(wordBuffer, seed, tokens);
        return tokens;
    }

    private static bool IsCjkOrIdeograph(Rune rune)
    {
        var value = rune.Value;
        return value is
            (>= 0x4E00 and <= 0x9FFF) or     // CJK Unified Ideographs
            (>= 0x3400 and <= 0x4DBF) or     // CJK Extension A
            (>= 0xF900 and <= 0xFAFF) or     // CJK Compatibility Ideographs
            (>= 0x3040 and <= 0x30FF) or     // Hiragana & Katakana
            (>= 0xAC00 and <= 0xD7AF);       // Hangul Syllables
    }

    private static void FlushWordToken(StringBuilder wordBuffer, long seed, HashSet<long> tokens)
    {
        if (wordBuffer.Length == 0)
        {
            return;
        }

        var word = wordBuffer.ToString();
        wordBuffer.Clear();

        var maxByteCount = Encoding.UTF8.GetMaxByteCount(word.Length);
        Span<byte> buffer = maxByteCount <= 256 ? stackalloc byte[maxByteCount] : new byte[maxByteCount];
        var written = Encoding.UTF8.GetBytes(word, buffer);
        var token = XxHash64.HashToUInt64(buffer[..written], seed);
        tokens.Add(token.ToInt64());
    }

    private static void AddRuneToken(Rune rune, long seed, HashSet<long> tokens)
    {
        Span<byte> buffer = stackalloc byte[4];
        var written = rune.EncodeToUtf8(buffer);
        var token = XxHash64.HashToUInt64(buffer[..written], seed);
        tokens.Add(token.ToInt64());
    }

    private static void AddRuneBigramToken(Rune first, Rune second, long seed, HashSet<long> tokens)
    {
        Span<byte> buffer = stackalloc byte[8];
        var firstLen = first.EncodeToUtf8(buffer);
        var secondLen = second.EncodeToUtf8(buffer[firstLen..]);
        var token = XxHash64.HashToUInt64(buffer[..(firstLen + secondLen)], seed);
        tokens.Add(token.ToInt64());
    }
}
