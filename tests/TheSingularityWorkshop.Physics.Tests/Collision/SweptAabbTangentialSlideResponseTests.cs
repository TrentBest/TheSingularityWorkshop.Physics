using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class SweptAabbTangentialSlideResponseTests
{
    private static AxisAlignedBounds Visitor => new(0, 0, 0, 1, 1, 1);

    [Test]
    public void ClearPathAchievesFullRequestedDisplacement()
    {
        var requested = new Vector3d(2, 3, 4);
        var result = SweptAabbTangentialSlideResponse.Resolve(Visitor, requested, []);
        Assert.That(result.Status, Is.EqualTo(SweptAabbTangentialSlideStatus.Completed));
        Assert.That(result.IsSupported, Is.True);
        Assert.That(result.AchievedDisplacement, Is.EqualTo(requested));
        Assert.That(result.TangentialCollisionEvidence, Is.Null);
    }

    [Test]
    public void ExistingWallContactAllowsTangentialMovementOnNextRequest()
    {
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(1, -2, -2, 2, 3, 3));
        var requested = new Vector3d(0, 2, 0);
        var result = SweptAabbTangentialSlideResponse.Resolve(Visitor, requested, [wall]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbTangentialSlideStatus.Completed));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(requested));
        Assert.That(result.InitialCollisionEvidence.Status, Is.EqualTo(SweptAabbQueryStatus.Clear));
    }

    [Test]
    public void SingleWallImpactPreservesClearTangentialRemainder()
    {
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -10, -2, 6, 10, 3));
        var requested = new Vector3d(10, 4, 0);
        var result = SweptAabbTangentialSlideResponse.Resolve(Visitor, requested, [wall]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbTangentialSlideStatus.SlidAlongSinglePlane));
        Assert.That(result.IsSupported, Is.True);
        Assert.That(result.AchievedDisplacement, Is.EqualTo(new Vector3d(4, 4, 0)));
        Assert.That(result.InitialCollisionEvidence.EarliestTimeOfImpactFraction, Is.EqualTo(0.4d).Within(1e-12));
        Assert.That(result.TangentialCollisionEvidence!.Status, Is.EqualTo(SweptAabbQueryStatus.Clear));
    }

    [Test]
    public void TangentialContinuationThatHitsAnotherObstacleIsUnsupported()
    {
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -10, -2, 6, 10, 3));
        var second = new StaticAabbObstacle("cross-wall", new AxisAlignedBounds(4.5, 4, -2, 5.5, 5, 3));
        var result = SweptAabbTangentialSlideResponse.Resolve(Visitor, new Vector3d(10, 4, 0), [wall, second]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbTangentialSlideStatus.UnsupportedSecondaryImpact));
        Assert.That(result.IsSupported, Is.False);
        Assert.That(result.AchievedDisplacement, Is.EqualTo(new Vector3d(4, 1.6, 0)));
        Assert.That(result.TangentialCollisionEvidence!.Status, Is.EqualTo(SweptAabbQueryStatus.Impact));
    }

    [Test]
    public void InitialOverlapRemainsUnsupported()
    {
        var overlap = new StaticAabbObstacle("overlap", new AxisAlignedBounds(0.5, 0, 0, 2, 2, 2));
        var result = SweptAabbTangentialSlideResponse.Resolve(Visitor, new Vector3d(1, 2, 0), [overlap]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbTangentialSlideStatus.UnsupportedInitialOverlap));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(Vector3d.Zero));
    }

    [Test]
    public void AmbiguousCornerRemainsUnsupported()
    {
        var corner = new StaticAabbObstacle("corner", new AxisAlignedBounds(5, 5, -2, 6, 6, 3));
        var result = SweptAabbTangentialSlideResponse.Resolve(Visitor, new Vector3d(10, 10, 0), [corner]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbTangentialSlideStatus.UnsupportedAmbiguousImpact));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(Vector3d.Zero));
    }

    [Test]
    public void PureNormalMotionStopsAtImpact()
    {
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -2, -2, 6, 3, 3));
        var result = SweptAabbTangentialSlideResponse.Resolve(Visitor, new Vector3d(10, 0, 0), [wall]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbTangentialSlideStatus.StoppedAtImpact));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(new Vector3d(4, 0, 0)));
    }
}
