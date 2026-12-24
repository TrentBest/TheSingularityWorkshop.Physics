using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailProfilePlacementTests
{
    [Test]
    public void ToTrackLocalPoint_AppliesOffsetsWithoutRoll()
    {
        var placement = new WheelRailProfilePlacement(2d, 3d, 4d, 0d);
        var point = new WheelRailProfilePoint(0.25d, 0.5d);

        var result = placement.ToTrackLocalPoint(point);

        Assert.That(result.X, Is.EqualTo(2d).Within(1e-12d));
        Assert.That(result.Y, Is.EqualTo(4.5d).Within(1e-12d));
        Assert.That(result.Z, Is.EqualTo(3.25d).Within(1e-12d));
    }

    [Test]
    public void ToTrackLocalPoint_AppliesPositiveRightHandedRollAboutTrackTangent()
    {
        var placement = new WheelRailProfilePlacement(0d, 0d, 0d, Math.PI / 2d);
        var point = new WheelRailProfilePoint(0d, 1d);

        var result = placement.ToTrackLocalPoint(point);

        Assert.That(result.X, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.Y, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.Z, Is.EqualTo(1d).Within(1e-12d));
    }

    [Test]
    public void ToWorldPoints_UsesTrackFrameAndPreservesProfileOrder()
    {
        var profile = new WheelRailCrossSectionProfile(
            WheelRailProfileKind.Rail,
            new[]
            {
                new WheelRailProfilePoint(-0.1d, 0d),
                new WheelRailProfilePoint(0.1d, 0d)
            });
        var placement = new WheelRailProfilePlacement(2d, 0.5d, 1d, 0d);
        var frame = new TrackLocalFrame(
            new Vector3d(10d, 20d, 30d),
            new Vector3d(0d, 0d, 1d),
            new Vector3d(0d, 1d, 0d),
            new Vector3d(-1d, 0d, 0d));

        var points = placement.ToWorldPoints(profile, frame);

        Assert.That(points, Has.Count.EqualTo(2));
        Assert.That(points[0].X, Is.EqualTo(9.6d).Within(1e-12d));
        Assert.That(points[0].Y, Is.EqualTo(21d).Within(1e-12d));
        Assert.That(points[0].Z, Is.EqualTo(32d).Within(1e-12d));
        Assert.That(points[1].X, Is.EqualTo(9.4d).Within(1e-12d));
        Assert.That(points[1].Y, Is.EqualTo(21d).Within(1e-12d));
        Assert.That(points[1].Z, Is.EqualTo(32d).Within(1e-12d));
    }

    [Test]
    public void ToTrackLocalPoints_PreservesProfilePointOrder()
    {
        var profile = new WheelRailCrossSectionProfile(
            WheelRailProfileKind.Wheel,
            new[]
            {
                new WheelRailProfilePoint(-0.02d, 0d),
                new WheelRailProfilePoint(0d, 0.01d),
                new WheelRailProfilePoint(0.02d, 0d)
            });

        var points = new WheelRailProfilePlacement(0d, 0d, 0d, 0d).ToTrackLocalPoints(profile);

        Assert.That(points[0].Z, Is.LessThan(points[1].Z));
        Assert.That(points[1].Z, Is.LessThan(points[2].Z));
        Assert.That(points[1].Y, Is.GreaterThan(points[0].Y));
    }

    [Test]
    public void Constructor_RejectsNonFinitePlacementValues()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WheelRailProfilePlacement(double.NaN, 0d, 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new WheelRailProfilePlacement(0d, 0d, 0d, double.PositiveInfinity));
    }

    [Test]
    public void TransformMethods_RejectNullInputs()
    {
        var placement = new WheelRailProfilePlacement(0d, 0d, 0d, 0d);
        var point = new WheelRailProfilePoint(0d, 0d);

        Assert.Throws<ArgumentNullException>(() => placement.ToWorldPoint(point, null!));
        Assert.Throws<ArgumentNullException>(() => placement.ToTrackLocalPoints(null!));
        Assert.Throws<ArgumentNullException>(() => placement.ToWorldPoints(null!, new TrackLocalFrame(
            Vector3d.Zero, new Vector3d(1d, 0d, 0d), new Vector3d(0d, 1d, 0d), new Vector3d(0d, 0d, 1d))));
    }
}
