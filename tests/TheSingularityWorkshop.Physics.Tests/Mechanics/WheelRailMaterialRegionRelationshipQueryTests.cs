using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailMaterialRegionRelationshipQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(
        double left, double bottom, double right, double top) =>
        new(
            [P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailPlacedMaterialRegion2D Place(
        WheelRailClosedMaterialRegion2D region,
        double longitudinal = 0d,
        double lateral = 0d,
        double vertical = 0d,
        double roll = 0d) =>
        new WheelRailProfilePlacement(longitudinal, lateral, vertical, roll)
            .ToTrackLocalCrossSection(region);

    [Test]
    public void Classify_ReturnsSeparatedForDisjointRegions()
    {
        var first = Place(Rectangle(0d, 0d, 1d, 1d));
        var second = Place(Rectangle(2d, 0d, 3d, 1d));

        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailMaterialRegionRelationship.Separated));
    }

    [Test]
    public void Classify_ReturnsBoundaryTouchingForSharedEdge()
    {
        var first = Place(Rectangle(0d, 0d, 1d, 1d));
        var second = Place(Rectangle(1d, 0d, 2d, 1d));

        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailMaterialRegionRelationship.BoundaryTouching));
    }

    [Test]
    public void Classify_ReturnsBoundaryTouchingForSingleSharedVertex()
    {
        var first = Place(Rectangle(0d, 0d, 1d, 1d));
        var second = Place(Rectangle(1d, 1d, 2d, 2d));

        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailMaterialRegionRelationship.BoundaryTouching));
    }

    [Test]
    public void Classify_ReturnsInteriorOverlapForCrossingBoundaries()
    {
        var first = Place(Rectangle(0d, 0d, 2d, 2d));
        var second = Place(Rectangle(1d, 1d, 3d, 3d));

        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailMaterialRegionRelationship.InteriorOverlap));
    }

    [Test]
    public void Classify_ReturnsInteriorOverlapForStrictContainment()
    {
        var outer = Place(Rectangle(0d, 0d, 4d, 4d));
        var inner = Place(Rectangle(1d, 1d, 2d, 2d));

        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(outer, inner),
            Is.EqualTo(WheelRailMaterialRegionRelationship.InteriorOverlap));
        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(inner, outer),
            Is.EqualTo(WheelRailMaterialRegionRelationship.InteriorOverlap));
    }

    [Test]
    public void Classify_ReturnsInteriorOverlapForCoincidentBoundaries()
    {
        var vertices = new[] { P(0d, 0d), P(2d, 0d), P(2d, 2d), P(0d, 2d) };
        var first = Place(new WheelRailClosedMaterialRegion2D(vertices, P(1d, 1d)));
        var second = Place(new WheelRailClosedMaterialRegion2D(vertices.Reverse(), P(1d, 1d)));

        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailMaterialRegionRelationship.InteriorOverlap));
    }

    [Test]
    public void Classify_RejectsCrossSectionComparisonAtDifferentLongitudinalStations()
    {
        var region = Rectangle(0d, 0d, 1d, 1d);
        var first = Place(region, longitudinal: 0d);
        var second = Place(region, longitudinal: 0.001d);

        Assert.That(
            WheelRailMaterialRegionRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailMaterialRegionRelationship.DifferentLongitudinalStation));
    }

    [Test]
    public void ToTrackLocalCrossSection_AppliesRollAndOffsetsToBoundaryAndWitness()
    {
        var source = Rectangle(0d, 0d, 2d, 2d);
        var placed = new WheelRailProfilePlacement(
            longitudinalOffsetMetres: 3d,
            lateralOffsetMetres: 5d,
            verticalOffsetMetres: 7d,
            rollRadians: Math.PI / 2d).ToTrackLocalCrossSection(source);

        Assert.That(placed.LongitudinalOffsetMetres, Is.EqualTo(3d));
        Assert.That(placed.Region.Vertices[0].X, Is.EqualTo(5d).Within(1e-12d));
        Assert.That(placed.Region.Vertices[0].Y, Is.EqualTo(7d).Within(1e-12d));
        Assert.That(placed.Region.Vertices[1].X, Is.EqualTo(5d).Within(1e-12d));
        Assert.That(placed.Region.Vertices[1].Y, Is.EqualTo(5d).Within(1e-12d));
        Assert.That(placed.Region.InteriorWitness.X, Is.EqualTo(6d).Within(1e-12d));
        Assert.That(placed.Region.InteriorWitness.Y, Is.EqualTo(6d).Within(1e-12d));
        Assert.That(
            placed.Region.Locate(P(6d, 6d)),
            Is.EqualTo(WheelRailMaterialRegionPointLocation.Inside));
    }

    [Test]
    public void Classify_RejectsNullRegions()
    {
        var region = Place(Rectangle(0d, 0d, 1d, 1d));

        Assert.Throws<ArgumentNullException>(() =>
            WheelRailMaterialRegionRelationshipQuery.Classify(null!, region));
        Assert.Throws<ArgumentNullException>(() =>
            WheelRailMaterialRegionRelationshipQuery.Classify(region, null!));
    }
}
