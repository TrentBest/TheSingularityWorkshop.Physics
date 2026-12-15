namespace TheSingularityWorkshop.Physics.Numerics;

/// <summary>
/// SquirrelNoise5: Squirrel Eiserloh's 32-bit, random-access noise hash (version 5).
/// </summary>
/// <remarks>
/// This is a separately versioned algorithm from <see cref="Squirrel3"/>. The signed
/// 32-bit position is reinterpreted as its two's-complement bit pattern; arithmetic
/// wraps modulo 2^32. This is deterministic noise, not cryptographic randomness.
/// Algorithm attribution: Squirrel Eiserloh, SquirrelNoise5.hpp, CC BY 3.0 US.
/// https://gist.github.com/kevinmoran/0198d8e9de0da7057abe8b8b34d50f86
/// </remarks>
public static class SquirrelNoise5
{
    private const uint BitNoise1 = 0xD2A80A3Fu;
    private const uint BitNoise2 = 0xA884F197u;
    private const uint BitNoise3 = 0x6C736F4Bu;
    private const uint BitNoise4 = 0xB79F3ABBu;
    private const uint BitNoise5 = 0x1B56C4F5u;

    /// <summary>
    /// Hashes a signed 32-bit position and unsigned seed into a deterministic 32-bit value.
    /// All 32 position bits participate, including the sign bit.
    /// </summary>
    public static uint Hash(int position, uint seed)
    {
        unchecked
        {
            var mangledBits = (uint)position;
            mangledBits *= BitNoise1;
            mangledBits += seed;
            mangledBits ^= mangledBits >> 9;
            mangledBits += BitNoise2;
            mangledBits ^= mangledBits >> 11;
            mangledBits *= BitNoise3;
            mangledBits ^= mangledBits >> 13;
            mangledBits += BitNoise4;
            mangledBits ^= mangledBits >> 15;
            mangledBits *= BitNoise5;
            mangledBits ^= mangledBits >> 17;
            return mangledBits;
        }
    }

    /// <summary>Maps the hash to [0, 1) using all 32 output bits as source precision.</summary>
    public static double UnitDouble(int position, uint seed) =>
        Hash(position, seed) * (1.0 / 4294967296.0);
}
