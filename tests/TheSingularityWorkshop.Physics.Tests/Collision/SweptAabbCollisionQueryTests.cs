using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class SweptAabbCollisionQueryTests
{
    [Test]
    public void Query_FastTranslationFindsWallWithoutEndpointOverlap()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -2, -2, 6, 3, 3));

        var result = SweptAabbCollisionQuery.Query(visitor, new Vector3d(10, 0, 0), [wall]);

        Assert.That(result.Status, Is.EqualTo(SweptAabbQueryStatus.Impact));
        Assert.That(result.EarliestTimeOfImpactFraction, Is.EqualTo(0.4d).Within(1e-12));
        Assert.That(result.Impacts, Has.Count.EqualTo(1));
        Assert.That(result.Impacts[0].ObstacleId, Is.EqualTo("wall"));
        Assert.That(result.Impacts[0].Normal, Is.EqualTo(new Vector3d(-1, 0, 0)));
        Assert.That(result.Impacts[0].IsAmbiguousNormal, Is.False);
    }

    [Test]
    public void Query_ClearPathReturnsNoImpact()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, 5, 5, 6, 6, 6));

        var result = SweptAabbCollisionQuery.Query(visitor, new Vector3d(10, 0, 0), [wall]);

        Assert.That(result.Status, Is.EqualTo(SweptAabbQueryStatus.Clear));
        Assert.That(result.Impacts, Is.Empty);
        Assert.That(result.EarliestTimeOfImpactFraction, Is.Null);
    }

    [Test]
    public void Query_ReportsInitialOverlapSeparatelyFromSweptImpact()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(0.5, 0, 0, 2, 2, 2));

        var result = SweptAabbCollisionQuery.Query(visitor, Vector3d.Zero, [wall]);

        Assert.That(result.Status, Is.EqualTo(SweptAabbQueryStatus.InitialOverlap));
        Assert.That(result.InitialOverlapObstacleIds, Is.EqualTo(new[] { "wall" }));
        Assert.That(result.Impacts, Is.Empty);
    }

    [Test]
    public void Query_UsesStableObstacleOrderingForSimultaneousImpact()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var first = new StaticAabbObstacle("b-wall", new AxisAlignedBounds(5, -2, -2, 6, 3, 3));
        var second = new StaticAabbObstacle("a-wall", new AxisAlignedBounds(5, -3, -3, 6, 4, 4));

        var result = SweptAabbCollisionQuery.Query(visitor, new Vector3d(10, 0, 0), [first, second]);

        Assert.That(result.Impacts.Select(item => item.ObstacleId), Is.EqualTo(new[] { "a-wall", "b-wall" }));
        Assert.That(result.Impacts.All(item => item.TimeOfImpactFraction == 0.4d), Is.True);
    }

    [Test]
    public void Query_SimultaneousCornerEntryMarksNormalAmbiguous()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var corner = new StaticAabbObstacle("corner", new AxisAlignedBounds(5, 5, -2, 6, 6, 3));

        var result = SweptAabbCollisionQuery.Query(visitor, new Vector3d(10, 10, 0), [corner]);

        Assert.That(result.Impacts, Has.Count.EqualTo(1));
        Assert.That(result.Impacts[0].IsAmbiguousNormal, Is.True);
        Assert.That(result.Impacts[0].Normal, Is.EqualTo(Vector3d.Zero));
    }

    [Test]
    public void Query_TouchingFaceMovingIntoWallIsAnImpactAtZero()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(1, -2, -2, 2, 3, 3));

        var result = SweptAabbCollisionQuery.Query(visitor, new Vector3d(1, 0, 0), [wall]);

        Assert.That(result.Status, Is.EqualTo(SweptAabbQueryStatus.Impact));
        Assert.That(result.EarliestTimeOfImpactFraction, Is.EqualTo(0d));
        Assert.That(result.Impacts[0].Normal, Is.EqualTo(new Vector3d(-1, 0, 0)));
    }

    [Test]
    public void Query_TouchingFaceMovingTangentiallyIsClear()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(1, -2, -2, 2, 3, 3));

        var result = SweptAabbCollisionQuery.Query(visitor, new Vector3d(0, 2, 0), [wall]);

        Assert.That(result.Status, Is.EqualTo(SweptAabbQueryStatus.Clear));
        Assert.That(result.Impacts, Is.Empty);
    }

    [Test]
    public void Query_TouchingFaceMovingAwayIsClear()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(1, -2, -2, 2, 3, 3));

        var result = SweptAabbCollisionQuery.Query(visitor, new Vector3d(-1, 0, 0), [wall]);

        Assert.That(result.Status, Is.EqualTo(SweptAabbQueryStatus.Clear));
    }

    [Test]
    public void Query_RejectsDuplicateObstacleIdentitiesAndNonFiniteMotion()
    {
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, 0, 0, 6, 1, 1));

        Assert.Throws<ArgumentException>(() =>
            SweptAabbCollisionQuery.Query(visitor, Vector3d.Zero, [wall, wall]));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SweptAabbCollisionQuery.Query(visitor, new Vector3d(double.NaN, 0, 0), []));
    }
}
