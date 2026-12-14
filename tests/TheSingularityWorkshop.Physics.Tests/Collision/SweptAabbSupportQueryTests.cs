using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class SweptAabbSupportQueryTests
{
    private static AxisAlignedBounds Visitor => new(0, 1, 0, 1, 3, 1);

    [Test]
    public void TouchingFloorIsSupportedAtZeroGap()
    {
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -1, -5, 5, 1, 5));
        var result = SweptAabbSupportQuery.Observe(Visitor, [floor]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbSupportStatus.Supported));
        Assert.That(result.IsSupported, Is.True);
        Assert.That(result.SupportingObstacleIds, Is.EqualTo(new[] { "floor" }));
        Assert.That(result.VerticalGapMetres, Is.EqualTo(0d));
    }

    [Test]
    public void SmallGapWithinCallerLimitIsReportedWithoutMovingVisitor()
    {
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -1, -5, 5, 0.95, 5));
        var result = SweptAabbSupportQuery.Observe(Visitor, [floor], 0.1);
        Assert.That(result.Status, Is.EqualTo(SweptAabbSupportStatus.Supported));
        Assert.That(result.VerticalGapMetres, Is.EqualTo(0.05).Within(1e-12));
        Assert.That(result.MaximumSeparationMetres, Is.EqualTo(0.1));
    }

    [Test]
    public void SurfaceOutsideMaximumGapIsNotSupport()
    {
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -1, -5, 5, 0.5, 5));
        var result = SweptAabbSupportQuery.Observe(Visitor, [floor], 0.1);
        Assert.That(result.Status, Is.EqualTo(SweptAabbSupportStatus.UnsupportedNoSupport));
        Assert.That(result.VerticalGapMetres, Is.Null);
    }

    [Test]
    public void FootprintEdgeTouchWithoutPositiveAreaIsNotSupport()
    {
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(1, -1, -5, 5, 1, 5));
        var result = SweptAabbSupportQuery.Observe(Visitor, [floor]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbSupportStatus.UnsupportedNoSupport));
    }

    [Test]
    public void AdjacentCoplanarSurfacesAreReturnedInStableOrder()
    {
        var right = new StaticAabbObstacle("z-right", new AxisAlignedBounds(0.5, -1, 0, 2, 1, 1));
        var left = new StaticAabbObstacle("a-left", new AxisAlignedBounds(-2, -1, 0, 0.5, 1, 1));
        var result = SweptAabbSupportQuery.Observe(Visitor, [right, left]);
        Assert.That(result.SupportingObstacleIds, Is.EqualTo(new[] { "a-left", "z-right" }));
        Assert.That(result.VerticalGapMetres, Is.EqualTo(0d));
    }

    [Test]
    public void NearestOfDifferentHeightSurfacesIsSelected()
    {
        var lower = new StaticAabbObstacle("lower", new AxisAlignedBounds(-2, -1, -2, 2, 0.5, 2));
        var upper = new StaticAabbObstacle("upper", new AxisAlignedBounds(-2, -1, -2, 2, 0.9, 2));
        var result = SweptAabbSupportQuery.Observe(Visitor, [lower, upper], 1);
        Assert.That(result.SupportingObstacleIds, Is.EqualTo(new[] { "upper" }));
        Assert.That(result.VerticalGapMetres, Is.EqualTo(0.1).Within(1e-12));
    }

    [Test]
    public void NearEqualSupportHeightsWithinOneNanometreTieToleranceAreReturnedTogether()
    {
        var exact = new StaticAabbObstacle("exact", new AxisAlignedBounds(-2, -1, -2, 0.5, 1, 2));
        var near = new StaticAabbObstacle("near", new AxisAlignedBounds(0.5, -1, -2, 2, 0.9999999995, 2));
        var result = SweptAabbSupportQuery.Observe(Visitor, [near, exact], 1e-9);

        Assert.That(result.SupportingObstacleIds, Is.EqualTo(new[] { "exact", "near" }));
        Assert.That(result.VerticalGapMetres, Is.EqualTo(0d));
    }

    [Test]
    public void SupportHeightOutsideOneNanometreTieToleranceIsExcluded()
    {
        var exact = new StaticAabbObstacle("exact", new AxisAlignedBounds(-2, -1, -2, 0.5, 1, 2));
        var lower = new StaticAabbObstacle("lower", new AxisAlignedBounds(0.5, -1, -2, 2, 0.999999998, 2));
        var result = SweptAabbSupportQuery.Observe(Visitor, [lower, exact], 1e-8);

        Assert.That(result.SupportingObstacleIds, Is.EqualTo(new[] { "exact" }));
        Assert.That(result.VerticalGapMetres, Is.EqualTo(0d));
    }

    [Test]
    public void PositiveVolumeInitialOverlapIsExplicitlyUnsupported()
    {
        var intersecting = new StaticAabbObstacle("intersecting", new AxisAlignedBounds(0.2, 0.5, 0.2, 0.8, 1.5, 0.8));
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -1, -5, 5, 1, 5));
        var result = SweptAabbSupportQuery.Observe(Visitor, [floor, intersecting], 0.1);
        Assert.That(result.Status, Is.EqualTo(SweptAabbSupportStatus.UnsupportedInitialOverlap));
        Assert.That(result.InitialOverlapObstacleIds, Is.EqualTo(new[] { "intersecting" }));
        Assert.That(result.SupportingObstacleIds, Is.Empty);
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(-0.01)]
    public void InvalidMaximumSeparationIsRejected(double maximumSeparation)
    {
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -1, -5, 5, 1, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SweptAabbSupportQuery.Observe(Visitor, [floor], maximumSeparation));
    }

    [Test]
    public void DuplicateObstacleIdsAreRejected()
    {
        var first = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -1, -5, 5, 1, 5));
        var second = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -2, -5, 5, 0, 5));
        Assert.Throws<ArgumentException>(() => SweptAabbSupportQuery.Observe(Visitor, [first, second]));
    }
}
