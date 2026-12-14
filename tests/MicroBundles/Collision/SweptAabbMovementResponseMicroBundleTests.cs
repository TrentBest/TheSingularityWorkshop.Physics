using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.MicroBundles.Collision;
using TheSingularityWorkshop.Physics.Spatial;
using Xunit;

namespace TheSingularityWorkshop.Physics.MicroBundles.Tests.Collision;

public sealed class SweptAabbMovementResponseMicroBundleTests
{
    [Fact]
    public void BundleExposesBoundedMovementProvider()
    {
        var bundle = new SweptAabbMovementResponseMicroBundle();
        Assert.Equal(5205UL, bundle.Id);
        Assert.Equal("physics.kinematics.swept-aabb-stop.v1", bundle.Descriptor.Providers.Single().Id);
        Assert.Empty(bundle.Dependencies);
    }

    [Fact]
    public void ProviderDelegatesToCoreAndReturnsAchievedMovement()
    {
        var bundle = new SweptAabbMovementResponseMicroBundle();
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -2, -2, 6, 3, 3));
        var result = bundle.Resolve(visitor, new Vector3d(10, 0, 0), [wall]);
        Assert.Equal(SweptAabbMovementStatus.StoppedAtImpact, result.Status);
        Assert.Equal(new Vector3d(4, 0, 0), result.AchievedDisplacement);
    }
}
