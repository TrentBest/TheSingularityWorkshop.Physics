using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailMaterialContactNormalQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(
        double left, double bottom, double right, double top) =>
        new(
            [P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailPlacedMaterialRegion2D Place(
        WheelRailClosedMaterialRegion2D region,
        double longitudinal = 0d) =>
        new WheelRailProfilePlacement(longitudinal, 0d, 0d, 0d)
            .ToTrackLocalCrossSection(region);

    [Test]
    public void Evaluate_ReturnsOrientedNormalForOpposingSharedEdges()
    {
        var wheel = Place(Rectangle(0d, 0d, 1d, 1d));
        var rail = Place(Rectangle(1d, 0d, 2d, 1d));

        var result = WheelRailMaterialContactNormalQuery.Evaluate(
            wheel, 1, rail, 3, P(1d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailMaterialContactNormalStatus.Valid));
        Assert.That(result.WheelOutwardNormal, Is.EqualTo(P(1d, 0d)));
        Assert.That(result.RailOutwardNormal, Is.EqualTo(P(-1d, 0d)));
        Assert.That(result.WheelToRailDirection, Is.EqualTo(P(1d, 0d)));
    }

    [Test]
    public void Evaluate_RejectsDifferentLongitudinalStations()
    {
        var wheel = Place(Rectangle(0d, 0d, 1d, 1d), longitudinal: 0d);
        var rail = Place(Rectangle(1d, 0d, 2d, 1d), longitudinal: 0.001d);

        var result = WheelRailMaterialContactNormalQuery.Evaluate(
            wheel, 1, rail, 3, P(1d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailMaterialContactNormalStatus.DifferentLongitudinalStation));
        Assert.That(result.WheelToRailDirection, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsPointNotOnBothSelectedEdges()
    {
        var wheel = Place(Rectangle(0d, 0d, 1d, 1d));
        var rail = Place(Rectangle(1d, 0d, 2d, 1d));

        var result = WheelRailMaterialContactNormalQuery.Evaluate(
            wheel, 0, rail, 3, P(1d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailMaterialContactNormalStatus.ContactPointNotOnBothSelectedEdges));
        Assert.That(result.WheelOutwardNormal, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsNonOpposingCornerFeaturesInsteadOfChoosingOneNormal()
    {
        var wheel = Place(Rectangle(0d, 0d, 1d, 1d));
        var rail = Place(Rectangle(1d, 1d, 2d, 2d));

        var result = WheelRailMaterialContactNormalQuery.Evaluate(
            wheel, 2, rail, 3, P(1d, 1d));

        Assert.That(result.Status, Is.EqualTo(WheelRailMaterialContactNormalStatus.FeatureNormalsNotOpposed));
        Assert.That(result.WheelToRailDirection, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsInteriorOverlap()
    {
        var wheel = Place(Rectangle(0d, 0d, 2d, 2d));
        var rail = Place(Rectangle(1d, 1d, 3d, 3d));

        var result = WheelRailMaterialContactNormalQuery.Evaluate(
            wheel, 1, rail, 3, P(1.5d, 1.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailMaterialContactNormalStatus.RegionsNotBoundaryTouching));
        Assert.That(result.WheelToRailDirection, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsInvalidWheelEdgeIndexBeforeRelationshipClassification()
    {
        var wheel = Place(Rectangle(0d, 0d, 1d, 1d));
        var rail = Place(Rectangle(3d, 0d, 4d, 1d));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailMaterialContactNormalQuery.Evaluate(
                wheel, 4, rail, 3, P(1d, 0.5d)));
    }

    [Test]
    public void Evaluate_RejectsInvalidRailEdgeIndexEvenAtDifferentLongitudinalStation()
    {
        var wheel = Place(Rectangle(0d, 0d, 1d, 1d), longitudinal: 0d);
        var rail = Place(Rectangle(1d, 0d, 2d, 1d), longitudinal: 0.001d);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailMaterialContactNormalQuery.Evaluate(
                wheel, 1, rail, -1, P(1d, 0.5d)));
    }

    [Test]
    public void Evaluate_RejectsInvalidAngularTolerance()
    {
        var wheel = Place(Rectangle(0d, 0d, 1d, 1d));
        var rail = Place(Rectangle(1d, 0d, 2d, 1d));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailMaterialContactNormalQuery.Evaluate(
                wheel, 1, rail, 3, P(1d, 0.5d), angularTolerance: 1d));
    }
}
