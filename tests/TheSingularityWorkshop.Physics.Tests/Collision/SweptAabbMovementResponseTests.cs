using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class SweptAabbMovementResponseTests
{
    private static AxisAlignedBounds Visitor => new(0, 0, 0, 1, 1, 1);

    [Test]
    public void ClearPathAchievesFullRequestedDisplacement()
    {
        var requested = new Vector3d(2, -3, 4);
        var result = SweptAabbMovementResponse.Resolve(Visitor, requested, []);
        Assert.That(result.Status, Is.EqualTo(SweptAabbMovementStatus.Completed));
        Assert.That(result.IsSupported, Is.True);
        Assert.That(result.RequestedDisplacement, Is.EqualTo(requested));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(requested));
    }

    [Test]
    public void SingleUnambiguousImpactStopsAtFirstContact()
    {
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -2, -2, 6, 3, 3));
        var requested = new Vector3d(10, 0, 0);
        var result = SweptAabbMovementResponse.Resolve(Visitor, requested, [wall]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbMovementStatus.StoppedAtImpact));
        Assert.That(result.IsSupported, Is.True);
        Assert.That(result.RequestedDisplacement, Is.EqualTo(requested));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(new Vector3d(4, 0, 0)));
        Assert.That(result.CollisionEvidence.Impacts.Single().Normal, Is.EqualTo(new Vector3d(-1, 0, 0)));
    }

    [Test]
    public void TouchingAndMovingIntoWallStopsAtZero()
    {
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(1, -2, -2, 2, 3, 3));
        var result = SweptAabbMovementResponse.Resolve(Visitor, new Vector3d(1, 0, 0), [wall]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbMovementStatus.StoppedAtImpact));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(Vector3d.Zero));
        Assert.That(result.CollisionEvidence.EarliestTimeOfImpactFraction, Is.EqualTo(0d));
    }

    [Test]
    public void InitialOverlapIsUnsupportedWithoutDepenetration()
    {
        var obstacle = new StaticAabbObstacle("overlap", new AxisAlignedBounds(0.5, 0, 0, 2, 2, 2));
        var result = SweptAabbMovementResponse.Resolve(Visitor, new Vector3d(1, 0, 0), [obstacle]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbMovementStatus.UnsupportedInitialOverlap));
        Assert.That(result.IsSupported, Is.False);
        Assert.That(result.AchievedDisplacement, Is.EqualTo(Vector3d.Zero));
    }

    [Test]
    public void AmbiguousCornerEntryIsUnsupported()
    {
        var corner = new StaticAabbObstacle("corner", new AxisAlignedBounds(5, 5, -2, 6, 6, 3));
        var result = SweptAabbMovementResponse.Resolve(Visitor, new Vector3d(10, 10, 0), [corner]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbMovementStatus.UnsupportedAmbiguousImpact));
        Assert.That(result.IsSupported, Is.False);
        Assert.That(result.AchievedDisplacement, Is.EqualTo(Vector3d.Zero));
    }

    [Test]
    public void SimultaneousObstacleConstraintsAreUnsupported()
    {
        var first = new StaticAabbObstacle("a-wall", new AxisAlignedBounds(5, -2, -2, 6, 3, 3));
        var second = new StaticAabbObstacle("b-wall", new AxisAlignedBounds(5, -3, -3, 6, 4, 4));
        var result = SweptAabbMovementResponse.Resolve(Visitor, new Vector3d(10, 0, 0), [first, second]);
        Assert.That(result.Status, Is.EqualTo(SweptAabbMovementStatus.UnsupportedAmbiguousImpact));
        Assert.That(result.CollisionEvidence.Impacts, Has.Count.EqualTo(2));
        Assert.That(result.AchievedDisplacement, Is.EqualTo(Vector3d.Zero));
    }
}
