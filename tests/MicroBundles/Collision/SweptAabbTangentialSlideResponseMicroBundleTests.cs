using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.MicroBundles.Collision;
using TheSingularityWorkshop.Physics.Spatial;
using Xunit;

namespace TheSingularityWorkshop.Physics.MicroBundles.Tests.Collision;

public sealed class SweptAabbTangentialSlideResponseMicroBundleTests
{
    [Fact]
    public void BundleExposesTypedTangentialSlideProvider()
    {
        var bundle = new SweptAabbTangentialSlideResponseMicroBundle();
        Assert.Equal(5206UL, bundle.Id);
        Assert.Equal("physics.kinematics.swept-aabb-slide.v1", bundle.Descriptor.Providers.Single().Id);
        Assert.Empty(bundle.Dependencies);
    }

    [Fact]
    public void ProviderDelegatesToCoreAndReturnsSlideEvidence()
    {
        var bundle = new SweptAabbTangentialSlideResponseMicroBundle();
        var visitor = new AxisAlignedBounds(0, 0, 0, 1, 1, 1);
        var wall = new StaticAabbObstacle("wall", new AxisAlignedBounds(5, -10, -2, 6, 10, 3));
        var result = bundle.Resolve(visitor, new Vector3d(10, 4, 0), [wall]);
        Assert.Equal(SweptAabbTangentialSlideStatus.SlidAlongSinglePlane, result.Status);
        Assert.Equal(new Vector3d(4, 4, 0), result.AchievedDisplacement);
    }
}
