using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailExtrudedMaterialContactNormalQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(double left, double bottom, double right, double top) =>
        new([P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailExtrudedMaterialRegion3D Prism(
        WheelRailClosedMaterialRegion2D region, double start = 0d, double end = 2d) =>
        new(region, new WheelRailLongitudinalExtent(start, end));

    [Test]
    public void Evaluate_ReturnsExplicitSideFaceNormalAtInteriorStation()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d));
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 3d);

        var result = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            wheel, 1, rail, 3, P(1d, 0.5d), 1.5d);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.Valid));
        Assert.That(result.LongitudinalStationMetres, Is.EqualTo(1.5d));
        Assert.That(result.WheelOutwardCrossSectionNormal, Is.EqualTo(P(1d, 0d)));
        Assert.That(result.RailOutwardCrossSectionNormal, Is.EqualTo(P(-1d, 0d)));
        Assert.That(result.WheelToRailCrossSectionDirection, Is.EqualTo(P(1d, 0d)));
    }

    [Test]
    public void Evaluate_AcceptsInclusiveLongitudinalEndpoint()
    {
        var result = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 2d), 3,
            P(1d, 0.5d), 1d);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.Valid));
    }

    [Test]
    public void Evaluate_RejectsStationOutsideEitherExtent()
    {
        var result = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d), 0d, 2d), 3,
            P(1d, 0.5d), 1.5d);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.LongitudinalStationOutsideExtent));
        Assert.That(result.WheelToRailCrossSectionDirection, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsCrossSectionInteriorOverlap()
    {
        var result = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 2d, 2d)), 1,
            Prism(Rectangle(1d, 1d, 3d, 3d)), 3,
            P(1.5d, 1.5d), 1d);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.CrossSectionsNotBoundaryTouching));
    }

    [Test]
    public void Evaluate_RejectsPointNotOnSelectedWheelEdge()
    {
        var result = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d)), 0,
            Prism(Rectangle(1d, 0d, 2d, 1d)), 3,
            P(1d, 0.5d), 1d);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.ContactPointNotOnBothSelectedEdges));
    }

    [Test]
    public void Evaluate_RejectsNonOpposingFeatures()
    {
        var result = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d)), 2,
            Prism(Rectangle(1d, 1d, 2d, 2d)), 3,
            P(1d, 1d), 1d);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.FeatureNormalsNotOpposed));
    }

    [Test]
    public void Evaluate_RejectsNonFiniteStationAndInvalidFeatureIndex()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d));
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailExtrudedMaterialContactNormalQuery.Evaluate(wheel, 1, rail, 3, P(1d, 0.5d), double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailExtrudedMaterialContactNormalQuery.Evaluate(wheel, 4, rail, 3, P(1d, 0.5d), 1d));
    }
}
