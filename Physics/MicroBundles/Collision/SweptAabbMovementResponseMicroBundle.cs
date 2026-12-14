using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.MicroBundles.Collision;

/// <summary>Typed host-neutral provider for bounded swept-AABB stop-at-impact movement.</summary>
public interface ISweptAabbMovementResponseProvider
{
    /// <summary>Resolves one requested visitor translation against static AABB obstacles.</summary>
    SweptAabbMovementResult Resolve(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles);
}

/// <summary>Stateless MicroBundle adapter; owns no world, scheduler, actor state, or rendering.</summary>
public sealed class SweptAabbMovementResponseMicroBundle : IMicroBundle, ISweptAabbMovementResponseProvider
{
    /// <summary>Stable MicroBundle identity.</summary>
    public const ulong BundleId = 5205;
    /// <summary>Stable typed provider declaration.</summary>
    public const string ProviderId = "physics.kinematics.swept-aabb-stop.v1";

    /// <summary>Gets the bundle identity, version, and declared provider.</summary>
    public MicroBundleDescriptor Descriptor { get; } =
        new(BundleId, "0.1.0-alpha.1", providers: [new MicroBundleProvider(ProviderId)]);

    /// <summary>Gets the stable bundle identity.</summary>
    public ulong Id => Descriptor.Id;

    /// <summary>Gets required bundle dependencies; this capability is standalone.</summary>
    public IReadOnlyList<MicroBundleDependencyRequest> Dependencies { get; } = [];

    /// <summary>This stateless provider requires no load-time resources.</summary>
    public void Load(IMicroBundleLoadContext context) => ArgumentNullException.ThrowIfNull(context);

    /// <summary>This stateless provider has no arbitration policy.</summary>
    public bool Arbitrate(IMicroBundleArbitrationContext context, int roundIndex)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentOutOfRangeException.ThrowIfNegative(roundIndex);
        return false;
    }

    /// <inheritdoc />
    public SweptAabbMovementResult Resolve(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles) =>
        SweptAabbMovementResponse.Resolve(visitorBounds, requestedDisplacement, obstacles);
}
