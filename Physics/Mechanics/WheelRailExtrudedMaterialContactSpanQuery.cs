namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Outcome of validating a positive-length longitudinal side-face contact-evidence span.</summary>
public enum WheelRailExtrudedMaterialContactSpanStatus
{
    /// <summary>The prism longitudinal extents have no common station.</summary>
    LongitudinalExtentsSeparated,
    /// <summary>The prism extents meet at one station but share no positive-length interval.</summary>
    LongitudinalOverlapHasZeroLength,
    /// <summary>The selected cross-section side-face evidence is not valid over the shared interval.</summary>
    CrossSectionEvidenceUnavailable,
    /// <summary>The caller-selected side-face witness and normal evidence persist over the shared interval.</summary>
    Valid
}

/// <summary>Geometric evidence for one selected side-face witness over a shared longitudinal interval.</summary>
/// <param name="Status">The validation outcome.</param>
/// <param name="LongitudinalStartMetres">Inclusive start of the common interval when valid.</param>
/// <param name="LongitudinalEndMetres">Inclusive end of the common interval when valid.</param>
/// <param name="WheelOutwardCrossSectionNormal">The selected wheel side-face outward normal.</param>
/// <param name="RailOutwardCrossSectionNormal">The selected rail side-face outward normal.</param>
/// <param name="WheelToRailCrossSectionDirection">The wheel-to-rail cross-section direction.</param>
/// <param name="CrossSectionEvidenceStatus">The underlying single-station validation status, when evaluated.</param>
public sealed record WheelRailExtrudedMaterialContactSpanResult(
    WheelRailExtrudedMaterialContactSpanStatus Status,
    double? LongitudinalStartMetres,
    double? LongitudinalEndMetres,
    TheSingularityWorkshop.Physics.Spatial.Vector2d? WheelOutwardCrossSectionNormal,
    TheSingularityWorkshop.Physics.Spatial.Vector2d? RailOutwardCrossSectionNormal,
    TheSingularityWorkshop.Physics.Spatial.Vector2d? WheelToRailCrossSectionDirection,
    WheelRailExtrudedMaterialContactNormalStatus? CrossSectionEvidenceStatus);

/// <summary>Extends explicit side-face point evidence across the positive-length overlap of two constant-section prisms.</summary>
/// <remarks>
/// The caller still selects both cross-section edges and their shared point. The query intersects the
/// caller-supplied longitudinal intervals and validates the existing side-face predicates at the overlap
/// start. Because both cross-sections are constant and their side faces are parallel extrusions, that
/// same point and cross-section normal evidence is invariant throughout the returned interval.
/// This is a geometric witness span, not a measured or inferred physical contact patch; no area, load,
/// force, friction, support, or derailment response is calculated.
/// </remarks>
public static class WheelRailExtrudedMaterialContactSpanQuery
{
    /// <summary>Validates an explicit side-face witness over the positive-length overlap of two prisms.</summary>
    public static WheelRailExtrudedMaterialContactSpanResult Evaluate(
        WheelRailExtrudedMaterialRegion3D wheel,
        int wheelEdgeIndex,
        WheelRailExtrudedMaterialRegion3D rail,
        int railEdgeIndex,
        TheSingularityWorkshop.Physics.Spatial.Vector2d crossSectionContactPoint,
        double angularTolerance = 1e-10d)
    {
        ArgumentNullException.ThrowIfNull(wheel);
        ArgumentNullException.ThrowIfNull(rail);

        var start = Math.Max(wheel.LongitudinalExtent.StartMetres, rail.LongitudinalExtent.StartMetres);
        var end = Math.Min(wheel.LongitudinalExtent.EndMetres, rail.LongitudinalExtent.EndMetres);

        if (end < start)
            return Unavailable(WheelRailExtrudedMaterialContactSpanStatus.LongitudinalExtentsSeparated);

        if (end == start)
            return Unavailable(WheelRailExtrudedMaterialContactSpanStatus.LongitudinalOverlapHasZeroLength);

        var evidence = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            wheel, wheelEdgeIndex, rail, railEdgeIndex, crossSectionContactPoint, start, angularTolerance);

        if (evidence.Status != WheelRailExtrudedMaterialContactNormalStatus.Valid)
            return new(
                WheelRailExtrudedMaterialContactSpanStatus.CrossSectionEvidenceUnavailable,
                null, null, null, null, null, evidence.Status);

        return new(
            WheelRailExtrudedMaterialContactSpanStatus.Valid,
            start,
            end,
            evidence.WheelOutwardCrossSectionNormal,
            evidence.RailOutwardCrossSectionNormal,
            evidence.WheelToRailCrossSectionDirection,
            evidence.Status);
    }

    private static WheelRailExtrudedMaterialContactSpanResult Unavailable(
        WheelRailExtrudedMaterialContactSpanStatus status) =>
        new(status, null, null, null, null, null, null);
}
