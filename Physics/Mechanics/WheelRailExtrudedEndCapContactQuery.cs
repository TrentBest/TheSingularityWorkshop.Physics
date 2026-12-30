using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Identifies one of the two planar end caps of a constant-section prism.</summary>
public enum WheelRailExtrudedEndFace
{
    /// <summary>Cap at the inclusive start station; outward normal is negative longitudinal.</summary>
    Start,
    /// <summary>Cap at the inclusive end station; outward normal is positive longitudinal.</summary>
    End
}

/// <summary>Outcome of validating a caller-selected pair of extruded-prism end caps.</summary>
public enum WheelRailExtrudedEndCapContactStatus
{
    /// <summary>The selected end caps do not occupy the same longitudinal station.</summary>
    EndCapsAtDifferentStations,
    /// <summary>The selected end-cap outward normals point in the same direction.</summary>
    EndCapNormalsNotOpposed,
    /// <summary>The supplied cross-section point is outside at least one end-cap polygon.</summary>
    PointOutsideEndCapIntersection,
    /// <summary>The selected end caps share the supplied geometric witness point.</summary>
    Valid
}

/// <summary>Geometric evidence for an explicitly selected pair of extruded-prism end caps.</summary>
/// <param name="Status">The validation outcome.</param>
/// <param name="LongitudinalStationMetres">The common end-cap station when valid.</param>
/// <param name="WheelEndCapOutwardLongitudinalNormal">The wheel end-cap outward normal component.</param>
/// <param name="RailEndCapOutwardLongitudinalNormal">The rail end-cap outward normal component.</param>
/// <param name="WheelToRailLongitudinalDirection">The wheel end-cap outward direction toward the opposing cap.</param>
/// <param name="CrossSectionPoint">The caller-supplied point shared by both closed end-cap polygons.</param>
public sealed record WheelRailExtrudedEndCapContactResult(
    WheelRailExtrudedEndCapContactStatus Status,
    double? LongitudinalStationMetres,
    double? WheelEndCapOutwardLongitudinalNormal,
    double? RailEndCapOutwardLongitudinalNormal,
    double? WheelToRailLongitudinalDirection,
    Vector2d? CrossSectionPoint);

/// <summary>Validates an explicit shared point on two caller-selected extruded-prism end caps.</summary>
/// <remarks>
/// End caps are the cross-section polygons at the explicitly selected start or end stations.
/// The selected stations must be exactly equal and the selected outward normals must oppose.
/// The cross-section point may be inside or on the boundary of both closed polygons. This query
/// reports a point witness only; it does not calculate an overlap area, contact patch, load,
/// force, friction, support, or physical response. The caller remains responsible for selecting
/// the intended material features and shared coordinate frame.
/// </remarks>
public static class WheelRailExtrudedEndCapContactQuery
{
    /// <summary>Validates one shared cross-section point on two explicitly selected end caps.</summary>
    public static WheelRailExtrudedEndCapContactResult Evaluate(
        WheelRailExtrudedMaterialRegion3D wheel,
        WheelRailExtrudedEndFace wheelEnd,
        WheelRailExtrudedMaterialRegion3D rail,
        WheelRailExtrudedEndFace railEnd,
        Vector2d crossSectionPoint)
    {
        ArgumentNullException.ThrowIfNull(wheel);
        ArgumentNullException.ThrowIfNull(rail);
        if (wheelEnd is not WheelRailExtrudedEndFace.Start and not WheelRailExtrudedEndFace.End)
            throw new ArgumentOutOfRangeException(nameof(wheelEnd));
        if (railEnd is not WheelRailExtrudedEndFace.Start and not WheelRailExtrudedEndFace.End)
            throw new ArgumentOutOfRangeException(nameof(railEnd));

        var wheelStation = Station(wheel.LongitudinalExtent, wheelEnd);
        var railStation = Station(rail.LongitudinalExtent, railEnd);
        if (wheelStation != railStation)
            return Unavailable(WheelRailExtrudedEndCapContactStatus.EndCapsAtDifferentStations);

        var wheelNormal = wheelEnd == WheelRailExtrudedEndFace.Start ? -1d : 1d;
        var railNormal = railEnd == WheelRailExtrudedEndFace.Start ? -1d : 1d;
        if (wheelNormal == railNormal)
            return Unavailable(WheelRailExtrudedEndCapContactStatus.EndCapNormalsNotOpposed);

        if (wheel.CrossSection.Locate(crossSectionPoint) == WheelRailMaterialRegionPointLocation.Outside ||
            rail.CrossSection.Locate(crossSectionPoint) == WheelRailMaterialRegionPointLocation.Outside)
            return Unavailable(WheelRailExtrudedEndCapContactStatus.PointOutsideEndCapIntersection);

        return new(
            WheelRailExtrudedEndCapContactStatus.Valid,
            wheelStation,
            wheelNormal,
            railNormal,
            wheelNormal,
            crossSectionPoint);
    }

    private static double Station(WheelRailLongitudinalExtent extent, WheelRailExtrudedEndFace end) =>
        end == WheelRailExtrudedEndFace.Start ? extent.StartMetres : extent.EndMetres;

    private static WheelRailExtrudedEndCapContactResult Unavailable(WheelRailExtrudedEndCapContactStatus status) =>
        new(status, null, null, null, null, null);
}
