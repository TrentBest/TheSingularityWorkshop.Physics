using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailExtrudedMaterialContactSpanQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(double left, double bottom, double right, double top) =>
        new([P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailExtrudedMaterialRegion3D Prism(
        WheelRailClosedMaterialRegion2D region, double start, double end) =>
        new(region, new WheelRailLongitudinalExtent(start, end));

    [Test]
    public void Evaluate_ReturnsSharedPositiveLengthWitnessSpan()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 3d);
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 4d);

        var result = WheelRailExtrudedMaterialContactSpanQuery.Evaluate(
            wheel, 1, rail, 3, P(1d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactSpanStatus.Valid));
        Assert.That(result.LongitudinalStartMetres, Is.EqualTo(1d));
        Assert.That(result.LongitudinalEndMetres, Is.EqualTo(3d));
        Assert.That(result.WheelOutwardCrossSectionNormal, Is.EqualTo(P(1d, 0d)));
        Assert.That(result.RailOutwardCrossSectionNormal, Is.EqualTo(P(-1d, 0d)));
        Assert.That(result.WheelToRailCrossSectionDirection, Is.EqualTo(P(1d, 0d)));
        Assert.That(result.CrossSectionEvidenceStatus, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.Valid));
    }

    [Test]
    public void Evaluate_RejectsSeparatedLongitudinalExtents()
    {
        var result = WheelRailExtrudedMaterialContactSpanQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d), 2d, 3d), 3,
            P(1d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactSpanStatus.LongitudinalExtentsSeparated));
        Assert.That(result.LongitudinalStartMetres, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsSingleStationEndpointTouch()
    {
        var result = WheelRailExtrudedMaterialContactSpanQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 2d), 3,
            P(1d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactSpanStatus.LongitudinalOverlapHasZeroLength));
    }

    [Test]
    public void Evaluate_RejectsInvalidCrossSectionWitnessAndPreservesReason()
    {
        var result = WheelRailExtrudedMaterialContactSpanQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 2d), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 3d), 3,
            P(1d, 2d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedMaterialContactSpanStatus.CrossSectionEvidenceUnavailable));
        Assert.That(result.CrossSectionEvidenceStatus,
            Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.ContactPointNotOnBothSelectedEdges));
        Assert.That(result.LongitudinalStartMetres, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsInvalidIndicesWhenIntervalsOverlap()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 2d);
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 3d);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailExtrudedMaterialContactSpanQuery.Evaluate(wheel, 4, rail, 3, P(1d, 0.5d)));
    }

    [Test]
    public void Evaluate_RejectsNullPrism()
    {
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d), 1d, 3d);
        Assert.Throws<ArgumentNullException>(() =>
            WheelRailExtrudedMaterialContactSpanQuery.Evaluate(null!, 1, rail, 3, P(1d, 0.5d)));
    }
}
