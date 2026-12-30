using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailExtrudedEndCapContactQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(double left, double bottom, double right, double top) =>
        new([P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailExtrudedMaterialRegion3D Prism(
        WheelRailClosedMaterialRegion2D region, double start, double end) =>
        new(region, new WheelRailLongitudinalExtent(start, end));

    [Test]
    public void Evaluate_ValidatesOpposedEndCapsAtSharedStation()
    {
        var wheel = Prism(Rectangle(0d, 0d, 2d, 2d), 0d, 1d);
        var rail = Prism(Rectangle(1d, 1d, 3d, 3d), 1d, 2d);

        var result = WheelRailExtrudedEndCapContactQuery.Evaluate(
            wheel, WheelRailExtrudedEndFace.End,
            rail, WheelRailExtrudedEndFace.Start, P(1.5d, 1.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedEndCapContactStatus.Valid));
        Assert.That(result.LongitudinalStationMetres, Is.EqualTo(1d));
        Assert.That(result.WheelEndCapOutwardLongitudinalNormal, Is.EqualTo(1d));
        Assert.That(result.RailEndCapOutwardLongitudinalNormal, Is.EqualTo(-1d));
        Assert.That(result.WheelToRailLongitudinalDirection, Is.EqualTo(1d));
        Assert.That(result.CrossSectionPoint, Is.EqualTo(P(1.5d, 1.5d)));
    }

    [Test]
    public void Evaluate_AcceptsBoundaryPointAndReverseEndOrder()
    {
        var result = WheelRailExtrudedEndCapContactQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 1d, 2d), WheelRailExtrudedEndFace.Start,
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), WheelRailExtrudedEndFace.End,
            P(0d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedEndCapContactStatus.Valid));
        Assert.That(result.WheelToRailLongitudinalDirection, Is.EqualTo(-1d));
    }

    [Test]
    public void Evaluate_RejectsDifferentEndCapStations()
    {
        var result = WheelRailExtrudedEndCapContactQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), WheelRailExtrudedEndFace.End,
            Prism(Rectangle(0d, 0d, 1d, 1d), 1.001d, 2d), WheelRailExtrudedEndFace.Start,
            P(0.5d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedEndCapContactStatus.EndCapsAtDifferentStations));
    }

    [Test]
    public void Evaluate_RejectsSameDirectionEndCapNormals()
    {
        var result = WheelRailExtrudedEndCapContactQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), WheelRailExtrudedEndFace.End,
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), WheelRailExtrudedEndFace.End,
            P(0.5d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedEndCapContactStatus.EndCapNormalsNotOpposed));
    }

    [Test]
    public void Evaluate_RejectsPointOutsideEitherEndCapPolygon()
    {
        var result = WheelRailExtrudedEndCapContactQuery.Evaluate(
            Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d), WheelRailExtrudedEndFace.End,
            Prism(Rectangle(2d, 0d, 3d, 1d), 1d, 2d), WheelRailExtrudedEndFace.Start,
            P(0.5d, 0.5d));

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedEndCapContactStatus.PointOutsideEndCapIntersection));
    }

    [Test]
    public void Evaluate_RejectsNullAndInvalidEndSelection()
    {
        var prism = Prism(Rectangle(0d, 0d, 1d, 1d), 0d, 1d);
        Assert.Throws<ArgumentNullException>(() => WheelRailExtrudedEndCapContactQuery.Evaluate(
            null!, WheelRailExtrudedEndFace.End, prism, WheelRailExtrudedEndFace.Start, P(0.5d, 0.5d)));
        Assert.Throws<ArgumentOutOfRangeException>(() => WheelRailExtrudedEndCapContactQuery.Evaluate(
            prism, (WheelRailExtrudedEndFace)9, prism, WheelRailExtrudedEndFace.Start, P(0.5d, 0.5d)));
    }
}
