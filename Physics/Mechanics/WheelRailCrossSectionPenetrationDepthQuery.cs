using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Outcome of a convex wheel/rail cross-section penetration-depth query.</summary>
public enum WheelRailCrossSectionPenetrationStatus
{
    /// <summary>The regions are at different longitudinal stations and cannot be compared in 2D.</summary>
    DifferentLongitudinalStation,
    /// <summary>The regions are disjoint in the shared cross-section.</summary>
    Separated,
    /// <summary>The regions meet at their boundaries but have no interior overlap.</summary>
    BoundaryTouching,
    /// <summary>The regions overlap and a finite minimum translation depth was found.</summary>
    InteriorOverlap,
    /// <summary>At least one region is not strictly convex.</summary>
    UnsupportedNonConvex,
    /// <summary>Distinct minimum-translation axes tie, so a unique reference feature cannot be selected.</summary>
    AmbiguousMinimumTranslationAxis,
    /// <summary>Required projection or axis arithmetic exceeded finite binary64 range.</summary>
    UnsupportedNumericRange
}

/// <summary>Identifies which material region supplied the minimum-translation separating axis.</summary>
public enum WheelRailPenetrationAxisRegion
{
    /// <summary>The axis is perpendicular to a wheel-region edge.</summary>
    Wheel,
    /// <summary>The axis is perpendicular to a rail-region edge.</summary>
    Rail
}

/// <summary>Geometric penetration-depth evidence for one pair of convex cross-section regions.</summary>
/// <remarks>
/// The axis is unoriented and canonicalized to a stable sign. The depth is the minimum translation
/// distance along a separating-axis candidate needed to separate the two 2D convex regions.
/// No contact point, contact patch, 3D penetration, normal load, force, friction, or derailment
/// response is inferred. For statuses other than InteriorOverlap, depth and axis are zero/default
/// and must not be interpreted as physical quantities.
/// </remarks>
public sealed record WheelRailCrossSectionPenetrationDepthResult(
    WheelRailCrossSectionPenetrationStatus Status,
    double PenetrationDepthMetres,
    Vector2d MinimumTranslationAxis,
    WheelRailPenetrationAxisRegion? AxisRegion,
    int? AxisEdgeIndex);

/// <summary>Computes a convex-only minimum translation depth in one shared wheel/rail cross-section.</summary>
/// <remarks>
/// Uses the separating axis theorem over edge normals from both polygons. Both polygons must be
/// strictly convex: consecutive collinear vertices are conservatively unsupported. The existing
/// robust represented-coordinate relationship query determines separated, touching, or overlapping
/// topology before projection arithmetic is attempted. No tolerance is applied.
/// </remarks>
public static class WheelRailCrossSectionPenetrationDepthQuery
{
    /// <summary>Evaluates the 2D overlap of a wheel material region and a rail material region.</summary>
    public static WheelRailCrossSectionPenetrationDepthResult Evaluate(
        WheelRailPlacedMaterialRegion2D wheel,
        WheelRailPlacedMaterialRegion2D rail)
    {
        ArgumentNullException.ThrowIfNull(wheel);
        ArgumentNullException.ThrowIfNull(rail);

        if (wheel.LongitudinalOffsetMetres != rail.LongitudinalOffsetMetres)
            return Result(WheelRailCrossSectionPenetrationStatus.DifferentLongitudinalStation);

        var relationship = WheelRailMaterialRegionRelationshipQuery.Classify(wheel, rail);
        if (relationship == WheelRailMaterialRegionRelationship.Separated)
            return Result(WheelRailCrossSectionPenetrationStatus.Separated);
        if (relationship == WheelRailMaterialRegionRelationship.BoundaryTouching)
            return Result(WheelRailCrossSectionPenetrationStatus.BoundaryTouching);

        if (!IsStrictlyConvex(wheel.Region) || !IsStrictlyConvex(rail.Region))
            return Result(WheelRailCrossSectionPenetrationStatus.UnsupportedNonConvex);

        var bestDepth = double.PositiveInfinity;
        var bestAxis = default(Vector2d);
        WheelRailPenetrationAxisRegion? bestRegion = null;
        int? bestEdge = null;
        var ambiguousMinimumAxis = false;

        if (!EvaluateAxes(wheel.Region, rail.Region, WheelRailPenetrationAxisRegion.Wheel,
                ref bestDepth, ref bestAxis, ref bestRegion, ref bestEdge, ref ambiguousMinimumAxis) ||
            !EvaluateAxes(rail.Region, wheel.Region, WheelRailPenetrationAxisRegion.Rail,
                ref bestDepth, ref bestAxis, ref bestRegion, ref bestEdge, ref ambiguousMinimumAxis))
            return Result(WheelRailCrossSectionPenetrationStatus.UnsupportedNumericRange);

        if (!double.IsFinite(bestDepth) || bestDepth <= 0d || bestRegion is null || bestEdge is null)
            return Result(WheelRailCrossSectionPenetrationStatus.UnsupportedNumericRange);

        if (ambiguousMinimumAxis)
            return new WheelRailCrossSectionPenetrationDepthResult(
                WheelRailCrossSectionPenetrationStatus.AmbiguousMinimumTranslationAxis,
                bestDepth,
                default,
                null,
                null);

        return new WheelRailCrossSectionPenetrationDepthResult(
            WheelRailCrossSectionPenetrationStatus.InteriorOverlap,
            bestDepth,
            bestAxis,
            bestRegion,
            bestEdge);
    }

    private static WheelRailCrossSectionPenetrationDepthResult Result(
        WheelRailCrossSectionPenetrationStatus status) =>
        new(status, 0d, default, null, null);

    private static bool IsStrictlyConvex(WheelRailClosedMaterialRegion2D region)
    {
        Orientation2d? winding = null;
        for (var i = 0; i < region.EdgeCount; i++)
        {
            var orientation = Geometry2d.Orient(
                region.Vertices[i],
                region.Vertices[(i + 1) % region.EdgeCount],
                region.Vertices[(i + 2) % region.EdgeCount]);

            if (orientation == Orientation2d.Collinear)
                return false;
            if (winding is null)
                winding = orientation;
            else if (winding.Value != orientation)
                return false;
        }

        return winding is not null;
    }

    private static bool EvaluateAxes(
        WheelRailClosedMaterialRegion2D axisRegion,
        WheelRailClosedMaterialRegion2D otherRegion,
        WheelRailPenetrationAxisRegion source,
        ref double bestDepth,
        ref Vector2d bestAxis,
        ref WheelRailPenetrationAxisRegion? bestRegion,
        ref int? bestEdge,
        ref bool ambiguousMinimumAxis)
    {
        var origin = axisRegion.Vertices[0];
        for (var edge = 0; edge < axisRegion.EdgeCount; edge++)
        {
            var start = axisRegion.Vertices[edge];
            var end = axisRegion.Vertices[(edge + 1) % axisRegion.EdgeCount];
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            if (!double.IsFinite(dx) || !double.IsFinite(dy))
                return false;

            var scale = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (scale == 0d || !double.IsFinite(scale))
                return false;

            var sx = dx / scale;
            var sy = dy / scale;
            var length = Math.Sqrt((sx * sx) + (sy * sy));
            if (!double.IsFinite(length) || length == 0d)
                return false;

            // Perpendicular to the edge; its sign is irrelevant to SAT.
            var axisX = sy / length;
            var axisY = -sx / length;
            if (!TryProject(axisRegion, origin, axisX, axisY, out var minA, out var maxA) ||
                !TryProject(otherRegion, origin, axisX, axisY, out var minB, out var maxB))
                return false;

            if (maxA < minB || maxB < minA)
                return false; // Topology said overlap; projection disagreement is numerically ambiguous.

            var movePositive = maxA - minB;
            var moveNegative = maxB - minA;
            var depth = Math.Min(movePositive, moveNegative);
            if (!double.IsFinite(depth) || depth < 0d)
                return false;

            if (depth < bestDepth)
            {
                ambiguousMinimumAxis = false;
                // Canonicalize the unoriented axis so reversing polygon winding does not reverse it.
                if (axisX < 0d || (axisX == 0d && axisY < 0d))
                {
                    axisX = -axisX;
                    axisY = -axisY;
                }

                bestDepth = depth;
                bestAxis = new Vector2d(axisX, axisY);
                bestRegion = source;
                bestEdge = edge;
            }
            else if (depth == bestDepth &&
                     (axisX < 0d || (axisX == 0d && axisY < 0d)
                         ? new Vector2d(-axisX, -axisY)
                         : new Vector2d(axisX, axisY)) != bestAxis)
            {
                // Equal-depth but geometrically distinct axes do not identify one stable face.
                // Exactly matching unoriented axes are duplicates, not a distinct-axis tie.
                ambiguousMinimumAxis = true;
            }
        }

        return true;
    }

    private static bool TryProject(
        WheelRailClosedMaterialRegion2D region,
        Vector2d origin,
        double axisX,
        double axisY,
        out double minimum,
        out double maximum)
    {
        minimum = double.PositiveInfinity;
        maximum = double.NegativeInfinity;

        foreach (var point in region.Vertices)
        {
            var dx = point.X - origin.X;
            var dy = point.Y - origin.Y;
            if (!double.IsFinite(dx) || !double.IsFinite(dy))
                return false;

            var projection = (dx * axisX) + (dy * axisY);
            if (!double.IsFinite(projection))
                return false;

            minimum = Math.Min(minimum, projection);
            maximum = Math.Max(maximum, projection);
        }

        return double.IsFinite(minimum) && double.IsFinite(maximum);
    }
}
