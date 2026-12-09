using MyTelegram.Schema;
using MyTelegram.Schema.Serializer;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Numerics;
using System.Security.Cryptography;

namespace MyTelegram.Core;

public class MyRsaHelper : IMyRsaHelper, ISingletonDependency
{
    // https://stackoverflow.com/questions/15702718/public-key-encryption-with-rsacryptoserviceprovider
    private readonly ConcurrentDictionary<string, MyRsaParameter> _parameters = new(StringComparer.Ordinal);
    private readonly BytesSerializer _bytesSerializer = new();

    /// <summary>
    /// Raw RSA private key operation (no padding), as required by MTProto RSA_PAD.
    /// The result is always left-padded to the modulus length (256 bytes for a 2048-bit key).
    /// </summary>
    public byte[] Decrypt(ReadOnlySpan<byte> encryptedSpan,
        string privateKey)
    {
        var parameter = InitIfNeeded(privateKey);
        if (encryptedSpan.Length > parameter.ModulusLength)
        {
            throw new ArgumentException($"RSA encrypted data is too long: {encryptedSpan.Length}");
        }

        var c = new BigInteger(encryptedSpan, true, true);
        // https://core.telegram.org/mtproto/auth_key: the value must be smaller than the RSA modulus
        if (c >= parameter.Modulus)
        {
            throw new ArgumentException("RSA encrypted data is not smaller than the modulus");
        }

        var m = PrivateOperation(c, parameter);
        var result = new byte[parameter.ModulusLength];
        if (!m.TryWriteBytes(result.AsSpan(parameter.ModulusLength - m.GetByteCount(true)), out _, true, true))
        {
            throw new InvalidOperationException("RSA result is longer than the modulus");
        }

        return result;
    }

    public long GetFingerprintFromPrivateKey(string privateKeyWithFormat)
    {
        using var rsa = RSA.Create();
        rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKeyWithFormat.RemoveRsaKeyFormat()), out _);
        var p = rsa.ExportParameters(false);
        return GetFingerprint(p);
    }

    private MyRsaParameter InitIfNeeded(string privateKey)
    {
        return _parameters.GetOrAdd(privateKey, static key =>
        {
            using var rsa = RSA.Create();
            rsa.ImportPkcs8PrivateKey(Convert.FromBase64String(key.RemoveRsaKeyFormat()), out _);
            var p = rsa.ExportParameters(true);
            return new MyRsaParameter
            {
                Modulus = new BigInteger(p.Modulus, true, true),
                PrivateExponent = new BigInteger(p.D, true, true),
                PublicExponent = new BigInteger(p.Exponent, true, true),
                ModulusLength = p.Modulus!.Length,
                P = new BigInteger(p.P, true, true),
                Q = new BigInteger(p.Q, true, true),
                Dp = new BigInteger(p.DP, true, true),
                Dq = new BigInteger(p.DQ, true, true),
                InverseQ = new BigInteger(p.InverseQ, true, true)
            };
        });
    }

    /// <summary>
    /// m = c^d mod n using CRT (about 3-4 times faster than a single ModPow) and RSA blinding
    /// (BigInteger.ModPow is not constant time; blinding prevents timing attacks on the private key).
    /// </summary>
    private static BigInteger PrivateOperation(BigInteger c,
        MyRsaParameter key)
    {
        var n = key.Modulus;
        BigInteger r;
        BigInteger rInverse;
        do
        {
            r = RandomBelow(n);
        } while (r <= 1 || !TryModInverse(r, n, out rInverse));

        var blinded = c * BigInteger.ModPow(r, key.PublicExponent, n) % n;

        BigInteger m;
        if (key.P.IsZero || key.Q.IsZero)
        {
            m = BigInteger.ModPow(blinded, key.PrivateExponent, n);
        }
        else
        {
            var m1 = BigInteger.ModPow(blinded % key.P, key.Dp, key.P);
            var m2 = BigInteger.ModPow(blinded % key.Q, key.Dq, key.Q);
            var h = key.InverseQ * (m1 - m2) % key.P;
            if (h.Sign < 0)
            {
                h += key.P;
            }

            m = m2 + h * key.Q;
        }

        return m * rInverse % n;
    }

    private static BigInteger RandomBelow(BigInteger n)
    {
        var bytes = RandomNumberGenerator.GetBytes(n.GetByteCount(true) + 8);
        return new BigInteger(bytes, true, true) % n;
    }

    private static bool TryModInverse(BigInteger value,
        BigInteger modulus,
        out BigInteger inverse)
    {
        // Extended Euclidean algorithm
        BigInteger t = 0, newT = 1;
        BigInteger r = modulus, newR = value;
        while (!newR.IsZero)
        {
            var quotient = r / newR;
            (t, newT) = (newT, t - quotient * newT);
            (r, newR) = (newR, r - quotient * newR);
        }

        if (r != BigInteger.One)
        {
            inverse = BigInteger.Zero;
            return false;
        }

        if (t.Sign < 0)
        {
            t += modulus;
        }

        inverse = t;
        return true;
    }

    private long GetFingerprint(RSAParameters rsaParameters)
    {
        using var writer = new ArrayPoolBufferWriter<byte>();

        _bytesSerializer.Serialize(rsaParameters.Modulus!, writer);
        _bytesSerializer.Serialize(rsaParameters.Exponent!, writer);

        Span<byte> hash = stackalloc byte[20];
        SHA1.TryHashData(writer.WrittenSpan, hash, out _);

        return BinaryPrimitives.ReadInt64LittleEndian(hash.Slice(12, 8));
    }
}
