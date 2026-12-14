using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class StaticAabbSupportStabilityQueryTests
{
    private static AxisAlignedBounds Visitor => new(0, 1, 0, 2, 3, 2);

    [Test]
    public void FullFloorSupportsCentreOfMassWithFullAreaRatio()
    {
        var floor = Obstacle("floor", -1, -1, -1, 3, 1, 3);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [floor]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(StaticAabbSupportStabilityStatus.StableUnderVerticalGravity));
            Assert.That(result.IsStaticallyStable, Is.True);
            Assert.That(result.SupportAreaSquareMetres, Is.EqualTo(4d));
            Assert.That(result.VisitorFootprintAreaSquareMetres, Is.EqualTo(4d));
            Assert.That(result.SupportAreaRatio, Is.EqualTo(1d));
            Assert.That(result.CentreOfMassProjectionSignedMarginMetres, Is.EqualTo(1d).Within(1e-12));
            Assert.That(result.SupportPolygonVertices, Has.Count.EqualTo(4));
        });
    }

    [Test]
    public void NarrowCentralSupportCanBeStaticallyStableWithSmallAreaRatio()
    {
        var beam = Obstacle("beam", 0.9, -1, 0, 1.1, 1, 2);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [beam]);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsStaticallyStable, Is.True);
            Assert.That(result.SupportAreaRatio, Is.EqualTo(0.1d).Within(1e-12));
            Assert.That(result.CentreOfMassProjectionSignedMarginMetres, Is.EqualTo(0.1d).Within(1e-12));
        });
    }

    [Test]
    public void CentreOfMassOutsideSupportPolygonIsStaticallyUnstable()
    {
        var ledge = Obstacle("ledge", 0, -1, 0, 0.5, 1, 2);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [ledge]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(StaticAabbSupportStabilityStatus.UnstableCentreOfMassOutsideSupportPolygon));
            Assert.That(result.IsStaticallyStable, Is.False);
            Assert.That(result.CentreOfMassProjectionSignedMarginMetres, Is.EqualTo(-0.5d).Within(1e-12));
            Assert.That(result.SupportAreaRatio, Is.EqualTo(0.25d).Within(1e-12));
        });
    }

    [Test]
    public void DisjointPadsCanSupportCentreOfMassInsideTheirConvexHull()
    {
        var left = Obstacle("left", 0, -1, 0, 0.5, 1, 2);
        var right = Obstacle("right", 1.5, -1, 0, 2, 1, 2);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [right, left]);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsStaticallyStable, Is.True);
            Assert.That(result.SupportingObstacleIds, Is.EqualTo(new[] { "left", "right" }));
            Assert.That(result.SupportAreaRatio, Is.EqualTo(0.5d).Within(1e-12));
            Assert.That(result.CentreOfMassProjectionSignedMarginMetres, Is.EqualTo(1d).Within(1e-12));
        });
    }

    [Test]
    public void OverlappingSupportPatchesAreCountedOnlyOnceInUnionArea()
    {
        var left = Obstacle("left", 0, -1, 0, 1.25, 1, 2);
        var right = Obstacle("right", 0.75, -1, 0, 2, 1, 2);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [left, right]);

        Assert.That(result.SupportAreaRatio, Is.EqualTo(1d).Within(1e-12));
        Assert.That(result.SupportAreaSquareMetres, Is.EqualTo(4d).Within(1e-12));
    }

    [Test]
    public void CentreOfMassOnBoundaryIsAcceptedWithinDeclaredDistanceTolerance()
    {
        var ledge = Obstacle("ledge", 0, -1, 0, 1, 1, 2);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1.0000000005, 2, 1), [ledge], boundaryToleranceMetres: 1e-9);

        Assert.That(result.IsStaticallyStable, Is.True);
        Assert.That(result.CentreOfMassProjectionSignedMarginMetres, Is.EqualTo(-5e-10).Within(1e-12));
    }

    [Test]
    public void InitialOverlapAndMissingSupportRemainExplicitlyUnsupported()
    {
        var floor = Obstacle("floor", -1, -1, -1, 3, 1, 3);
        var overlap = Obstacle("wall", 0.2, 0.5, 0.2, 0.8, 1.5, 0.8);
        var overlapped = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [floor, overlap]);
        var absent = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), []);

        Assert.Multiple(() =>
        {
            Assert.That(overlapped.Status, Is.EqualTo(StaticAabbSupportStabilityStatus.UnsupportedInitialOverlap));
            Assert.That(overlapped.InitialOverlapObstacleIds, Is.EqualTo(new[] { "wall" }));
            Assert.That(absent.Status, Is.EqualTo(StaticAabbSupportStabilityStatus.UnsupportedNoSupport));
            Assert.That(absent.SupportPolygonVertices, Is.Empty);
        });
    }


    [Test]
    public void PositiveGapCannotCarryAStaticSupportReaction()
    {
        var separatedFloor = Obstacle("floor", -1, -1, -1, 3, 0.99, 3);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [separatedFloor]);

        Assert.That(result.Status, Is.EqualTo(StaticAabbSupportStabilityStatus.UnsupportedNoSupport));
        Assert.That(result.SupportPolygonVertices, Is.Empty);
        Assert.That(result.SupportAreaRatio, Is.EqualTo(0d));
    }

    [Test]
    public void NearContactSurfaceWithinSupportHeightTieToleranceCannotCarryStaticLoad()
    {
        var actualContact = Obstacle("contact", 0, -1, 0, 0.5, 1, 2);
        var nearContact = Obstacle("near-contact", 1.5, -1, 0, 2, 0.9999999995, 2);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1.75, 2, 1), [actualContact, nearContact]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(StaticAabbSupportStabilityStatus.UnstableCentreOfMassOutsideSupportPolygon));
            Assert.That(result.SupportingObstacleIds, Is.EqualTo(new[] { "contact" }));
            Assert.That(result.SupportAreaRatio, Is.EqualTo(0.25d).Within(1e-12));
            Assert.That(result.CentreOfMassProjectionSignedMarginMetres, Is.EqualTo(-1.25d).Within(1e-12));
        });
    }

    [Test]
    public void NearContactSurfaceAloneIsNotStaticSupport()
    {
        var nearContact = Obstacle("near-contact", -1, -1, -1, 3, 0.9999999995, 3);
        var result = StaticAabbSupportStabilityQuery.Observe(
            Visitor, new Vector3d(1, 2, 1), [nearContact]);

        Assert.That(result.Status, Is.EqualTo(StaticAabbSupportStabilityStatus.UnsupportedNoSupport));
        Assert.That(result.SupportingObstacleIds, Is.Empty);
        Assert.That(result.SupportPolygonVertices, Is.Empty);
    }

    [Test]
    public void InvalidBoundaryToleranceAndDuplicateIdentitiesAreRejected()
    {
        var floor = Obstacle("floor", -1, -1, -1, 3, 1, 3);
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                StaticAabbSupportStabilityQuery.Observe(Visitor, new Vector3d(1, 2, 1), [floor], boundaryToleranceMetres: -1));
            Assert.Throws<ArgumentException>(() =>
                StaticAabbSupportStabilityQuery.Observe(Visitor, new Vector3d(1, 2, 1), [floor, floor]));
        });
    }

    private static StaticAabbObstacle Obstacle(
        string id, double minX, double minY, double minZ, double maxX, double maxY, double maxZ) =>
        new(id, new AxisAlignedBounds(minX, minY, minZ, maxX, maxY, maxZ));
}
