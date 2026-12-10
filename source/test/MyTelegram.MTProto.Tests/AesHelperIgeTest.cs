using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace MyTelegram.MTProto.Tests;

public class AesHelperIgeTest
{
    [Theory]
    [InlineData(16)]
    [InlineData(4096)]
    public void Ige_Should_Match_Previous_Implementation(int length)
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var iv = RandomNumberGenerator.GetBytes(32);
        var input = RandomNumberGenerator.GetBytes(length);
        var sut = new AesHelper();

        var encrypted = new byte[length];
        sut.EncryptIge(input, encrypted, key, iv);
        Assert.Equal(PreviousIge(input, key, iv, true), encrypted);

        var decrypted = new byte[length];
        sut.DecryptIge(input, decrypted, key, iv);
        Assert.Equal(PreviousIge(input, key, iv, false), decrypted);
    }

    /// <summary>
    /// The previous MyTelegram.MTProto implementation: the iv halves are used in the given order for both directions.
    /// </summary>
    private static byte[] PreviousIge(byte[] input, byte[] key, byte[] iv, bool encrypt)
    {
        var outputBytes = new byte[input.Length];
        using var aes = Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.Zeros;
        using var cryptor = encrypt ? aes.CreateEncryptor(key, null) : aes.CreateDecryptor(key, null);
        Span<byte> ivBytes = stackalloc byte[iv.Length];
        iv.CopyTo(ivBytes);
        var inputSpan = MemoryMarshal.Cast<byte, long>(input);
        var outputSpan = MemoryMarshal.Cast<byte, long>(outputBytes.AsSpan());
        var prev = MemoryMarshal.Cast<byte, long>(ivBytes);
        for (int i = 0, count = input.Length / 8; i < count;)
        {
            outputSpan[i] = inputSpan[i] ^ prev[0];
            outputSpan[i + 1] = inputSpan[i + 1] ^ prev[1];
            cryptor.TransformBlock(outputBytes, i * 8, 16, outputBytes, i * 8);
            prev[0] = outputSpan[i] ^= prev[2];
            prev[1] = outputSpan[i + 1] ^= prev[3];
            prev[2] = inputSpan[i++];
            prev[3] = inputSpan[i++];
        }

        return outputBytes;
    }
}
