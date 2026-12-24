using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailContactNormalQueryTests
{
    private static WheelRailCrossSectionProfile Profile(WheelRailProfileKind kind, params WheelRailProfilePoint[] points) =>
        new(kind, points);

    private static WheelRailContactNormalResult Estimate(
        WheelRailCrossSectionProfile wheel,
        WheelRailCrossSectionProfile rail,
        double wheelHeight,
        double railHeight)
    {
        var wheelPlacement = new WheelRailProfilePlacement(0d, 0d, wheelHeight, 0d);
        var railPlacement = new WheelRailProfilePlacement(0d, 0d, railHeight, 0d);
        var contact = WheelRailProfileContactQuery.Evaluate(wheel, wheelPlacement, rail, railPlacement, 1e-9d);
        return WheelRailContactNormalQuery.Evaluate(contact, wheel, wheelPlacement, rail, railPlacement);
    }

    [Test]
    public void Evaluate_NonzeroToleranceGapReturnsDirectedWheelToRailDirection()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel, new(-1d, 0d), new(1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail, new(-1d, 0d), new(1d, 0d));

        var result = Estimate(wheel, rail, 0.001d, 0d);

        Assert.That(result.Status, Is.EqualTo(WheelRailContactNormalStatus.GapDirection));
        Assert.That(result.IsOriented, Is.True);
        Assert.That(result.Direction!.Value.X, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.Direction!.Value.Y, Is.EqualTo(-1d).Within(1e-12d));
    }

    [Test]
    public void Evaluate_InteriorProjectionPreservesWheelToRailWitnessOrdering()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel, new(-1d, 1d), new(1d, 1d));
        var rail = Profile(WheelRailProfileKind.Rail, new(0d, -1d), new(0d, 0d));

        var result = Estimate(wheel, rail, 0d, 0d);

        Assert.That(result.Status, Is.EqualTo(WheelRailContactNormalStatus.GapDirection));
        Assert.That(result.Direction!.Value.X, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.Direction!.Value.Y, Is.EqualTo(-1d).Within(1e-12d));
    }

    [Test]
    public void Evaluate_ConflictingEquallyClosestGapDirectionsAreAmbiguous()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(-1d, 0d), new(2d, 0d), new(2d, 2d), new(-1d, 2d));
        var rail = Profile(WheelRailProfileKind.Rail,
            new(-0.5d, 1d), new(0.5d, 1d));

        var result = Estimate(wheel, rail, 0d, 0d);

        Assert.That(result.Status, Is.EqualTo(WheelRailContactNormalStatus.Ambiguous));
        Assert.That(result.Direction, Is.Null);
        Assert.That(result.IsOriented, Is.False);
    }

    [Test]
    public void Evaluate_ParallelInteriorZeroGapReturnsUnorientedNormalAxis()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel, new(-1d, 0d), new(0d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail, new(0d, 0d), new(1d, 0d));

        var result = Estimate(wheel, rail, 0d, 0d);

        Assert.That(result.Status, Is.EqualTo(WheelRailContactNormalStatus.UniqueUnorientedAxis));
        Assert.That(result.IsOriented, Is.False);
        Assert.That(result.Direction!.Value.X, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(result.Direction!.Value.Y, Is.EqualTo(1d).Within(1e-12d));
    }

    [Test]
    public void Evaluate_ReversingProfilePointOrderDoesNotReverseUnorientedAxis()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel, new(0d, 0d), new(-1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail, new(1d, 0d), new(0d, 0d));

        var result = Estimate(wheel, rail, 0d, 0d);

        Assert.That(result.Status, Is.EqualTo(WheelRailContactNormalStatus.UniqueUnorientedAxis));
        Assert.That(result.Direction!.Value.Y, Is.EqualTo(1d).Within(1e-12d));
    }

    [Test]
    public void Evaluate_CornerWitnessIsAmbiguous()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel,
            new(-1d, 0d), new(0d, 0d), new(0d, 1d));
        var rail = Profile(WheelRailProfileKind.Rail, new(0d, 0d), new(1d, 0d));

        var result = Estimate(wheel, rail, 0d, 0d);

        Assert.That(result.Status, Is.EqualTo(WheelRailContactNormalStatus.Ambiguous));
        Assert.That(result.Direction, Is.Null);
    }

    [Test]
    public void Evaluate_NonparallelClosestSegmentsAreAmbiguous()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel, new(-1d, 0d), new(1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail, new(0d, -1d), new(0d, 1d));

        var result = Estimate(wheel, rail, 0d, 0d);

        Assert.That(result.Status, Is.EqualTo(WheelRailContactNormalStatus.Unavailable));
    }

    [Test]
    public void Evaluate_RejectsInvalidTolerances()
    {
        var wheel = Profile(WheelRailProfileKind.Wheel, new(-1d, 0d), new(1d, 0d));
        var rail = Profile(WheelRailProfileKind.Rail, new(-1d, 0d), new(1d, 0d));
        var placement = new WheelRailProfilePlacement(0d, 0d, 0d, 0d);
        var contact = WheelRailProfileContactQuery.Evaluate(wheel, placement, rail, placement, 0d);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailContactNormalQuery.Evaluate(contact, wheel, placement, rail, placement, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailContactNormalQuery.Evaluate(contact, wheel, placement, rail, placement, 1e-10d, -1d));
    }
}
