using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Outcome of validating an explicitly selected wheel/rail material boundary feature pair.</summary>
public enum WheelRailMaterialContactNormalStatus
{
    /// <summary>The two placed regions belong to different longitudinal cross-sections.</summary>
    DifferentLongitudinalStation,
    /// <summary>The material regions are not in a boundary-touching relationship.</summary>
    RegionsNotBoundaryTouching,
    /// <summary>The supplied point is not on both explicitly selected boundary edges.</summary>
    ContactPointNotOnBothSelectedEdges,
    /// <summary>The selected outward normals do not oppose one another within angular tolerance.</summary>
    FeatureNormalsNotOpposed,
    /// <summary>The selected features support a wheel-to-rail oriented contact-normal candidate.</summary>
    Valid
}

/// <summary>Material-side normal evidence for one explicitly selected wheel/rail edge pair.</summary>
/// <param name="Status">The validation outcome.</param>
/// <param name="WheelOutwardNormal">Outward normal from wheel material, when both selected features are valid.</param>
/// <param name="RailOutwardNormal">Outward normal from rail material, when both selected features are valid.</param>
/// <param name="WheelToRailDirection">The wheel outward normal, oriented from wheel material toward rail material, when valid.</param>
public sealed record WheelRailMaterialContactNormalResult(
    WheelRailMaterialContactNormalStatus Status,
    Vector2d? WheelOutwardNormal,
    Vector2d? RailOutwardNormal,
    Vector2d? WheelToRailDirection);

/// <summary>
/// Validates a caller-selected pair of wheel/rail material boundary edges and derives an oriented normal candidate.
/// </summary>
/// <remarks>
/// The first region is wheel material and the second is rail material. The caller must explicitly select one
/// edge on each region and a shared cross-section point. The point must lie exactly on both selected edges,
/// the regions must be boundary-touching at the same longitudinal station, and their outward normals must
/// oppose within the supplied angular tolerance. This query does not select a contact feature, smooth corners,
/// infer a contact patch, apply a tolerance to geometry, or calculate penetration, load, force, friction, or support.
/// </remarks>
public static class WheelRailMaterialContactNormalQuery
{
    private const double DefaultAngularTolerance = 1e-10d;

    /// <summary>Validates an explicit material-boundary feature pair at a shared cross-section point.</summary>
    public static WheelRailMaterialContactNormalResult Evaluate(
        WheelRailPlacedMaterialRegion2D wheel,
        int wheelEdgeIndex,
        WheelRailPlacedMaterialRegion2D rail,
        int railEdgeIndex,
        Vector2d contactPoint,
        double angularTolerance = DefaultAngularTolerance)
    {
        ArgumentNullException.ThrowIfNull(wheel);
        ArgumentNullException.ThrowIfNull(rail);
        if (!double.IsFinite(angularTolerance) || angularTolerance <= 0d || angularTolerance >= 1d)
            throw new ArgumentOutOfRangeException(nameof(angularTolerance));
        if (!double.IsFinite(contactPoint.X) || !double.IsFinite(contactPoint.Y))
            throw new ArgumentOutOfRangeException(nameof(contactPoint), "The contact point must have finite coordinates.");

        // Validate caller-selected feature indices independently of whether the regions
        // happen to touch or share a longitudinal station.
        var wheelNormal = wheel.Region.GetOutwardUnitNormal(wheelEdgeIndex);
        var railNormal = rail.Region.GetOutwardUnitNormal(railEdgeIndex);

        if (wheel.LongitudinalOffsetMetres != rail.LongitudinalOffsetMetres)
            return Unavailable(WheelRailMaterialContactNormalStatus.DifferentLongitudinalStation);

        if (WheelRailMaterialRegionRelationshipQuery.Classify(wheel, rail) !=
            WheelRailMaterialRegionRelationship.BoundaryTouching)
            return Unavailable(WheelRailMaterialContactNormalStatus.RegionsNotBoundaryTouching);

        if (wheel.Region.Locate(contactPoint) != WheelRailMaterialRegionPointLocation.Boundary ||
            rail.Region.Locate(contactPoint) != WheelRailMaterialRegionPointLocation.Boundary ||
            !IsOnSelectedEdge(wheel.Region, wheelEdgeIndex, contactPoint) ||
            !IsOnSelectedEdge(rail.Region, railEdgeIndex, contactPoint))
            return Unavailable(WheelRailMaterialContactNormalStatus.ContactPointNotOnBothSelectedEdges);

        var cross = Math.Abs((wheelNormal.X * railNormal.Y) - (wheelNormal.Y * railNormal.X));
        var dot = (wheelNormal.X * railNormal.X) + (wheelNormal.Y * railNormal.Y);
        if (cross > angularTolerance || dot >= 0d)
            return Unavailable(WheelRailMaterialContactNormalStatus.FeatureNormalsNotOpposed);

        return new(
            WheelRailMaterialContactNormalStatus.Valid,
            wheelNormal,
            railNormal,
            wheelNormal);
    }

    private static bool IsOnSelectedEdge(
        WheelRailClosedMaterialRegion2D region,
        int edgeIndex,
        Vector2d point)
    {
        if ((uint)edgeIndex >= (uint)region.EdgeCount)
            throw new ArgumentOutOfRangeException(nameof(edgeIndex));

        var start = region.Vertices[edgeIndex];
        var end = region.Vertices[(edgeIndex + 1) % region.EdgeCount];
        return Geometry2d.Orient(start, end, point) == Orientation2d.Collinear &&
               point.X >= Math.Min(start.X, end.X) && point.X <= Math.Max(start.X, end.X) &&
               point.Y >= Math.Min(start.Y, end.Y) && point.Y <= Math.Max(start.Y, end.Y);
    }

    private static WheelRailMaterialContactNormalResult Unavailable(
        WheelRailMaterialContactNormalStatus status) => new(status, null, null, null);
}
