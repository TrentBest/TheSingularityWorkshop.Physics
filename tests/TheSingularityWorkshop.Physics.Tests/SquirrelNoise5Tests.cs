using NUnit.Framework;
using TheSingularityWorkshop.Physics.Numerics;

namespace TheSingularityWorkshop.Physics.Tests.Numerics;

[TestFixture]
public sealed class SquirrelNoise5Tests
{
    // Golden vectors independently evaluated from Squirrel Eiserloh's published
    // SquirrelNoise5.hpp operation sequence (CC BY 3.0 US).
    [TestCase(0, 0u, 377036288u)]
    [TestCase(1, 0u, 3365260061u)]
    [TestCase(-1, 0u, 4210126164u)]
    [TestCase(0, 1u, 603375697u)]
    [TestCase(123456789, 987654321u, 2059660646u)]
    [TestCase(int.MinValue, 0u, 1738329363u)]
    [TestCase(int.MaxValue, 0u, 2814593866u)]
    [TestCase(-1, uint.MaxValue, 3198444886u)]
    [TestCase(int.MaxValue, uint.MaxValue, 379037034u)]
    public void Hash_MatchesSquirrelNoise5ReferenceVectors(int position, uint seed, uint expected)
    {
        Assert.That(SquirrelNoise5.Hash(position, seed), Is.EqualTo(expected));
    }

    [Test]
    public void Hash_UsesTheSignedPositionBitPattern()
    {
        Assert.That(SquirrelNoise5.Hash(-1, 0u), Is.EqualTo(4210126164u));
        Assert.That(SquirrelNoise5.Hash(int.MinValue, 0u), Is.EqualTo(1738329363u));
        Assert.That(SquirrelNoise5.Hash(int.MaxValue, 0u), Is.EqualTo(2814593866u));
    }

    [Test]
    public void Hash_IsStableAndRandomAccess()
    {
        const uint seed = 0xC0FFEEu;
        var expected = Enumerable.Range(-4096, 8192)
            .Select(position => SquirrelNoise5.Hash(position, seed))
            .ToArray();

        for (var i = expected.Length - 1; i >= 0; i--)
            Assert.That(SquirrelNoise5.Hash(i - 4096, seed), Is.EqualTo(expected[i]));
    }

    [Test]
    public void UnitDouble_StaysInsideHalfOpenUnitInterval()
    {
        for (var position = -10_000; position < 10_000; position++)
        {
            var value = SquirrelNoise5.UnitDouble(position, 2026u);
            Assert.That(value, Is.GreaterThanOrEqualTo(0d));
            Assert.That(value, Is.LessThan(1d));
        }
    }

    [Test]
    public void HighPositionBits_AffectLowOutputBitsAcrossBoundaryPositions()
    {
        const uint seed = 12345u;
        var baseline = SquirrelNoise5.Hash(0, seed);
        var highBitSamples = new[]
        {
            SquirrelNoise5.Hash(1 << 24, seed),
            SquirrelNoise5.Hash(1 << 25, seed),
            SquirrelNoise5.Hash(1 << 26, seed),
            SquirrelNoise5.Hash(1 << 27, seed),
            SquirrelNoise5.Hash(1 << 28, seed),
            SquirrelNoise5.Hash(1 << 29, seed),
            SquirrelNoise5.Hash(1 << 30, seed),
            SquirrelNoise5.Hash(int.MinValue, seed)
        };

        Assert.That(highBitSamples.All(value => value != baseline), Is.True);
        Assert.That(highBitSamples.Select(value => (byte)value).Distinct().Count(),
            Is.GreaterThan(1));
    }

    [Test]
    public void HighPositionBitInfluence_HasNoUnobservedLowOutputPathsAcrossSeeds()
    {
        // This is a finite diagnostic over a fixed, reproducible probe set.
        // It detects completely absent paths; it is not a distribution certification.
        var seeds = new[] { 0u, 1u, 0xC0FFEEu, 0x9E3779B9u, uint.MaxValue };
        const int positionCount = 256;

        foreach (var seed in seeds)
        {
            var influenceCounts = new int[8, 8];
            for (var position = 0; position < positionCount; position++)
            {
                var baseline = SquirrelNoise5.Hash(position, seed);
                for (var inputBit = 24; inputBit < 32; inputBit++)
                {
                    var changed = SquirrelNoise5.Hash(position ^ (1 << inputBit), seed);
                    var difference = baseline ^ changed;
                    for (var outputBit = 0; outputBit < 8; outputBit++)
                    {
                        if (((difference >> outputBit) & 1u) != 0u)
                            influenceCounts[inputBit - 24, outputBit]++;
                    }
                }
            }

            for (var inputBit = 0; inputBit < 8; inputBit++)
            for (var outputBit = 0; outputBit < 8; outputBit++)
            {
                Assert.That(influenceCounts[inputBit, outputBit], Is.GreaterThan(0),
                    $"Seed 0x{seed:X8}: input bit {inputBit + 24} had no observed influence on output bit {outputBit} across {positionCount} baseline positions.");
            }
        }
    }
}
