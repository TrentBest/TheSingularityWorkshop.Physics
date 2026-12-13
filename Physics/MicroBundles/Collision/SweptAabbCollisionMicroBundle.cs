using TheSingularityWorkshop.MicroBundleDomain;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.MicroBundles.Collision;

/// <summary>Typed host-neutral provider for continuous swept-AABB collision queries.</summary>
public interface ISweptAabbCollisionProvider
{
    /// <summary>Queries a translating visitor proxy against immutable static obstacles.</summary>
    SweptAabbQueryResult Query(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles);
}

/// <summary>
/// MicroBundle adapter exposing only the swept-AABB collision query; it owns no world,
/// scheduler, visitor controller, movement response, or rendering dependency.
/// </summary>
public sealed class SweptAabbCollisionMicroBundle : IMicroBundle, ISweptAabbCollisionProvider
{
    /// <summary>Stable MicroBundle identity.</summary>
    public const ulong BundleId = 5204;
    /// <summary>Stable typed provider declaration.</summary>
    public const string ProviderId = "physics.collision.swept-aabb.v1";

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
    public SweptAabbQueryResult Query(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles) =>
        SweptAabbCollisionQuery.Query(visitorBounds, requestedDisplacement, obstacles);
}
