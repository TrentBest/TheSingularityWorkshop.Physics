using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.MicroBundles.Collision;
using TheSingularityWorkshop.Physics.Spatial;
using Xunit;

namespace TheSingularityWorkshop.Physics.MicroBundles.Tests.Collision;

public sealed class StaticAabbSupportStabilityMicroBundleTests
{
    [Fact]
    public void BundleExposesTypedSupportStabilityProvider()
    {
        var bundle = new StaticAabbSupportStabilityMicroBundle();
        Assert.Equal(5208UL, bundle.Id);
        Assert.Equal("physics.support.static-aabb-stability.v1", bundle.Descriptor.Providers.Single().Id);
        Assert.Empty(bundle.Dependencies);
    }

    [Fact]
    public void ProviderDelegatesToCoreAndReturnsStaticStabilityEvidence()
    {
        var bundle = new StaticAabbSupportStabilityMicroBundle();
        var visitor = new AxisAlignedBounds(0, 1, 0, 2, 3, 2);
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(-1, -1, -1, 3, 1, 3));
        var result = bundle.Observe(visitor, new Vector3d(1, 2, 1), [floor]);

        Assert.Equal(StaticAabbSupportStabilityStatus.StableUnderVerticalGravity, result.Status);
        Assert.True(result.IsStaticallyStable);
        Assert.Equal(1d, result.SupportAreaRatio);
    }
}
