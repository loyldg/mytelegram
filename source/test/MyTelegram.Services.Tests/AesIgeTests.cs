using System.Runtime.InteropServices;
using System.Security.Cryptography;
using MyTelegram.Abstractions;

namespace MyTelegram.Services.Tests;

public class AesIgeTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(32)]
    [InlineData(1024)]
    [InlineData(65536 + 48)]
    public void Transform_Should_Match_Reference_Implementation(int length)
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var iv = RandomNumberGenerator.GetBytes(32);
        var plain = RandomNumberGenerator.GetBytes(length);

        var expectedCipher = ReferenceIge(plain, key, iv, true);

        var cipher = new byte[length];
        AesIge.Transform(plain, cipher, key, iv, true);
        Assert.Equal(expectedCipher, cipher);

        var softwareCipher = new byte[length];
        AesIge.TransformSoftware(plain, softwareCipher, key, iv, true);
        Assert.Equal(expectedCipher, softwareCipher);

        var expectedPlain = ReferenceIge(cipher, key, iv, false);
        Assert.Equal(plain, expectedPlain);

        var decrypted = new byte[length];
        AesIge.Transform(cipher, decrypted, key, iv, false);
        Assert.Equal(plain, decrypted);

        var softwareDecrypted = new byte[length];
        AesIge.TransformSoftware(cipher, softwareDecrypted, key, iv, false);
        Assert.Equal(plain, softwareDecrypted);
    }

    [Fact]
    public void Transform_Should_Support_In_Place_Buffers()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var iv = RandomNumberGenerator.GetBytes(32);
        var plain = RandomNumberGenerator.GetBytes(4096);
        var expected = ReferenceIge(plain, key, iv, true);

        var buffer = plain.ToArray();
        AesIge.Transform(buffer, buffer, key, iv, true);
        Assert.Equal(expected, buffer);

        AesIge.Transform(buffer, buffer, key, iv, false);
        Assert.Equal(plain, buffer);
    }

    [Fact]
    public void Core_Helper_Should_Use_The_Same_Iv_For_Both_Directions()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var iv = RandomNumberGenerator.GetBytes(32);
        var plain = RandomNumberGenerator.GetBytes(512);
        var expectedCipher = ReferenceIge(plain, key, iv, true);

        // Core: the same (c_0 | m_0) iv for both directions
        var core = new MyTelegram.Core.AesHelper();
        var coreCipher = new byte[plain.Length];
        core.EncryptIge(plain, key, iv, coreCipher);
        Assert.Equal(expectedCipher, coreCipher);
        var corePlain = new byte[plain.Length];
        core.DecryptIge(coreCipher, key, iv, corePlain);
        Assert.Equal(plain, corePlain);
    }

    /// <summary>
    /// The previous MyTelegram.Core implementation (one ECB transform call per block).
    /// </summary>
    private static byte[] ReferenceIge(byte[] source, byte[] key, byte[] iv, bool encrypt)
    {
        var destination = new byte[source.Length];
        using var aes = Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.Zeros;
        using var cryptor = encrypt ? aes.CreateEncryptor(key, null) : aes.CreateDecryptor(key, null);
        Span<byte> ivBytes = stackalloc byte[32];
        iv.CopyTo(ivBytes);
        var inputSpan = MemoryMarshal.Cast<byte, long>(source);
        var outputSpan = MemoryMarshal.Cast<byte, long>(destination.AsSpan());
        var prev = MemoryMarshal.Cast<byte, long>(ivBytes);
        if (!encrypt)
        {
            (prev[2], prev[0]) = (prev[0], prev[2]);
            (prev[3], prev[1]) = (prev[1], prev[3]);
        }

        for (int i = 0, count = source.Length / 8; i < count;)
        {
            outputSpan[i] = inputSpan[i] ^ prev[0];
            outputSpan[i + 1] = inputSpan[i + 1] ^ prev[1];
            cryptor.TransformBlock(destination, i * 8, 16, destination, i * 8);
            prev[0] = outputSpan[i] ^= prev[2];
            prev[1] = outputSpan[i + 1] ^= prev[3];
            prev[2] = inputSpan[i++];
            prev[3] = inputSpan[i++];
        }

        return destination;
    }
}
