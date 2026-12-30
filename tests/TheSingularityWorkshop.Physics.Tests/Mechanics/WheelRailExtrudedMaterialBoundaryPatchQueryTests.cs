using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailExtrudedMaterialBoundaryPatchQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(double left, double bottom, double right, double top) =>
        new([P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailExtrudedMaterialRegion3D Prism(
        WheelRailClosedMaterialRegion2D region, double start, double end) =>
        new(region, new WheelRailLongitudinalExtent(start, end));

    [Test]
    public void Evaluate_ReturnsRectangularPatchFromSharedEdgeAndLongitudinalOverlap()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 2d), 0d, 4d);
        var rail = Prism(Rectangle(1d, 0.5d, 2d, 1.5d), 1d, 3d);

        var result = WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate(wheel, 1, rail, 3);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialBoundaryPatchStatus.Valid));
        Assert.That(result.CrossSectionStart, Is.EqualTo(P(1d, 0.5d)));
        Assert.That(result.CrossSectionEnd, Is.EqualTo(P(1d, 1.5d)));
        Assert.That(result.CrossSectionLengthMetres, Is.EqualTo(1d));
        Assert.That(result.LongitudinalStartMetres, Is.EqualTo(1d));
        Assert.That(result.LongitudinalEndMetres, Is.EqualTo(3d));
        Assert.That(result.LongitudinalLengthMetres, Is.EqualTo(2d));
        Assert.That(result.AreaSquareMetres, Is.EqualTo(2d));
        Assert.That(result.SideFaceEvidenceStatus,
            Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.Valid));
    }

    [Test]
    public void Evaluate_HandlesDiagonalCoincidentBoundarySegment()
    {
        var wheelRegion = new WheelRailClosedMaterialRegion2D(
            [P(0d, 0d), P(2d, 2d), P(0d, 3d)], P(0.5d, 1d));
        var railRegion = new WheelRailClosedMaterialRegion2D(
            [P(2d, 2d), P(0d, 0d), P(3d, -1d)], P(1.5d, 0.5d));

        var result = WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate(
            Prism(wheelRegion, 0d, 2d), 0,
            Prism(railRegion, 0d, 2d), 0);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialBoundaryPatchStatus.Valid));
        Assert.That(result.CrossSectionLengthMetres, Is.EqualTo(Math.Sqrt(8d)).Within(1e-12d));
        Assert.That(result.AreaSquareMetres, Is.EqualTo(2d * Math.Sqrt(8d)).Within(1e-12d));
    }

    [Test]
    public void Evaluate_RejectsDisjointLongitudinalIntervals()
    {
        var result = WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d), 2d, 3d), 3);

        Assert.That(result.Status,
            Is.EqualTo(WheelRailExtrudedMaterialBoundaryPatchStatus.LongitudinalExtentsSeparated));
    }

    [Test]
    public void Evaluate_RejectsEndpointOnlyLongitudinalOverlap()
    {
        var result = WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 2d), 3);

        Assert.That(result.Status,
            Is.EqualTo(WheelRailExtrudedMaterialBoundaryPatchStatus.LongitudinalOverlapHasZeroLength));
    }

    [Test]
    public void Evaluate_RejectsPointOnlyCrossSectionEdgeTouch()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 2d);
        var rail = Prism(Rectangle(1d, 1d, 2d, 2d), 0d, 2d);

        var result = WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate(wheel, 1, rail, 0);

        Assert.That(result.Status,
            Is.EqualTo(WheelRailExtrudedMaterialBoundaryPatchStatus.CrossSectionEdgeOverlapHasZeroLength));
    }

    [Test]
    public void Evaluate_RejectsInvalidSelectedEdgeIndex()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 2d);
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d), 0d, 2d);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate(wheel, 8, rail, 3));
    }

    [Test]
    public void Evaluate_RejectsNullPrism()
    {
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d), 0d, 2d);
        Assert.Throws<ArgumentNullException>(() =>
            WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate(null!, 1, rail, 3));
    }
}
