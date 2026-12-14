using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.MicroBundles.Collision;

/// <summary>Typed host-neutral provider for static AABB support-polygon stability observations.</summary>
public interface IStaticAabbSupportStabilityProvider
{
    /// <summary>Observes whether the centre-of-mass projection lies within the static support polygon.</summary>
    StaticAabbSupportStabilityObservation Observe(
        AxisAlignedBounds visitorBounds,
        Vector3d centreOfMassWorldPosition,
        IEnumerable<StaticAabbObstacle> obstacles,
        double maximumVerticalSeparationMetres = 0d,
        double boundaryToleranceMetres = 1e-9);
}

/// <summary>Stateless adapter for static AABB support-polygon stability evidence.</summary>
public sealed class StaticAabbSupportStabilityMicroBundle : IMicroBundle, IStaticAabbSupportStabilityProvider
{
    /// <summary>Stable MicroBundle identity.</summary>
    public const ulong BundleId = 5208;
    /// <summary>Stable typed provider declaration.</summary>
    public const string ProviderId = "physics.support.static-aabb-stability.v1";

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
    public StaticAabbSupportStabilityObservation Observe(
        AxisAlignedBounds visitorBounds,
        Vector3d centreOfMassWorldPosition,
        IEnumerable<StaticAabbObstacle> obstacles,
        double maximumVerticalSeparationMetres = 0d,
        double boundaryToleranceMetres = 1e-9) =>
        StaticAabbSupportStabilityQuery.Observe(
            visitorBounds, centreOfMassWorldPosition, obstacles,
            maximumVerticalSeparationMetres, boundaryToleranceMetres);
}
