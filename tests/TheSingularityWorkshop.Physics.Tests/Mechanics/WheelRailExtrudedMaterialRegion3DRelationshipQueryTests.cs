using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailExtrudedMaterialRegion3DRelationshipQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(
        double left, double bottom, double right, double top) =>
        new(
            [P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P(left / 2d + right / 2d, bottom / 2d + top / 2d));

    private static WheelRailExtrudedMaterialRegion3D Prism(
        WheelRailClosedMaterialRegion2D crossSection,
        double start = 0d,
        double end = 1d) =>
        new(crossSection, new WheelRailLongitudinalExtent(start, end));

    [Test]
    public void Classify_ReturnsInteriorOverlapWhenBothFactorsOverlapInTheirInteriors()
    {
        var first = Prism(Rectangle(0d, 0d, 2d, 2d), 0d, 3d);
        var second = Prism(Rectangle(1d, 1d, 3d, 3d), 1d, 4d);

        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.InteriorOverlap));
        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(second, first),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.InteriorOverlap));
    }

    [Test]
    public void Classify_ReturnsSeparatedWhenLongitudinalIntervalsHaveAGap()
    {
        var first = Prism(Rectangle(0d, 0d, 2d, 2d), 0d, 1d);
        var second = Prism(Rectangle(0d, 0d, 2d, 2d), 1.001d, 2d);

        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.Separated));
    }

    [Test]
    public void Classify_ReturnsSeparatedWhenCrossSectionsAreDisjoint()
    {
        var first = Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 2d);
        var second = Prism(Rectangle(2d, 0d, 3d, 1d), 0.5d, 1.5d);

        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.Separated));
    }

    [Test]
    public void Classify_ReturnsBoundaryTouchingWhenOnlyLongitudinalEndpointsMeet()
    {
        var section = Rectangle(0d, 0d, 2d, 2d);
        var first = Prism(section, 0d, 1d);
        var second = Prism(section, 1d, 2d);

        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.BoundaryTouching));
    }

    [Test]
    public void Classify_ReturnsBoundaryTouchingWhenCrossSectionBoundariesMeet()
    {
        var first = Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 2d);
        var second = Prism(Rectangle(1d, 0d, 2d, 1d), 0.5d, 1.5d);

        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.BoundaryTouching));
    }

    [Test]
    public void Classify_ReturnsInteriorOverlapForContainedCrossSectionAndExtent()
    {
        var outer = Prism(Rectangle(0d, 0d, 4d, 4d), 0d, 4d);
        var inner = Prism(Rectangle(1d, 1d, 2d, 2d), 1d, 2d);

        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(outer, inner),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.InteriorOverlap));
    }

    [Test]
    public void Classify_ReturnsSeparatedWhenOneFactorIsSeparatedEvenIfTheOtherOverlaps()
    {
        var first = Prism(Rectangle(0d, 0d, 2d, 2d), 0d, 1d);
        var second = Prism(Rectangle(1d, 1d, 3d, 3d), 1.001d, 2d);

        Assert.That(
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(first, second),
            Is.EqualTo(WheelRailExtrudedMaterialRegion3DRelationship.Separated));
    }

    [Test]
    public void Constructor_RejectsNullComponents()
    {
        var extent = new WheelRailLongitudinalExtent(0d, 1d);
        var section = Rectangle(0d, 0d, 1d, 1d);

        Assert.Throws<ArgumentNullException>(() =>
            new WheelRailExtrudedMaterialRegion3D(null!, extent));
        Assert.Throws<ArgumentNullException>(() =>
            new WheelRailExtrudedMaterialRegion3D(section, null!));
    }

    [Test]
    public void Classify_RejectsNullPrisms()
    {
        var prism = Prism(Rectangle(0d, 0d, 1d, 1d));

        Assert.Throws<ArgumentNullException>(() =>
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(null!, prism));
        Assert.Throws<ArgumentNullException>(() =>
            WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify(prism, null!));
    }
}
