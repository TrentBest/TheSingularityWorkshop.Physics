using System.Collections.ObjectModel;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Classification of a static AABB support-polygon stability observation.</summary>
public enum StaticAabbSupportStabilityStatus
{
    /// <summary>The vertical projection of the centre of mass lies within the support polygon.</summary>
    StableUnderVerticalGravity,
    /// <summary>The centre-of-mass projection lies outside the available support polygon.</summary>
    UnstableCentreOfMassOutsideSupportPolygon,
    /// <summary>No top face is in actual contact beneath the visitor.</summary>
    UnsupportedNoSupport,
    /// <summary>The visitor begins in positive-volume overlap with one or more obstacles.</summary>
    UnsupportedInitialOverlap
}

/// <summary>
/// Immutable support-polygon evidence for a visitor proxy under static vertical gravity.
/// </summary>
/// <remarks>
/// Stability is evaluated using the classical rigid-body support-polygon criterion: the
/// vertical projection of the supplied centre of mass must lie inside the convex hull of
/// the coplanar support patches. This is a static equilibrium criterion for vertical loads,
/// not dynamic balance, frictional stability, or a character grounded-state solver.
/// </remarks>
public sealed class StaticAabbSupportStabilityObservation
{
    /// <summary>Gets the stability classification.</summary>
    public StaticAabbSupportStabilityStatus Status { get; }

    /// <summary>Gets stable IDs of nearest coplanar supporting obstacles, ordered ordinally.</summary>
    public IReadOnlyList<string> SupportingObstacleIds { get; }

    /// <summary>Gets stable IDs of obstacles positively overlapping the visitor at query start.</summary>
    public IReadOnlyList<string> InitialOverlapObstacleIds { get; }

    /// <summary>Gets the convex support-polygon vertices in counter-clockwise order at the support-plane height.</summary>
    public IReadOnlyList<Vector3d> SupportPolygonVertices { get; }

    /// <summary>Gets the union area of support patches clipped to the visitor footprint, in square metres.</summary>
    public double SupportAreaSquareMetres { get; }

    /// <summary>Gets the visitor's X/Z footprint area, in square metres.</summary>
    public double VisitorFootprintAreaSquareMetres { get; }

    /// <summary>Gets the union support-area to visitor-footprint-area ratio in [0, 1].</summary>
    public double SupportAreaRatio { get; }

    /// <summary>Gets the signed in-plane distance from the centre-of-mass projection to the nearest support-polygon edge, or null when no polygon exists.</summary>
    public double? CentreOfMassProjectionSignedMarginMetres { get; }

    /// <summary>Gets the centre-of-mass projection onto the support plane, or null when no support exists.</summary>
    public Vector3d? CentreOfMassProjection { get; }

    /// <summary>Gets the support-plane world Y coordinate, or null when no support exists.</summary>
    public double? SupportPlaneHeightMetres { get; }

    /// <summary>True only when the static vertical-load support-polygon criterion is satisfied.</summary>
    public bool IsStaticallyStable => Status == StaticAabbSupportStabilityStatus.StableUnderVerticalGravity;

    internal StaticAabbSupportStabilityObservation(
        StaticAabbSupportStabilityStatus status,
        IEnumerable<string> supportingObstacleIds,
        IEnumerable<string> initialOverlapObstacleIds,
        IEnumerable<Vector3d> supportPolygonVertices,
        double supportAreaSquareMetres,
        double visitorFootprintAreaSquareMetres,
        double? centreOfMassProjectionSignedMarginMetres,
        Vector3d? centreOfMassProjection,
        double? supportPlaneHeightMetres)
    {
        Status = status;
        SupportingObstacleIds = new ReadOnlyCollection<string>(supportingObstacleIds.ToArray());
        InitialOverlapObstacleIds = new ReadOnlyCollection<string>(initialOverlapObstacleIds.ToArray());
        SupportPolygonVertices = new ReadOnlyCollection<Vector3d>(supportPolygonVertices.ToArray());
        SupportAreaSquareMetres = supportAreaSquareMetres;
        VisitorFootprintAreaSquareMetres = visitorFootprintAreaSquareMetres;
        SupportAreaRatio = visitorFootprintAreaSquareMetres > 0d
            ? Math.Clamp(supportAreaSquareMetres / visitorFootprintAreaSquareMetres, 0d, 1d)
            : 0d;
        CentreOfMassProjectionSignedMarginMetres = centreOfMassProjectionSignedMarginMetres;
        CentreOfMassProjection = centreOfMassProjection;
        SupportPlaneHeightMetres = supportPlaneHeightMetres;
    }
}

/// <summary>
/// Evaluates static support-polygon stability for an axis-aligned visitor proxy on coplanar static AABB top faces.
/// </summary>
/// <remarks>
/// World Y is vertical and X/Z form the support plane. The centre of mass is projected
/// vertically onto the nearest support plane. Static vertical-load equilibrium is possible
/// when that projection lies within the convex hull of the clipped support patches.
/// Support area is computed as a deterministic rectangle union using ordinary floating-point arithmetic. This model does not solve pressure
/// distributions, friction, lateral acceleration, dynamic balance, contact impulses,
/// moving supports, or actor state.
/// </remarks>
public static class StaticAabbSupportStabilityQuery
{
    private readonly record struct Rectangle(double MinX, double MinZ, double MaxX, double MaxZ);

    /// <summary>Observes support-polygon stability under vertical gravity.</summary>
    /// <param name="visitorBounds">The visitor's axis-aligned bounds in world metres.</param>
    /// <param name="centreOfMassWorldPosition">The centre of mass in the same world frame, in metres.</param>
    /// <param name="obstacles">The identified static AABB obstacle snapshot.</param>
    /// <param name="boundaryToleranceMetres">Distance tolerance for a centre-of-mass projection on the support-polygon boundary.</param>
    public static StaticAabbSupportStabilityObservation Observe(
        AxisAlignedBounds visitorBounds,
        Vector3d centreOfMassWorldPosition,
        IEnumerable<StaticAabbObstacle> obstacles,
        double boundaryToleranceMetres = 1e-9)
    {
        ArgumentNullException.ThrowIfNull(obstacles);
        if (!double.IsFinite(boundaryToleranceMetres) || boundaryToleranceMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(boundaryToleranceMetres),
                "Boundary tolerance must be finite and nonnegative.");

        var snapshot = obstacles.ToArray();
        // Static equilibrium requires actual geometric contact; unlike the 5207
        // proximity observation, a positive gap cannot carry a support reaction.
        var support = SweptAabbSupportQuery.Observe(visitorBounds, snapshot, maximumSeparationMetres: 0d);

        var footprintWidth = visitorBounds.Max.X - visitorBounds.Min.X;
        var footprintDepth = visitorBounds.Max.Z - visitorBounds.Min.Z;
        var footprintArea = footprintWidth * footprintDepth;
        if (!double.IsFinite(footprintArea))
            throw new ArithmeticException("Visitor footprint area exceeds the finite numeric range.");

        if (support.Status == SweptAabbSupportStatus.UnsupportedInitialOverlap)
            return Empty(
                StaticAabbSupportStabilityStatus.UnsupportedInitialOverlap,
                support.InitialOverlapObstacleIds,
                footprintArea);

        if (!support.IsSupported || footprintArea <= 0d)
            return Empty(StaticAabbSupportStabilityStatus.UnsupportedNoSupport, [], footprintArea);

        var byId = snapshot.ToDictionary(item => item.ObstacleId, StringComparer.Ordinal);
        // 5208 calls 5207 with maximum separation zero, so its 1 nm tie tolerance
        // cannot admit a positive-gap candidate. Keep this exact-contact filter
        // at the composition boundary as a fail-closed invariant if that call changes.
        var actualContactIds = support.SupportingObstacleIds
            .Where(id => byId[id].Bounds.Max.Y == visitorBounds.Min.Y)
            .ToArray();
        if (actualContactIds.Length == 0)
            return Empty(StaticAabbSupportStabilityStatus.UnsupportedNoSupport, [], footprintArea);

        var rectangles = actualContactIds.Select(id =>
        {
            var bounds = byId[id].Bounds;
            return new Rectangle(
                Math.Max(visitorBounds.Min.X, bounds.Min.X),
                Math.Max(visitorBounds.Min.Z, bounds.Min.Z),
                Math.Min(visitorBounds.Max.X, bounds.Max.X),
                Math.Min(visitorBounds.Max.Z, bounds.Max.Z));
        }).ToArray();

        var supportArea = ComputeUnionArea(rectangles);
        var supportHeight = visitorBounds.Min.Y - support.VerticalGapMetres!.Value;
        if (!double.IsFinite(supportHeight))
            throw new ArithmeticException("Support-plane height exceeds the finite numeric range.");

        var polygon = BuildConvexHull(rectangles, supportHeight);
        if (polygon.Count < 3)
            throw new ArithmeticException("Positive-area support patches did not produce a valid support polygon.");

        var projection = new Vector3d(
            centreOfMassWorldPosition.X, supportHeight, centreOfMassWorldPosition.Z);
        var margin = SignedMarginToConvexPolygon(polygon, projection);
        var stable = margin >= -boundaryToleranceMetres;

        return new StaticAabbSupportStabilityObservation(
            stable
                ? StaticAabbSupportStabilityStatus.StableUnderVerticalGravity
                : StaticAabbSupportStabilityStatus.UnstableCentreOfMassOutsideSupportPolygon,
            actualContactIds,
            [],
            polygon,
            supportArea,
            footprintArea,
            margin,
            projection,
            supportHeight);
    }

    private static StaticAabbSupportStabilityObservation Empty(
        StaticAabbSupportStabilityStatus status,
        IEnumerable<string> overlapIds,
        double footprintArea) =>
        new(status, [], overlapIds, [], 0d, footprintArea, null, null, null);

    private static double ComputeUnionArea(IReadOnlyList<Rectangle> rectangles)
    {
        var xCoordinates = rectangles.SelectMany(item => new[] { item.MinX, item.MaxX })
            .Distinct().OrderBy(value => value).ToArray();
        var area = 0d;

        for (var index = 0; index < xCoordinates.Length - 1; index++)
        {
            var left = xCoordinates[index];
            var right = xCoordinates[index + 1];
            var width = right - left;
            if (width <= 0d)
                continue;

            var intervals = rectangles
                .Where(item => item.MinX < right && item.MaxX > left)
                .Select(item => (item.MinZ, item.MaxZ))
                .OrderBy(item => item.MinZ)
                .ToArray();

            if (intervals.Length == 0)
                continue;

            var coveredDepth = 0d;
            var start = intervals[0].MinZ;
            var end = intervals[0].MaxZ;
            for (var intervalIndex = 1; intervalIndex < intervals.Length; intervalIndex++)
            {
                var next = intervals[intervalIndex];
                if (next.MinZ > end)
                {
                    coveredDepth += end - start;
                    start = next.MinZ;
                    end = next.MaxZ;
                }
                else
                {
                    end = Math.Max(end, next.MaxZ);
                }
            }

            coveredDepth += end - start;
            area += width * coveredDepth;
            if (!double.IsFinite(area))
                throw new ArithmeticException("Support patch union area exceeds the finite numeric range.");
        }

        return area;
    }

    private static IReadOnlyList<Vector3d> BuildConvexHull(
        IReadOnlyList<Rectangle> rectangles,
        double supportHeight)
    {
        var points = rectangles.SelectMany(item => new[]
            {
                (X: item.MinX, Z: item.MinZ),
                (X: item.MinX, Z: item.MaxZ),
                (X: item.MaxX, Z: item.MinZ),
                (X: item.MaxX, Z: item.MaxZ)
            })
            .Distinct()
            .OrderBy(item => item.X)
            .ThenBy(item => item.Z)
            .ToArray();

        if (points.Length < 3)
            return [];

        static double Cross((double X, double Z) origin, (double X, double Z) first, (double X, double Z) second)
        {
            var value = ((first.X - origin.X) * (second.Z - origin.Z))
                - ((first.Z - origin.Z) * (second.X - origin.X));
            if (!double.IsFinite(value))
                throw new ArithmeticException("Support-polygon orientation exceeds the finite numeric range.");
            return value;
        }

        var lower = new List<(double X, double Z)>();
        foreach (var point in points)
        {
            while (lower.Count >= 2 && Cross(lower[^2], lower[^1], point) <= 0d)
                lower.RemoveAt(lower.Count - 1);
            lower.Add(point);
        }

        var upper = new List<(double X, double Z)>();
        for (var index = points.Length - 1; index >= 0; index--)
        {
            var point = points[index];
            while (upper.Count >= 2 && Cross(upper[^2], upper[^1], point) <= 0d)
                upper.RemoveAt(upper.Count - 1);
            upper.Add(point);
        }

        lower.RemoveAt(lower.Count - 1);
        upper.RemoveAt(upper.Count - 1);
        return lower.Concat(upper)
            .Select(point => new Vector3d(point.X, supportHeight, point.Z))
            .ToArray();
    }

    private static double SignedMarginToConvexPolygon(
        IReadOnlyList<Vector3d> polygon,
        Vector3d point)
    {
        var minimum = double.PositiveInfinity;
        for (var index = 0; index < polygon.Count; index++)
        {
            var first = polygon[index];
            var second = polygon[(index + 1) % polygon.Count];
            var edgeX = second.X - first.X;
            var edgeZ = second.Z - first.Z;
            var edgeLength = Math.Sqrt((edgeX * edgeX) + (edgeZ * edgeZ));
            var cross = (edgeX * (point.Z - first.Z)) - (edgeZ * (point.X - first.X));
            if (!double.IsFinite(edgeLength) || !double.IsFinite(cross) || edgeLength <= 0d)
                throw new ArithmeticException("Support-polygon margin exceeds the finite numeric range.");
            minimum = Math.Min(minimum, cross / edgeLength);
        }

        return minimum;
    }
}
