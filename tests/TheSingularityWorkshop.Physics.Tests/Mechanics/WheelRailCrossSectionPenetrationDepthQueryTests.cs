using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailCrossSectionPenetrationDepthQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(
        double left, double bottom, double right, double top) =>
        new(
            [P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailPlacedMaterialRegion2D Place(
        WheelRailClosedMaterialRegion2D region, double station = 0d) =>
        new WheelRailProfilePlacement(station, 0d, 0d, 0d)
            .ToTrackLocalCrossSection(region);

    [Test]
    public void Evaluate_ReturnsSeparatedForDisjointConvexRegions()
    {
        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(Rectangle(0d, 0d, 1d, 1d)),
            Place(Rectangle(2d, 0d, 3d, 1d)));

        Assert.That(result.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.Separated));
        Assert.That(result.PenetrationDepthMetres, Is.Zero);
        Assert.That(result.AxisRegion, Is.Null);
    }

    [Test]
    public void Evaluate_ReturnsBoundaryTouchingWithoutInventingPenetration()
    {
        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(Rectangle(0d, 0d, 1d, 1d)),
            Place(Rectangle(1d, 0d, 2d, 1d)));

        Assert.That(result.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.BoundaryTouching));
        Assert.That(result.PenetrationDepthMetres, Is.Zero);
        Assert.That(result.AxisEdgeIndex, Is.Null);
    }

    [Test]
    public void Evaluate_ReturnsMinimumTranslationDepthForOverlappingRectangles()
    {
        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(Rectangle(0d, 0d, 2d, 2d)),
            Place(Rectangle(1d, 0.5d, 3d, 2.5d)));

        Assert.That(result.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.InteriorOverlap));
        Assert.That(result.PenetrationDepthMetres, Is.EqualTo(1d).Within(1e-12d));
        Assert.That(result.MinimumTranslationAxis.X, Is.EqualTo(1d).Within(1e-12d));
        Assert.That(result.MinimumTranslationAxis.Y, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.AxisRegion, Is.EqualTo(WheelRailPenetrationAxisRegion.Wheel));
        Assert.That(result.AxisEdgeIndex, Is.EqualTo(1));
    }

    [Test]
    public void Evaluate_ReportsDistinctTiedMinimumAxesAsAmbiguous()
    {
        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(Rectangle(0d, 0d, 2d, 2d)),
            Place(Rectangle(1d, 1d, 3d, 3d)));

        Assert.That(result.Status,
            Is.EqualTo(WheelRailCrossSectionPenetrationStatus.AmbiguousMinimumTranslationAxis));
        Assert.That(result.PenetrationDepthMetres, Is.EqualTo(1d).Within(1e-12d));
        Assert.That(result.AxisRegion, Is.Null);
        Assert.That(result.AxisEdgeIndex, Is.Null);
        Assert.That(result.MinimumTranslationAxis, Is.EqualTo(default(Vector2d)));
    }

    [Test]
    public void Evaluate_ReportsAmbiguousMinimumTranslationForSymmetricContainment()
    {
        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(Rectangle(0d, 0d, 4d, 4d)),
            Place(Rectangle(1d, 1d, 2d, 2d)));

        Assert.That(result.Status,
            Is.EqualTo(WheelRailCrossSectionPenetrationStatus.AmbiguousMinimumTranslationAxis));
        Assert.That(result.PenetrationDepthMetres, Is.EqualTo(2d).Within(1e-12d));
        Assert.That(result.MinimumTranslationAxis, Is.EqualTo(default(Vector2d)));
        Assert.That(result.AxisRegion, Is.Null);
        Assert.That(result.AxisEdgeIndex, Is.Null);
    }

    [Test]
    public void Evaluate_UsesNearestBoundaryForOffCenterContainment()
    {
        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(Rectangle(0d, 0d, 4d, 4d)),
            Place(Rectangle(1.5d, 1d, 2.5d, 2d)));

        Assert.That(result.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.InteriorOverlap));
        Assert.That(result.PenetrationDepthMetres, Is.EqualTo(2d).Within(1e-12d));
        Assert.That(Math.Abs(result.MinimumTranslationAxis.X), Is.LessThan(1e-12d));
        Assert.That(Math.Abs(result.MinimumTranslationAxis.Y), Is.EqualTo(1d).Within(1e-12d));
        Assert.That(result.AxisRegion, Is.EqualTo(WheelRailPenetrationAxisRegion.Wheel));
        Assert.That(result.AxisEdgeIndex, Is.EqualTo(0));
    }

    [Test]
    public void Evaluate_RejectsNonConvexRegionExplicitly()
    {
        var concave = new WheelRailClosedMaterialRegion2D(
            [P(0d, 0d), P(3d, 0d), P(3d, 3d), P(1d, 1d), P(0d, 3d)],
            P(1d, 0.5d));

        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(concave), Place(Rectangle(0.5d, 0.5d, 2d, 2d)));

        Assert.That(result.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.UnsupportedNonConvex));
        Assert.That(result.AxisRegion, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsDifferentLongitudinalStations()
    {
        var region = Rectangle(0d, 0d, 2d, 2d);
        var result = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(
            Place(region, 0d), Place(region, 0.001d));

        Assert.That(result.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.DifferentLongitudinalStation));
    }

    [Test]
    public void Evaluate_CanonicalAxisIsInvariantToBoundaryWinding()
    {
        var vertices = new[] { P(0d, 0d), P(2d, 0d), P(2d, 2d), P(0d, 2d) };
        var wheel = new WheelRailClosedMaterialRegion2D(vertices, P(1d, 1d));
        var reversed = new WheelRailClosedMaterialRegion2D(vertices.Reverse(), P(1d, 1d));
        var rail = Rectangle(1d, 0.5d, 3d, 2.5d);

        var first = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(Place(wheel), Place(rail));
        var second = WheelRailCrossSectionPenetrationDepthQuery.Evaluate(Place(reversed), Place(rail));

        Assert.That(first.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.InteriorOverlap));
        Assert.That(second.Status, Is.EqualTo(WheelRailCrossSectionPenetrationStatus.InteriorOverlap));
        Assert.That(second.PenetrationDepthMetres, Is.EqualTo(first.PenetrationDepthMetres).Within(1e-12d));
        Assert.That(second.MinimumTranslationAxis.X, Is.EqualTo(first.MinimumTranslationAxis.X).Within(1e-12d));
        Assert.That(second.MinimumTranslationAxis.Y, Is.EqualTo(first.MinimumTranslationAxis.Y).Within(1e-12d));
    }

    [Test]
    public void Evaluate_RejectsNullInputs()
    {
        var region = Place(Rectangle(0d, 0d, 1d, 1d));
        Assert.Throws<ArgumentNullException>(() =>
            WheelRailCrossSectionPenetrationDepthQuery.Evaluate(null!, region));
        Assert.Throws<ArgumentNullException>(() =>
            WheelRailCrossSectionPenetrationDepthQuery.Evaluate(region, null!));
    }
}
