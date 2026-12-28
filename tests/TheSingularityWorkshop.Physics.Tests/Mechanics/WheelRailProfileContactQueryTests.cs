using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailProfileContactQueryTests
{
    private static WheelRailCrossSectionProfile Profile(WheelRailProfileKind kind, params WheelRailProfilePoint[] points) =>
        new(kind, points);

    private static WheelRailProfileContactResult Evaluate(
        WheelRailCrossSectionProfile wheel,
        WheelRailCrossSectionProfile rail,
        double tolerance = 1e-9d) =>
        WheelRailProfileContactQuery.Evaluate(
            wheel, new WheelRailProfilePlacement(0d, 0d, 0d, 0d),
            rail, new WheelRailProfilePlacement(0d, 0d, 0d, 0d), tolerance);

    [Test]
    public void Evaluate_ClassifiesSeparatedParallelProfilesAndReturnsGap()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(-0.5d, 1d), new(0.5d, 1d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(-0.5d, 0d), new(0.5d, 0d));

        var result = Evaluate(wheel, rail);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Separated));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(1d).Within(1e-12d));
        Assert.That(result.WheelPoint.VerticalMetres, Is.EqualTo(1d).Within(1e-12d));
        Assert.That(result.RailPoint.VerticalMetres, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.EquallyClosestPairs, Is.Not.Empty);
    }

    [Test]
    public void Evaluate_PreservesAllDistinctEquallyClosestWitnessPairs()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(-1d, 0d), new(2d, 0d), new(2d, 2d), new(-1d, 2d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(-0.5d, 1d), new(0.5d, 1d));

        var result = Evaluate(wheel, rail);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Separated));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(1d).Within(1e-12d));
        Assert.That(result.EquallyClosestPairs.Count, Is.GreaterThanOrEqualTo(4));
        Assert.That(result.EquallyClosestPairs.Select(pair => pair.WheelSegmentIndex).Distinct(),
            Is.EquivalentTo(new[] { 0, 2 }));
        Assert.That(result.EquallyClosestPairs.Select(pair => pair.RailSegmentIndex).Distinct(),
            Is.EquivalentTo(new[] { 0 }));
        Assert.That(result.EquallyClosestPairs.All(pair => Math.Abs(pair.DistanceMetres - 1d) <= 1e-12d), Is.True);
    }

    [Test]
    public void Evaluate_ClassifiesNearProfilesAsTouchingWithinTolerance()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(-0.5d, 0.001d), new(0.5d, 0.001d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(-0.5d, 0d), new(0.5d, 0d));

        var result = Evaluate(wheel, rail, 0.001d);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Touching));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(0.001d).Within(1e-12d));
    }

    [Test]
    public void Evaluate_DoesNotTreatDiagonalNearMissAsTouchingWhenEuclideanGapExceedsTolerance()
    {
        const double tolerance = 0.001d;
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(0d, 0d), new(1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(1.0008d, 0.0008d), new(1.0018d, 0.0008d));

        var result = Evaluate(wheel, rail, tolerance);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Separated));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(Math.Sqrt(0.0008d * 0.0008d * 2d)).Within(1e-12d));
    }

    [Test]
    public void Evaluate_ClassifiesProperSegmentCrossingAsIntersecting()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(-1d, 0d), new(1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(0d, -1d), new(0d, 1d));

        var result = Evaluate(wheel, rail);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Intersecting));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(0d));
        Assert.That(result.WheelPoint.LateralMetres, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.WheelPoint.VerticalMetres, Is.EqualTo(0d).Within(1e-12d));
    }

    [Test]
    public void Evaluate_ClassifiesSharedEndpointAsTouching()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(0d, 0d), new(1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(0d, 0d), new(0d, 1d));

        var result = Evaluate(wheel, rail);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Touching));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(0d));
    }

    [Test]
    public void Evaluate_ClassifiesCollinearOverlapAsIntersecting()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(0d, 0d), new(2d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(1d, 0d), new(3d, 0d));

        var result = Evaluate(wheel, rail);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Intersecting));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(0d));
        Assert.That(result.WheelPoint.LateralMetres, Is.EqualTo(1.5d).Within(1e-12d));
    }

    [Test]
    public void Evaluate_UsesPlacementOffsetsAndRoll()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(-0.5d, 0d), new(0.5d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(0.5d, 1d), new(0.5d, 2d));
        var result = WheelRailProfileContactQuery.Evaluate(
            wheel, new WheelRailProfilePlacement(0d, 0d, 1d, 0d),
            rail, new WheelRailProfilePlacement(0d, 0d, 0d, 0d), 1e-9d);

        Assert.That(result.Relationship, Is.EqualTo(WheelRailProfileRelationship.Touching));
        Assert.That(result.MinimumDistanceMetres, Is.EqualTo(0d));
    }

    [Test]
    public void Evaluate_RejectsPlacementTransformThatOverflowsTrackLocalCoordinates()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(double.MaxValue, 0d), new(double.MaxValue / 2d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(0d, 1d), new(1d, 1d));

        Assert.Throws<InvalidOperationException>(() =>
            WheelRailProfileContactQuery.Evaluate(
                wheel, new WheelRailProfilePlacement(0d, double.MaxValue, 0d, 0d),
                rail, new WheelRailProfilePlacement(0d, 0d, 0d, 0d), 1e-9d));
    }

    [Test]
    public void Evaluate_RejectsPlacedSegmentsWhoseSquaredLengthUnderflows()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(0d, 0d), new(1e-200d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(0d, 1d), new(1e-200d, 1d));

        Assert.Throws<InvalidOperationException>(() => Evaluate(wheel, rail));
    }

    [Test]
    public void Evaluate_RejectsWrongProfileKindsAndInvalidTolerance()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel, new(0d, 0d), new(1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail, new(0d, 1d), new(1d, 1d));
        var wrongFirst = Profile(WheelRailProfileKind.Rail, new(0d, 0d), new(1d, 0d));
        var wrongSecond = Profile(WheelRailProfileKind.Wheel, new(0d, 1d), new(1d, 1d));
        var placement = new WheelRailProfilePlacement(0d, 0d, 0d, 0d);

        Assert.Throws<ArgumentException>(() =>
            WheelRailProfileContactQuery.Evaluate(wrongFirst, placement, rail, placement, 0d));
        Assert.Throws<ArgumentException>(() =>
            WheelRailProfileContactQuery.Evaluate(wheel, placement, wrongSecond, placement, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(wheel, rail, -1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Evaluate(wheel, rail, double.NaN));
    }
}
