using System.Buffers;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using X86Aes = System.Runtime.Intrinsics.X86.Aes;

namespace MyTelegram.Abstractions;

/// <summary>
/// AES-256-IGE as used by MTProto 2.0.
/// <para>
/// IGE chains every block to the previous one, so the blocks can not be processed in batches. With AES-NI the
/// block cipher runs in registers (no call into the platform crypto library per 16 bytes); without it a single
/// ECB transform is reused for all blocks.
/// </para>
/// </summary>
public static class AesIge
{
    private const int BlockSize = 16;
    private const int Rounds = 14;

    public static bool IsHardwareAccelerated => X86Aes.IsSupported && Sse2.IsSupported;

    /// <summary>
    /// Encrypts or decrypts <paramref name="source"/> into <paramref name="destination"/> (which may be the same
    /// buffer). The iv is (c_0 | m_0): its first half is xored into the input before encryption, its second half into
    /// the output; decryption uses the halves the other way round, as MTProto defines.
    /// </summary>
    public static void Transform(ReadOnlySpan<byte> source, Span<byte> destination, ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> iv, bool encrypt)
    {
        if (source.Length % BlockSize != 0)
        {
            throw new ArgumentException("Aes ige input size not divisible by 16");
        }

        if (key.Length != 32)
        {
            throw new ArgumentException("The key must be 256 bits (32 bytes).", nameof(key));
        }

        if (iv.Length < 32)
        {
            throw new ArgumentException("The iv must be 32 bytes.", nameof(iv));
        }

        if (destination.Length < source.Length)
        {
            throw new ArgumentException("The destination is too small.", nameof(destination));
        }

        if (source.Length == 0)
        {
            return;
        }

        if (source.Overlaps(destination[..source.Length]))
        {
            // The previous input block is read after the output block was written: transform into a copy
            var temp = ArrayPool<byte>.Shared.Rent(source.Length);
            try
            {
                TransformCore(source, temp.AsSpan(0, source.Length), key, iv, encrypt);
                temp.AsSpan(0, source.Length).CopyTo(destination);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(temp, clearArray: true);
            }

            return;
        }

        TransformCore(source, destination, key, iv, encrypt);
    }

    private static void TransformCore(ReadOnlySpan<byte> source, Span<byte> destination, ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> iv, bool encrypt)
    {
        if (IsHardwareAccelerated)
        {
            TransformAesNi(source, destination, key, iv, encrypt);
        }
        else
        {
            TransformSoftware(source, destination, key, iv, encrypt);
        }
    }

    /// <summary>
    /// The implementation used when AES-NI is not available, public for tests.
    /// </summary>
    public static void TransformSoftware(ReadOnlySpan<byte> source, Span<byte> destination, ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> iv, bool encrypt)
    {
        using var aes = System.Security.Cryptography.Aes.Create();
        aes.Mode = CipherMode.ECB;
        aes.Padding = PaddingMode.None;
        using var cryptor = encrypt ? aes.CreateEncryptor(key.ToArray(), null) : aes.CreateDecryptor(key.ToArray(), null);

        // x: xored into the input before the block cipher, y: xored into its output (see TransformAesNi)
        Span<byte> x = stackalloc byte[BlockSize];
        Span<byte> y = stackalloc byte[BlockSize];
        if (encrypt)
        {
            iv[..BlockSize].CopyTo(x);
            iv.Slice(BlockSize, BlockSize).CopyTo(y);
        }
        else
        {
            iv.Slice(BlockSize, BlockSize).CopyTo(x);
            iv[..BlockSize].CopyTo(y);
        }

        var block = new byte[BlockSize];
        for (var offset = 0; offset < source.Length; offset += BlockSize)
        {
            var input = source.Slice(offset, BlockSize);
            for (var i = 0; i < BlockSize; i++)
            {
                block[i] = (byte)(input[i] ^ x[i]);
            }

            cryptor.TransformBlock(block, 0, BlockSize, block, 0);
            var output = destination.Slice(offset, BlockSize);
            for (var i = 0; i < BlockSize; i++)
            {
                output[i] = (byte)(block[i] ^ y[i]);
            }

            output.CopyTo(x);
            input.CopyTo(y);
        }
    }

    private static void TransformAesNi(ReadOnlySpan<byte> source, Span<byte> destination, ReadOnlySpan<byte> key,
        ReadOnlySpan<byte> iv, bool encrypt)
    {
        Span<Vector128<byte>> roundKeys = stackalloc Vector128<byte>[Rounds + 1];
        ExpandKey(key, roundKeys);
        if (!encrypt)
        {
            ToDecryptionKeys(roundKeys);
        }

        // Encryption: c_i = E(m_i ^ c_(i-1)) ^ m_(i-1), the iv holds c_0 and m_0.
        // Decryption: m_i = D(c_i ^ m_(i-1)) ^ c_(i-1).
        // Both: output = F(input ^ x) ^ y, then x = output and y = input.
        var ivBlocks = MemoryMarshal.Cast<byte, Vector128<byte>>(iv[..32]);
        var x = encrypt ? ivBlocks[0] : ivBlocks[1];
        var y = encrypt ? ivBlocks[1] : ivBlocks[0];

        var inputBlocks = MemoryMarshal.Cast<byte, Vector128<byte>>(source);
        var outputBlocks = MemoryMarshal.Cast<byte, Vector128<byte>>(destination[..source.Length]);

        var k0 = roundKeys[0];
        var k14 = roundKeys[14];
        if (encrypt)
        {
            for (var i = 0; i < inputBlocks.Length; i++)
            {
                var input = inputBlocks[i];
                var state = Sse2.Xor(Sse2.Xor(input, x), k0);
                for (var r = 1; r < Rounds; r++)
                {
                    state = X86Aes.Encrypt(state, roundKeys[r]);
                }

                state = X86Aes.EncryptLast(state, k14);
                var output = Sse2.Xor(state, y);
                outputBlocks[i] = output;
                x = output;
                y = input;
            }
        }
        else
        {
            for (var i = 0; i < inputBlocks.Length; i++)
            {
                var input = inputBlocks[i];
                var state = Sse2.Xor(Sse2.Xor(input, x), k0);
                for (var r = 1; r < Rounds; r++)
                {
                    state = X86Aes.Decrypt(state, roundKeys[r]);
                }

                state = X86Aes.DecryptLast(state, k14);
                var output = Sse2.Xor(state, y);
                outputBlocks[i] = output;
                x = output;
                y = input;
            }
        }
    }

    private static void ExpandKey(ReadOnlySpan<byte> key, Span<Vector128<byte>> roundKeys)
    {
        var keyBlocks = MemoryMarshal.Cast<byte, Vector128<byte>>(key);
        var a = keyBlocks[0];
        var b = keyBlocks[1];
        roundKeys[0] = a;
        roundKeys[1] = b;

        a = ExpandFirst(a, X86Aes.KeygenAssist(b, 0x01)); roundKeys[2] = a;
        b = ExpandSecond(b, X86Aes.KeygenAssist(a, 0x00)); roundKeys[3] = b;
        a = ExpandFirst(a, X86Aes.KeygenAssist(b, 0x02)); roundKeys[4] = a;
        b = ExpandSecond(b, X86Aes.KeygenAssist(a, 0x00)); roundKeys[5] = b;
        a = ExpandFirst(a, X86Aes.KeygenAssist(b, 0x04)); roundKeys[6] = a;
        b = ExpandSecond(b, X86Aes.KeygenAssist(a, 0x00)); roundKeys[7] = b;
        a = ExpandFirst(a, X86Aes.KeygenAssist(b, 0x08)); roundKeys[8] = a;
        b = ExpandSecond(b, X86Aes.KeygenAssist(a, 0x00)); roundKeys[9] = b;
        a = ExpandFirst(a, X86Aes.KeygenAssist(b, 0x10)); roundKeys[10] = a;
        b = ExpandSecond(b, X86Aes.KeygenAssist(a, 0x00)); roundKeys[11] = b;
        a = ExpandFirst(a, X86Aes.KeygenAssist(b, 0x20)); roundKeys[12] = a;
        b = ExpandSecond(b, X86Aes.KeygenAssist(a, 0x00)); roundKeys[13] = b;
        a = ExpandFirst(a, X86Aes.KeygenAssist(b, 0x40)); roundKeys[14] = a;
    }

    private static Vector128<byte> ExpandFirst(Vector128<byte> key, Vector128<byte> assist)
    {
        // RotWord(SubWord(w3)) ^ rcon, broadcast to all words
        var t = Sse2.Shuffle(assist.AsInt32(), 0xFF).AsByte();
        return Sse2.Xor(PrefixXor(key), t);
    }

    private static Vector128<byte> ExpandSecond(Vector128<byte> key, Vector128<byte> assist)
    {
        // SubWord(w3) without rotation, broadcast to all words
        var t = Sse2.Shuffle(assist.AsInt32(), 0xAA).AsByte();
        return Sse2.Xor(PrefixXor(key), t);
    }

    private static Vector128<byte> PrefixXor(Vector128<byte> key)
    {
        key = Sse2.Xor(key, Sse2.ShiftLeftLogical128BitLane(key, 4));
        key = Sse2.Xor(key, Sse2.ShiftLeftLogical128BitLane(key, 4));
        return Sse2.Xor(key, Sse2.ShiftLeftLogical128BitLane(key, 4));
    }

    /// <summary>
    /// Equivalent inverse cipher: reversed round keys, InvMixColumns applied to the inner ones.
    /// </summary>
    private static void ToDecryptionKeys(Span<Vector128<byte>> roundKeys)
    {
        Span<Vector128<byte>> encryptionKeys = stackalloc Vector128<byte>[Rounds + 1];
        roundKeys.CopyTo(encryptionKeys);
        roundKeys[0] = encryptionKeys[Rounds];
        for (var r = 1; r < Rounds; r++)
        {
            roundKeys[r] = X86Aes.InverseMixColumns(encryptionKeys[Rounds - r]);
        }

        roundKeys[Rounds] = encryptionKeys[0];
    }
}
