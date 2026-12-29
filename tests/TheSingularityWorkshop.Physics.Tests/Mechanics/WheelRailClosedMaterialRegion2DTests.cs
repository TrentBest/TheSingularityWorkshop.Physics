using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailClosedMaterialRegion2DTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static Vector2d[] SquareCounterClockwise() =>
        [P(0d, 0d), P(2d, 0d), P(2d, 2d), P(0d, 2d)];

    [Test]
    public void Constructor_RequiresStrictlyInteriorWitness()
    {
        Assert.Throws<ArgumentException>(() =>
            new WheelRailClosedMaterialRegion2D(SquareCounterClockwise(), P(3d, 1d)));
        Assert.Throws<ArgumentException>(() =>
            new WheelRailClosedMaterialRegion2D(SquareCounterClockwise(), P(1d, 0d)));
    }

    [Test]
    public void Locate_DistinguishesInsideBoundaryAndOutside()
    {
        var region = new WheelRailClosedMaterialRegion2D(SquareCounterClockwise(), P(1d, 1d));

        Assert.That(region.Locate(P(1d, 1d)), Is.EqualTo(WheelRailMaterialRegionPointLocation.Inside));
        Assert.That(region.Locate(P(2d, 1d)), Is.EqualTo(WheelRailMaterialRegionPointLocation.Boundary));
        Assert.That(region.Locate(P(3d, 1d)), Is.EqualTo(WheelRailMaterialRegionPointLocation.Outside));
    }

    [Test]
    public void ReversingBoundaryOrder_PreservesMaterialSideAndOutwardNormals()
    {
        var counterClockwise = SquareCounterClockwise();
        var clockwise = counterClockwise.Reverse().ToArray();
        var ccw = new WheelRailClosedMaterialRegion2D(counterClockwise, P(1d, 1d));
        var cw = new WheelRailClosedMaterialRegion2D(clockwise, P(1d, 1d));

        Assert.That(ccw.Locate(P(1d, 1d)), Is.EqualTo(WheelRailMaterialRegionPointLocation.Inside));
        Assert.That(cw.Locate(P(1d, 1d)), Is.EqualTo(WheelRailMaterialRegionPointLocation.Inside));
        Assert.That(ccw.GetOutwardUnitNormal(0), Is.EqualTo(P(0d, -1d)));
        Assert.That(cw.GetOutwardUnitNormal(2), Is.EqualTo(P(0d, -1d)));
    }

    [Test]
    public void OutwardNormal_PointsAwayFromDeclaredInterior()
    {
        var region = new WheelRailClosedMaterialRegion2D(SquareCounterClockwise(), P(1d, 1d));

        var normal = region.GetOutwardUnitNormal(0);

        Assert.That(normal.X, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(normal.Y, Is.EqualTo(-1d).Within(1e-12d));
        Assert.That(normal.Length, Is.EqualTo(1d).Within(1e-12d));
    }

    [Test]
    public void Constructor_RejectsTooFewRepeatedAndNonSimpleVertices()
    {
        Assert.Throws<ArgumentException>(() =>
            new WheelRailClosedMaterialRegion2D([P(0d, 0d), P(1d, 0d)], P(0.5d, 0.1d)));
        Assert.Throws<ArgumentException>(() =>
            new WheelRailClosedMaterialRegion2D([P(0d, 0d), P(2d, 0d), P(2d, 2d), P(0d, 0d)], P(1d, 1d)));
        Assert.Throws<ArgumentException>(() =>
            new WheelRailClosedMaterialRegion2D(
                [P(0d, 0d), P(2d, 2d), P(0d, 2d), P(2d, 0d)], P(1d, 0.5d)));
    }

    [Test]
    public void Constructor_RejectsNonAdjacentTouchAndZeroArea()
    {
        Assert.Throws<ArgumentException>(() =>
            new WheelRailClosedMaterialRegion2D(
                [P(0d, 0d), P(2d, 0d), P(2d, 2d), P(1d, 0d), P(0d, 2d)], P(1d, 1d)));
        Assert.Throws<ArgumentException>(() =>
            new WheelRailClosedMaterialRegion2D(
                [P(0d, 0d), P(1d, 0d), P(2d, 0d)], P(1d, 0.1d)));
    }

    [Test]
    public void GetOutwardUnitNormal_RejectsInvalidEdgeIndex()
    {
        var region = new WheelRailClosedMaterialRegion2D(SquareCounterClockwise(), P(1d, 1d));

        Assert.Throws<ArgumentOutOfRangeException>(() => region.GetOutwardUnitNormal(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => region.GetOutwardUnitNormal(4));
    }

    [Test]
    public void Vertices_AreExposedAsReadOnlySnapshot()
    {
        var input = SquareCounterClockwise();
        var region = new WheelRailClosedMaterialRegion2D(input, P(1d, 1d));
        input[0] = P(100d, 100d);

        Assert.That(region.Vertices[0], Is.EqualTo(P(0d, 0d)));
        Assert.That(region.EdgeCount, Is.EqualTo(4));
    }
}
