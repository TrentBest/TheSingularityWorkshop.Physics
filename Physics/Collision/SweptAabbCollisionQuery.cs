using System.Collections.ObjectModel;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>One immutable, identified static axis-aligned obstacle.</summary>
public sealed record StaticAabbObstacle
{
    /// <summary>Gets the stable identity of this obstacle within the supplied snapshot.</summary>
    public string ObstacleId { get; }

    /// <summary>Gets the immutable obstacle bounds in world metres.</summary>
    public AxisAlignedBounds Bounds { get; }

    /// <summary>Creates an identified static obstacle with validated finite bounds.</summary>
    public StaticAabbObstacle(string obstacleId, AxisAlignedBounds bounds)
    {
        if (string.IsNullOrWhiteSpace(obstacleId))
            throw new ArgumentException("A stable obstacle identity is required.", nameof(obstacleId));
        ObstacleId = obstacleId;
        Bounds = bounds;
    }
}

/// <summary>Classification of a continuous swept-AABB query.</summary>
public enum SweptAabbQueryStatus
{
    /// <summary>The visitor's translated bounds do not reach any obstacle.</summary>
    Clear,
    /// <summary>One or more obstacles are reached during the requested translation.</summary>
    Impact,
    /// <summary>The visitor begins in overlap; a separate depenetration model is required.</summary>
    InitialOverlap
}

/// <summary>One earliest-time obstacle impact and its entry-plane normal.</summary>
public sealed record SweptAabbImpact
{
    /// <summary>Gets the stable identity of the impacted obstacle.</summary>
    public string ObstacleId { get; }
    /// <summary>Normalized time of first impact in [0,1].</summary>
    public double TimeOfImpactFraction { get; }
    /// <summary>Outward obstacle normal opposing the visitor's approach.</summary>
    public Vector3d Normal { get; }
    /// <summary>True when two or more slab entry times tie and the normal is not unique.</summary>
    public bool IsAmbiguousNormal { get; }

    internal SweptAabbImpact(string obstacleId, double timeOfImpactFraction, Vector3d normal, bool isAmbiguousNormal)
    {
        ObstacleId = obstacleId;
        TimeOfImpactFraction = timeOfImpactFraction;
        Normal = normal;
        IsAmbiguousNormal = isAmbiguousNormal;
    }
}

/// <summary>Immutable result of a continuous translational AABB collision query.</summary>
public sealed class SweptAabbQueryResult
{
    /// <summary>Gets the query classification.</summary>
    public SweptAabbQueryStatus Status { get; }

    /// <summary>Gets stable obstacle IDs that positively overlap the visitor at query start.</summary>
    public IReadOnlyList<string> InitialOverlapObstacleIds { get; }

    /// <summary>Gets all impacts tied at the earliest time of impact, ordered by obstacle ID.</summary>
    public IReadOnlyList<SweptAabbImpact> Impacts { get; }

    /// <summary>Gets the earliest normalized impact time, or null when no impact occurs.</summary>
    public double? EarliestTimeOfImpactFraction { get; }

    internal SweptAabbQueryResult(
        SweptAabbQueryStatus status,
        IEnumerable<string> initialOverlapObstacleIds,
        IEnumerable<SweptAabbImpact> impacts,
        double? earliestTimeOfImpactFraction)
    {
        Status = status;
        InitialOverlapObstacleIds = new ReadOnlyCollection<string>(initialOverlapObstacleIds.ToArray());
        Impacts = new ReadOnlyCollection<SweptAabbImpact>(impacts.ToArray());
        EarliestTimeOfImpactFraction = earliestTimeOfImpactFraction;
    }
}

/// <summary>
/// Continuous collision query for a translating axis-aligned visitor proxy against
/// immutable, static axis-aligned obstacles.
/// </summary>
/// <remarks>
/// Uses the Minkowski-expanded obstacle and a three-axis slab interval test. The
/// query reports earliest time-of-impact evidence; it does not move the visitor,
/// slide along surfaces, depenetrate initial overlap, classify support, or resolve
/// simultaneous corner constraints. Rotation, curved motion, and moving obstacles
/// are outside this model. Inputs are in world metres and displacement is metres.
/// </remarks>
public static class SweptAabbCollisionQuery
{
    private const double TieTolerance = 1e-12;

    /// <summary>Finds all obstacles reached at the earliest time during a linear translation.</summary>
    public static SweptAabbQueryResult Query(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles)
    {
        ArgumentNullException.ThrowIfNull(obstacles);
        if (!IsFinite(requestedDisplacement))
            throw new ArgumentOutOfRangeException(nameof(requestedDisplacement), "Displacement must be finite.");

        var ordered = obstacles.OrderBy(item => item?.ObstacleId, StringComparer.Ordinal).ToArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < ordered.Length; i++)
        {
            var obstacle = ordered[i] ?? throw new ArgumentException("Obstacle entries cannot be null.", nameof(obstacles));
            if (!ids.Add(obstacle.ObstacleId))
                throw new ArgumentException($"Duplicate obstacle identity: {obstacle.ObstacleId}.", nameof(obstacles));
        }

        var overlaps = ordered.Where(item => StrictlyOverlaps(visitorBounds, item.Bounds))
            .Select(item => item.ObstacleId).ToArray();
        if (overlaps.Length > 0)
            return new SweptAabbQueryResult(SweptAabbQueryStatus.InitialOverlap, overlaps, [], null);

        var halfX = (visitorBounds.Max.X - visitorBounds.Min.X) * 0.5d;
        var halfY = (visitorBounds.Max.Y - visitorBounds.Min.Y) * 0.5d;
        var halfZ = (visitorBounds.Max.Z - visitorBounds.Min.Z) * 0.5d;
        var centreX = visitorBounds.Min.X + halfX;
        var centreY = visitorBounds.Min.Y + halfY;
        var centreZ = visitorBounds.Min.Z + halfZ;

        var candidates = new List<SweptAabbImpact>();
        var earliest = double.PositiveInfinity;
        foreach (var obstacle in ordered)
        {
            var expanded = new AxisAlignedBounds(
                obstacle.Bounds.Min.X - halfX,
                obstacle.Bounds.Min.Y - halfY,
                obstacle.Bounds.Min.Z - halfZ,
                obstacle.Bounds.Max.X + halfX,
                obstacle.Bounds.Max.Y + halfY,
                obstacle.Bounds.Max.Z + halfZ);

            if (!TrySweepPoint(
                centreX, centreY, centreZ,
                requestedDisplacement.X, requestedDisplacement.Y, requestedDisplacement.Z,
                expanded, out var fraction, out var normal, out var ambiguous))
                continue;

            if (fraction < earliest - TieTolerance)
            {
                earliest = fraction;
                candidates.Clear();
            }

            if (Math.Abs(fraction - earliest) <= TieTolerance)
                candidates.Add(new SweptAabbImpact(obstacle.ObstacleId, fraction, normal, ambiguous));
        }

        if (candidates.Count == 0)
            return new SweptAabbQueryResult(SweptAabbQueryStatus.Clear, [], [], null);

        return new SweptAabbQueryResult(
            SweptAabbQueryStatus.Impact,
            [],
            candidates.OrderBy(item => item.ObstacleId, StringComparer.Ordinal),
            earliest);
    }

    private static bool TrySweepPoint(
        double x, double y, double z,
        double dx, double dy, double dz,
        AxisAlignedBounds bounds,
        out double fraction,
        out Vector3d normal,
        out bool ambiguous)
    {
        var entry = double.NegativeInfinity;
        var exit = double.PositiveInfinity;
        var normalX = 0d;
        var normalY = 0d;
        var normalZ = 0d;
        var tiedAxes = 0;

        if (!Slab(x, dx, bounds.Min.X, bounds.Max.X, -1d, 0d, 0d,
            ref entry, ref exit, ref normalX, ref normalY, ref normalZ, ref tiedAxes) ||
            !Slab(y, dy, bounds.Min.Y, bounds.Max.Y, 0d, -1d, 0d,
            ref entry, ref exit, ref normalX, ref normalY, ref normalZ, ref tiedAxes) ||
            !Slab(z, dz, bounds.Min.Z, bounds.Max.Z, 0d, 0d, -1d,
            ref entry, ref exit, ref normalX, ref normalY, ref normalZ, ref tiedAxes))
        {
            fraction = 0d;
            normal = Vector3d.Zero;
            ambiguous = false;
            return false;
        }

        if (exit <= 0d || entry < -TieTolerance || entry > 1d || entry > exit || !double.IsFinite(entry))
        {
            fraction = 0d;
            normal = Vector3d.Zero;
            ambiguous = false;
            return false;
        }

        fraction = Math.Max(0d, entry);
        ambiguous = tiedAxes > 1;
        normal = ambiguous ? Vector3d.Zero : new Vector3d(normalX, normalY, normalZ);
        return true;
    }

    private static bool Slab(
        double origin, double delta, double min, double max,
        double negativeNormalX, double negativeNormalY, double negativeNormalZ,
        ref double entry, ref double exit,
        ref double normalX, ref double normalY, ref double normalZ,
        ref int tiedAxes)
    {
        if (delta == 0d)
            return origin >= min && origin <= max;

        var first = (min - origin) / delta;
        var second = (max - origin) / delta;
        var axisEntry = Math.Min(first, second);
        var axisExit = Math.Max(first, second);
        var sign = delta > 0d ? 1d : -1d;

        if (axisEntry > entry + TieTolerance)
        {
            entry = axisEntry;
            normalX = negativeNormalX * sign;
            normalY = negativeNormalY * sign;
            normalZ = negativeNormalZ * sign;
            tiedAxes = 1;
        }
        else if (Math.Abs(axisEntry - entry) <= TieTolerance)
        {
            tiedAxes++;
        }

        exit = Math.Min(exit, axisExit);
        return entry <= exit;
    }

    private static bool StrictlyOverlaps(AxisAlignedBounds left, AxisAlignedBounds right) =>
        left.Min.X < right.Max.X && left.Max.X > right.Min.X &&
        left.Min.Y < right.Max.Y && left.Max.Y > right.Min.Y &&
        left.Min.Z < right.Max.Z && left.Max.Z > right.Min.Z;

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
