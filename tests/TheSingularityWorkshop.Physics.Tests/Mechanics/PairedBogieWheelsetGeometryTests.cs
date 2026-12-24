using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class PairedBogieWheelsetGeometryTests
{
    private static TrackLocalFrame WorldAlignedFrame() =>
        new(
            Vector3d.Zero,
            new Vector3d(1d, 0d, 0d),
            new Vector3d(0d, 1d, 0d),
            new Vector3d(0d, 0d, 1d));

    [Test]
    public void CreateContactCandidates_ReturnsFourOrderedWheelAndRailReferences()
    {
        var geometry = new PairedBogieWheelsetGeometry(
            railGaugeMetres: 0.0165d,
            wheelContactOffsetMetres: 0.001d,
            wheelRadiusMetres: 0.006d,
            axleSpacingMetres: 0.028d);

        var candidates = geometry.CreateContactCandidates(WorldAlignedFrame());

        Assert.That(candidates, Has.Count.EqualTo(4));
        Assert.That(candidates.Select(candidate => (candidate.AxlePosition, candidate.Side)),
            Is.EqualTo(new[]
            {
                (BogieAxlePosition.Leading, WheelSide.Left),
                (BogieAxlePosition.Leading, WheelSide.Right),
                (BogieAxlePosition.Trailing, WheelSide.Left),
                (BogieAxlePosition.Trailing, WheelSide.Right)
            }));

        AssertVectorNear(candidates[0].WheelCenterTrackLocalMetres, new Vector3d(0.014d, 0.006d, -0.00925d));
        AssertVectorNear(candidates[1].WheelCenterTrackLocalMetres, new Vector3d(0.014d, 0.006d, 0.00925d));
        AssertVectorNear(candidates[2].WheelCenterTrackLocalMetres, new Vector3d(-0.014d, 0.006d, -0.00925d));
        AssertVectorNear(candidates[3].WheelCenterTrackLocalMetres, new Vector3d(-0.014d, 0.006d, 0.00925d));

        AssertVectorNear(candidates[0].RailReferenceTrackLocalMetres, new Vector3d(0.014d, 0d, -0.00825d));
        AssertVectorNear(candidates[1].RailReferenceTrackLocalMetres, new Vector3d(0.014d, 0d, 0.00825d));
    }

    [Test]
    public void CreateContactCandidates_TransformsLocalGeometryThroughTrackFrame()
    {
        var rootTwoOverTwo = Math.Sqrt(0.5d);
        var frame = new TrackLocalFrame(
            new Vector3d(3d, -2d, 5d),
            new Vector3d(rootTwoOverTwo, rootTwoOverTwo, 0d),
            new Vector3d(0d, 0d, 1d),
            new Vector3d(rootTwoOverTwo, -rootTwoOverTwo, 0d));
        var geometry = new PairedBogieWheelsetGeometry(0.02d, 0.001d, 0.005d, 0.03d);

        var candidate = geometry.CreateContactCandidates(frame)[0];

        AssertVectorNear(candidate.WheelCenterWorldMetres,
            frame.ToWorldPoint(candidate.WheelCenterTrackLocalMetres));
        AssertVectorNear(candidate.RailReferenceWorldMetres,
            frame.ToWorldPoint(candidate.RailReferenceTrackLocalMetres));
    }

    [Test]
    public void Constructor_RejectsNonPositiveDimensions()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PairedBogieWheelsetGeometry(0d, 0d, 0.01d, 0.02d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PairedBogieWheelsetGeometry(0.01d, 0d, 0d, 0.02d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PairedBogieWheelsetGeometry(0.01d, 0d, 0.01d, -0.02d));
    }

    [Test]
    public void Constructor_RejectsNegativeOrNonFiniteContactOffset()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PairedBogieWheelsetGeometry(0.01d, -0.001d, 0.01d, 0.02d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PairedBogieWheelsetGeometry(0.01d, double.NaN, 0.01d, 0.02d));
    }

    [Test]
    public void CreateContactCandidates_RejectsNullTrackFrame()
    {
        var geometry = new PairedBogieWheelsetGeometry(0.01d, 0d, 0.01d, 0.02d);

        Assert.Throws<ArgumentNullException>(() => geometry.CreateContactCandidates(null!));
    }

    private static void AssertVectorNear(Vector3d actual, Vector3d expected)
    {
        Assert.That(actual.X, Is.EqualTo(expected.X).Within(1e-12));
        Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(1e-12));
        Assert.That(actual.Z, Is.EqualTo(expected.Z).Within(1e-12));
    }
}
