using NUnit.Framework;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Spatial;

[TestFixture]
public sealed class TrackLocalFrameTests
{
    private static TrackLocalFrame WorldAlignedFrame() =>
        new(
            new Vector3d(10d, 20d, 30d),
            new Vector3d(1d, 0d, 0d),
            new Vector3d(0d, 1d, 0d),
            new Vector3d(0d, 0d, 1d));

    [Test]
    public void ToLocalPoint_ProjectsWorldOffsetOntoTrackAxes()
    {
        var frame = WorldAlignedFrame();

        var local = frame.ToLocalPoint(new Vector3d(12d, 23d, 26d));

        Assert.That(local, Is.EqualTo(new Vector3d(2d, 3d, -4d)));
    }

    [Test]
    public void PointAndDirectionTransforms_RoundTripForRotatedFrame()
    {
        var rootTwoOverTwo = Math.Sqrt(0.5d);
        var frame = new TrackLocalFrame(
            new Vector3d(3d, -2d, 5d),
            new Vector3d(rootTwoOverTwo, rootTwoOverTwo, 0d),
            new Vector3d(0d, 0d, 1d),
            new Vector3d(rootTwoOverTwo, -rootTwoOverTwo, 0d));
        var localPoint = new Vector3d(4d, 2d, -3d);
        var localDirection = new Vector3d(-1d, 0.5d, 7d);

        var worldPoint = frame.ToWorldPoint(localPoint);
        var worldDirection = frame.ToWorldDirection(localDirection);

        AssertVectorNear(frame.ToLocalPoint(worldPoint), localPoint);
        AssertVectorNear(frame.ToLocalDirection(worldDirection), localDirection);
        AssertVectorNear(worldPoint, new Vector3d(
            3d + (2d * rootTwoOverTwo),
            -2d + (6d * rootTwoOverTwo),
            7d));
    }

    [Test]
    public void ToWorldDirection_DoesNotApplyFrameTranslation()
    {
        var frame = WorldAlignedFrame();
        var direction = new Vector3d(2d, -3d, 4d);

        Assert.That(frame.ToWorldDirection(direction), Is.EqualTo(direction));
    }

    [Test]
    public void Constructor_RejectsNonUnitAxes()
    {
        Assert.Throws<ArgumentException>(() => new TrackLocalFrame(
            Vector3d.Zero,
            new Vector3d(2d, 0d, 0d),
            new Vector3d(0d, 1d, 0d),
            new Vector3d(0d, 0d, 1d)));
    }

    [Test]
    public void Constructor_RejectsNonOrthogonalAxes()
    {
        Assert.Throws<ArgumentException>(() => new TrackLocalFrame(
            Vector3d.Zero,
            new Vector3d(1d, 0d, 0d),
            new Vector3d(0.1d, Math.Sqrt(0.99d), 0d),
            new Vector3d(0d, 0d, 1d)));
    }

    [Test]
    public void Constructor_RejectsLeftHandedBasis()
    {
        Assert.Throws<ArgumentException>(() => new TrackLocalFrame(
            Vector3d.Zero,
            new Vector3d(1d, 0d, 0d),
            new Vector3d(0d, 1d, 0d),
            new Vector3d(0d, 0d, -1d)));
    }

    private static void AssertVectorNear(Vector3d actual, Vector3d expected)
    {
        Assert.That(actual.X, Is.EqualTo(expected.X).Within(1e-12));
        Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(1e-12));
        Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(1e-12));
    }
}
