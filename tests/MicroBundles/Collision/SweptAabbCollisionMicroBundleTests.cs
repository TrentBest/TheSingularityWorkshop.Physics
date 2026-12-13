using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.MicroBundles.Collision;
using TheSingularityWorkshop.Physics.Spatial;
using Xunit;

namespace TheSingularityWorkshop.Physics.MicroBundles.Tests.Collision;

public sealed class SweptAabbCollisionMicroBundleTests
{
    [Fact]
    public void BundleExposesOnlyTheNarrowCollisionProvider()
    {
        var bundle = new SweptAabbCollisionMicroBundle();
        Assert.Equal(5204UL, bundle.Id);
        Assert.Equal("physics.collision.swept-aabb.v1", bundle.Descriptor.Providers.Single().Id);
        Assert.Empty(bundle.Dependencies);
    }

    [Fact]
    public void ProviderDelegatesToCoreAndReturnsContinuousImpactEvidence()
    {
        var bundle = new SweptAabbCollisionMicroBundle();
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var obstacle = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -2, -2, 6, 3, 3));

        var result = bundle.Query(visitor, new Vector3d(10, 0, 0), [obstacle]);

        Assert.Equal(SweptAabbQueryStatus.Impact, result.Status);
        Assert.Equal(0.4d, result.EarliestTimeOfImpactFraction!.Value, 10);
        Assert.Equal("wall", Assert.Single(result.Impacts).ObstacleId);
    }
}
