using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.MicroBundles.Collision;
using Xunit;

namespace TheSingularityWorkshop.Physics.MicroBundles.Tests.Collision;

public sealed class SweptAabbSupportObservationMicroBundleTests
{
    [Fact]
    public void BundleExposesTypedSupportObservationProvider()
    {
        var bundle = new SweptAabbSupportObservationMicroBundle();
        Assert.Equal(5207UL, bundle.Id);
        Assert.Equal("physics.support.swept-aabb-top-face.v1", bundle.Descriptor.Providers.Single().Id);
        Assert.Empty(bundle.Dependencies);
    }

    [Fact]
    public void ProviderDelegatesToCoreAndReturnsSupportEvidence()
    {
        var bundle = new SweptAabbSupportObservationMicroBundle();
        var visitor = new AxisAlignedBounds(0, 1, 0, 1, 3, 1);
        var floor = new StaticAabbObstacle("floor", new AxisAlignedBounds(-5, -1, -5, 5, 1, 5));
        var result = bundle.Observe(visitor, [floor]);
        Assert.Equal(SweptAabbSupportStatus.Supported, result.Status);
        Assert.Equal("floor", Assert.Single(result.SupportingObstacleIds));
        Assert.Equal(0d, result.VerticalGapMetres);
    }
}
