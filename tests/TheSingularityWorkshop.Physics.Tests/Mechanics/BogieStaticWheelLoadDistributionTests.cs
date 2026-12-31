using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class BogieStaticWheelLoadDistributionTests
{
    [Test]
    public void Constructor_CentredLoad_SplitsEquallyAcrossAxlesAndWheels()
    {
        var result = new BogieStaticWheelLoadDistribution(
            totalVerticalLoadNewtons: 120d,
            axleSpacingMetres: 0.04d,
            centreOfGravityOffsetMetres: 0d);

        Assert.That(result.LeadingAxleLoadNewtons, Is.EqualTo(60d).Within(1e-12));
        Assert.That(result.TrailingAxleLoadNewtons, Is.EqualTo(60d).Within(1e-12));
        Assert.That(result.LeadingWheelLoadNewtons, Is.EqualTo(30d).Within(1e-12));
        Assert.That(result.TrailingWheelLoadNewtons, Is.EqualTo(30d).Within(1e-12));
        Assert.That(result.BothAxlesLoaded, Is.True);
    }

    [Test]
    public void Constructor_LeadingCgOffset_TransfersReactionTowardLeadingAxle()
    {
        var result = new BogieStaticWheelLoadDistribution(100d, 2d, 0.5d);

        Assert.That(result.LeadingAxleLoadNewtons, Is.EqualTo(75d).Within(1e-12));
        Assert.That(result.TrailingAxleLoadNewtons, Is.EqualTo(25d).Within(1e-12));
        Assert.That(result.LeadingWheelLoadNewtons, Is.EqualTo(37.5d).Within(1e-12));
        Assert.That(result.TrailingWheelLoadNewtons, Is.EqualTo(12.5d).Within(1e-12));
        Assert.That(
            result.LeadingAxleLoadNewtons + result.TrailingAxleLoadNewtons,
            Is.EqualTo(result.TotalVerticalLoadNewtons).Within(1e-12));
    }

    [Test]
    public void Constructor_TrailingCgOffset_TransfersReactionTowardTrailingAxle()
    {
        var result = new BogieStaticWheelLoadDistribution(100d, 2d, -0.5d);

        Assert.That(result.LeadingAxleLoadNewtons, Is.EqualTo(25d).Within(1e-12));
        Assert.That(result.TrailingAxleLoadNewtons, Is.EqualTo(75d).Within(1e-12));
    }

    [TestCase(1d)]
    [TestCase(-1d)]
    public void Constructor_CgAtSupportLine_AllowsZeroReactionAtOppositeAxle(double offset)
    {
        var result = new BogieStaticWheelLoadDistribution(100d, 2d, offset);

        Assert.That(result.BothAxlesLoaded, Is.False);
        Assert.That(
            Math.Min(result.LeadingAxleLoadNewtons, result.TrailingAxleLoadNewtons),
            Is.EqualTo(0d).Within(1e-12));
        Assert.That(
            result.LeadingAxleLoadNewtons + result.TrailingAxleLoadNewtons,
            Is.EqualTo(100d).Within(1e-12));
    }

    [Test]
    public void Constructor_RejectsCgOutsideSupportSpan()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BogieStaticWheelLoadDistribution(100d, 2d, 1.001d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BogieStaticWheelLoadDistribution(100d, 2d, -1.001d));
    }

    [Test]
    public void Constructor_RejectsInvalidLoadSpacingAndOffset()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BogieStaticWheelLoadDistribution(0d, 2d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BogieStaticWheelLoadDistribution(100d, 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BogieStaticWheelLoadDistribution(100d, 2d, double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new BogieStaticWheelLoadDistribution(double.PositiveInfinity, 2d, 0d));
    }
}
