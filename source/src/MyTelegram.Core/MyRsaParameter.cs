using System.Numerics;

namespace MyTelegram.Core;

public class MyRsaParameter
{
    public BigInteger Modulus { get; set; }
    public BigInteger PrivateExponent { get; set; }
    public BigInteger PublicExponent { get; set; }

    /// <summary>
    /// Modulus length in bytes (256 for a 2048-bit key).
    /// </summary>
    public int ModulusLength { get; set; }

    // CRT parameters
    public BigInteger P { get; set; }
    public BigInteger Q { get; set; }
    public BigInteger Dp { get; set; }
    public BigInteger Dq { get; set; }
    public BigInteger InverseQ { get; set; }
}
