using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Physics.Collision;

namespace TheSingularityWorkshop.Physics.MicroBundles.Collision;

/// <summary>Typed host-neutral provider for static AABB top-face support observations.</summary>
public interface ISweptAabbSupportObservationProvider
{
    /// <summary>Observes the nearest coplanar top faces beneath a visitor proxy.</summary>
    SweptAabbSupportObservation Observe(
        AxisAlignedBounds visitorBounds,
        IEnumerable<StaticAabbObstacle> obstacles,
        double maximumSeparationMetres = 0d);
}

/// <summary>Stateless adapter for bounded geometric support observations.</summary>
public sealed class SweptAabbSupportObservationMicroBundle : IMicroBundle, ISweptAabbSupportObservationProvider
{
    /// <summary>Stable MicroBundle identity.</summary>
    public const ulong BundleId = 5207;
    /// <summary>Stable typed provider declaration.</summary>
    public const string ProviderId = "physics.support.swept-aabb-top-face.v1";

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
    public SweptAabbSupportObservation Observe(
        AxisAlignedBounds visitorBounds,
        IEnumerable<StaticAabbObstacle> obstacles,
        double maximumSeparationMetres = 0d) =>
        SweptAabbSupportQuery.Observe(visitorBounds, obstacles, maximumSeparationMetres);
}
