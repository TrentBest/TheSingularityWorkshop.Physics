using System.Collections.ObjectModel;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Classification of a vertical AABB support-surface observation.</summary>
public enum SweptAabbSupportStatus
{
    /// <summary>One or more nearest coplanar static AABB top faces geometrically support the visitor.</summary>
    Supported,
    /// <summary>No qualifying top face lies within the requested vertical separation.</summary>
    UnsupportedNoSupport,
    /// <summary>The visitor begins in positive-volume overlap with one or more obstacles.</summary>
    UnsupportedInitialOverlap
}

/// <summary>Immutable geometric evidence for nearby static AABB top-face support.</summary>
/// <remarks>
/// This is a geometric observation only. It does not establish dynamic stability, centre-of-mass
/// support, friction, grounding state, vertical velocity, gravity response, or movement correction.
/// The world vertical axis is Y; the support face is an obstacle's maximum-Y face.
/// </remarks>
public sealed class SweptAabbSupportObservation
{
    /// <summary>Gets the observation classification.</summary>
    public SweptAabbSupportStatus Status { get; }

    /// <summary>Gets stable IDs of the nearest coplanar supporting obstacles, ordered ordinally.</summary>
    public IReadOnlyList<string> SupportingObstacleIds { get; }

    /// <summary>Gets stable IDs of obstacles positively overlapping the visitor at query start.</summary>
    public IReadOnlyList<string> InitialOverlapObstacleIds { get; }

    /// <summary>Gets the nonnegative vertical gap to the observed support plane, or null when absent.</summary>
    public double? VerticalGapMetres { get; }

    /// <summary>Gets the caller's maximum accepted vertical separation in metres.</summary>
    public double MaximumSeparationMetres { get; }

    /// <summary>True only when a supported geometric top-face observation was found.</summary>
    public bool IsSupported => Status == SweptAabbSupportStatus.Supported;

    internal SweptAabbSupportObservation(
        SweptAabbSupportStatus status,
        IEnumerable<string> supportingObstacleIds,
        IEnumerable<string> initialOverlapObstacleIds,
        double? verticalGapMetres,
        double maximumSeparationMetres)
    {
        Status = status;
        SupportingObstacleIds = new ReadOnlyCollection<string>(supportingObstacleIds.ToArray());
        InitialOverlapObstacleIds = new ReadOnlyCollection<string>(initialOverlapObstacleIds.ToArray());
        VerticalGapMetres = verticalGapMetres;
        MaximumSeparationMetres = maximumSeparationMetres;
    }
}

/// <summary>
/// Observes the nearest static AABB top faces beneath an axis-aligned visitor proxy.
/// </summary>
/// <remarks>
/// Uses world Y as vertical and X/Z as the support-plane footprint. A candidate requires
/// positive-area horizontal footprint overlap and a nonnegative vertical gap no greater
/// than the caller's maximum separation. Only nearest-height candidates are returned;
/// coplanar adjacent surfaces may jointly support the visitor. Initial positive-volume
/// overlap is explicitly unsupported. No actor movement or grounding state is mutated.
/// </remarks>
public static class SweptAabbSupportQuery
{
    private const double HeightTieToleranceMetres = 1e-9;

    /// <summary>Observes the nearest coplanar static AABB top faces beneath the visitor.</summary>
    public static SweptAabbSupportObservation Observe(
        AxisAlignedBounds visitorBounds,
        IEnumerable<StaticAabbObstacle> obstacles,
        double maximumSeparationMetres = 0d)
    {
        ArgumentNullException.ThrowIfNull(obstacles);
        if (!double.IsFinite(maximumSeparationMetres) || maximumSeparationMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(maximumSeparationMetres),
                "Maximum support separation must be finite and nonnegative.");

        var ordered = obstacles.OrderBy(item => item?.ObstacleId, StringComparer.Ordinal).ToArray();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var obstacle in ordered)
        {
            if (obstacle is null)
                throw new ArgumentException("Obstacle entries cannot be null.", nameof(obstacles));
            if (!ids.Add(obstacle.ObstacleId))
                throw new ArgumentException($"Duplicate obstacle identity: {obstacle.ObstacleId}.", nameof(obstacles));
        }

        var overlaps = ordered.Where(item => StrictlyOverlaps(visitorBounds, item.Bounds))
            .Select(item => item.ObstacleId).ToArray();
        if (overlaps.Length > 0)
            return new SweptAabbSupportObservation(
                SweptAabbSupportStatus.UnsupportedInitialOverlap, [], overlaps, null, maximumSeparationMetres);

        var candidates = ordered
            .Where(item => HasPositiveFootprintOverlap(visitorBounds, item.Bounds))
            .Select(item => new
            {
                item.ObstacleId,
                Gap = visitorBounds.Min.Y - item.Bounds.Max.Y
            })
            .Where(item => item.Gap >= 0d && item.Gap <= maximumSeparationMetres)
            .ToArray();

        if (candidates.Length == 0)
            return new SweptAabbSupportObservation(
                SweptAabbSupportStatus.UnsupportedNoSupport, [], [], null, maximumSeparationMetres);

        var nearestGap = candidates.Min(item => item.Gap);
        var nearest = candidates
            .Where(item => Math.Abs(item.Gap - nearestGap) <= HeightTieToleranceMetres)
            .Select(item => item.ObstacleId)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        return new SweptAabbSupportObservation(
            SweptAabbSupportStatus.Supported, nearest, [], nearestGap, maximumSeparationMetres);
    }

    private static bool HasPositiveFootprintOverlap(AxisAlignedBounds visitor, AxisAlignedBounds obstacle) =>
        visitor.Min.X < obstacle.Max.X && visitor.Max.X > obstacle.Min.X &&
        visitor.Min.Z < obstacle.Max.Z && visitor.Max.Z > obstacle.Min.Z;

    private static bool StrictlyOverlaps(AxisAlignedBounds left, AxisAlignedBounds right) =>
        left.Min.X < right.Max.X && left.Max.X > right.Min.X &&
        left.Min.Y < right.Max.Y && left.Max.Y > right.Min.Y &&
        left.Min.Z < right.Max.Z && left.Max.Z > right.Min.Z;
}
