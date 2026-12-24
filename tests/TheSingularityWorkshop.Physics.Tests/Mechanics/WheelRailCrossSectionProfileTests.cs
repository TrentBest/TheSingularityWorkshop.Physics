using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailCrossSectionProfileTests
{
    [TestCase(WheelRailProfileKind.Wheel)]
    [TestCase(WheelRailProfileKind.Rail)]
    public void Constructor_PreservesOrderedPointsAndComponentKind(WheelRailProfileKind kind)
    {
        var points = new[]
        {
            new WheelRailProfilePoint(-0.01d, 0d),
            new WheelRailProfilePoint(-0.005d, 0.002d),
            new WheelRailProfilePoint(0.005d, 0.002d),
            new WheelRailProfilePoint(0.01d, 0d)
        };

        var profile = new WheelRailCrossSectionProfile(kind, points);

        Assert.That(profile.Kind, Is.EqualTo(kind));
        Assert.That(profile.Points, Is.EqualTo(points));
    }

    [Test]
    public void Constructor_CopiesInputAndExposesReadOnlyPoints()
    {
        var points = new List<WheelRailProfilePoint>
        {
            new(-0.01d, 0d),
            new(0.01d, 0d)
        };

        var profile = new WheelRailCrossSectionProfile(WheelRailProfileKind.Rail, points);
        points[0] = new WheelRailProfilePoint(-0.02d, 0d);
        points.Add(new WheelRailProfilePoint(0.02d, 0d));

        Assert.That(profile.Points, Has.Count.EqualTo(2));
        Assert.That(profile.Points[0], Is.EqualTo(new WheelRailProfilePoint(-0.01d, 0d)));
        Assert.That(profile.Points, Is.InstanceOf<System.Collections.ObjectModel.ReadOnlyCollection<WheelRailProfilePoint>>());
    }

    [Test]
    public void Constructor_AllowsVerticalSegmentsAndNonMonotonicLateralCoordinates()
    {
        var profile = new WheelRailCrossSectionProfile(
            WheelRailProfileKind.Wheel,
            new[]
            {
                new WheelRailProfilePoint(0d, 0d),
                new WheelRailProfilePoint(0d, 0.001d),
                new WheelRailProfilePoint(-0.001d, 0.002d)
            });

        Assert.That(profile.Points, Has.Count.EqualTo(3));
    }

    [Test]
    public void Constructor_RejectsNullOrTooFewPoints()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new WheelRailCrossSectionProfile(WheelRailProfileKind.Rail, null!));
        Assert.Throws<ArgumentException>(() =>
            new WheelRailCrossSectionProfile(WheelRailProfileKind.Rail, Array.Empty<WheelRailProfilePoint>()));
        Assert.Throws<ArgumentException>(() =>
            new WheelRailCrossSectionProfile(
                WheelRailProfileKind.Rail,
                new[] { new WheelRailProfilePoint(0d, 0d) }));
    }

    [Test]
    public void Constructor_RejectsAdjacentDuplicatePointsAndUnknownKind()
    {
        var duplicate = new[]
        {
            new WheelRailProfilePoint(0d, 0d),
            new WheelRailProfilePoint(0d, 0d)
        };

        Assert.Throws<ArgumentException>(() =>
            new WheelRailCrossSectionProfile(WheelRailProfileKind.Rail, duplicate));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WheelRailCrossSectionProfile((WheelRailProfileKind)99, duplicate));
    }

    [Test]
    public void ProfilePoint_RejectsNonFiniteCoordinates()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new WheelRailProfilePoint(double.NaN, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => new WheelRailProfilePoint(0d, double.PositiveInfinity));
    }
}
