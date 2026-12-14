using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.MicroBundles.Collision;

/// <summary>Typed host-neutral provider for bounded swept-AABB stop-at-impact movement.</summary>
public interface ISweptAabbMovementResponseProvider
{
    SweptAabbMovementResult Resolve(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles);
}

/// <summary>Stateless MicroBundle adapter; owns no world, scheduler, actor state, or rendering.</summary>
public sealed class SweptAabbMovementResponseMicroBundle : IMicroBundle, ISweptAabbMovementResponseProvider
{
    public const ulong BundleId = 5205;
    public const string ProviderId = "physics.kinematics.swept-aabb-stop.v1";

    public MicroBundleDescriptor Descriptor { get; } =
        new(BundleId, "0.1.0-alpha.1", providers: [new MicroBundleProvider(ProviderId)]);

    public ulong Id => Descriptor.Id;
    public IReadOnlyList<MicroBundleDependencyRequest> Dependencies { get; } = [];

    public void Load(IMicroBundleLoadContext context) => ArgumentNullException.ThrowIfNull(context);

    public bool Arbitrate(IMicroBundleArbitrationContext context, int roundIndex)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegative(roundIndex);
        return false;
    }

    public SweptAabbMovementResult Resolve(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles) =>
        SweptAabbMovementResponse.Resolve(visitorBounds, requestedDisplacement, obstacles);
}
