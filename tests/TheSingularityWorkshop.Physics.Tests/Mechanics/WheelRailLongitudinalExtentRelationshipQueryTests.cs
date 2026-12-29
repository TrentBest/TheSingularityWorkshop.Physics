using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailLongitudinalExtentRelationshipQueryTests
{
    [Test]
    public void Constructor_AcceptsFinitePositiveLengthExtent()
    {
        var extent = new WheelRailLongitudinalExtent(-2.5d, 4d);

        Assert.That(extent.StartMetres, Is.EqualTo(-2.5d));
        Assert.That(extent.EndMetres, Is.EqualTo(4d));
    }

    [Test]
    public void Constructor_RejectsNonFiniteEndpoints()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WheelRailLongitudinalExtent(double.NaN, 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WheelRailLongitudinalExtent(0d, double.PositiveInfinity));
    }

    [Test]
    public void Constructor_RejectsZeroOrNegativeLength()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WheelRailLongitudinalExtent(1d, 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WheelRailLongitudinalExtent(2d, 1d));
    }

    [Test]
    public void Classify_ReturnsSeparatedForIntervalsWithPositiveGap()
    {
        var first = new WheelRailLongitudinalExtent(0d, 1d);
        var second = new WheelRailLongitudinalExtent(1.0001d, 2d);

        Assert.That(
            WheelRailLongitudinalExtentRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailLongitudinalExtentRelationship.Separated));
        Assert.That(
            WheelRailLongitudinalExtentRelationshipQuery.Classify(second, first),
            Is.EqualTo(WheelRailLongitudinalExtentRelationship.Separated));
    }

    [Test]
    public void Classify_ReturnsBoundaryTouchingForSharedEndpoint()
    {
        var first = new WheelRailLongitudinalExtent(0d, 1d);
        var second = new WheelRailLongitudinalExtent(1d, 2d);

        Assert.That(
            WheelRailLongitudinalExtentRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailLongitudinalExtentRelationship.BoundaryTouching));
        Assert.That(
            WheelRailLongitudinalExtentRelationshipQuery.Classify(second, first),
            Is.EqualTo(WheelRailLongitudinalExtentRelationship.BoundaryTouching));
    }

    [Test]
    public void Classify_ReturnsInteriorOverlapForPartialAndContainedIntervals()
    {
        var first = new WheelRailLongitudinalExtent(0d, 3d);
        var partial = new WheelRailLongitudinalExtent(2d, 5d);
        var contained = new WheelRailLongitudinalExtent(1d, 2d);

        Assert.That(
            WheelRailLongitudinalExtentRelationshipQuery.Classify(first, partial),
            Is.EqualTo(WheelRailLongitudinalExtentRelationship.InteriorOverlap));
        Assert.That(
            WheelRailLongitudinalExtentRelationshipQuery.Classify(first, contained),
            Is.EqualTo(WheelRailLongitudinalExtentRelationship.InteriorOverlap));
    }

    [Test]
    public void Classify_ReturnsInteriorOverlapForCoincidentIntervals()
    {
        var first = new WheelRailLongitudinalExtent(0d, 2d);
        var second = new WheelRailLongitudinalExtent(0d, 2d);

        Assert.That(
            WheelRailLongitudinalExtentRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailLongitudinalExtentRelationship.InteriorOverlap));
    }

    [Test]
    public void Classify_RejectsNullExtents()
    {
        var extent = new WheelRailLongitudinalExtent(0d, 1d);

        Assert.Throws<ArgumentNullException>(() =>
            WheelRailLongitudinalExtentRelationshipQuery.Classify(null!, extent));
        Assert.Throws<ArgumentNullException>(() =>
            WheelRailLongitudinalExtentRelationshipQuery.Classify(extent, null!));
    }
}
