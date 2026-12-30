using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Outcome of validating caller-selected side-face features on two constant-section prisms.</summary>
public enum WheelRailExtrudedMaterialContactNormalStatus
{
    /// <summary>The supplied station is outside at least one prism's inclusive longitudinal extent.</summary>
    LongitudinalStationOutsideExtent,
    /// <summary>The cross-section material regions are not boundary-touching.</summary>
    CrossSectionsNotBoundaryTouching,
    /// <summary>The supplied point is not on both explicitly selected cross-section edges.</summary>
    ContactPointNotOnBothSelectedEdges,
    /// <summary>The selected cross-section outward normals do not oppose within angular tolerance.</summary>
    FeatureNormalsNotOpposed,
    /// <summary>The explicit side-face features support a wheel-to-rail cross-section normal candidate.</summary>
    Valid
}

/// <summary>Cross-section normal evidence for explicitly selected extruded wheel/rail side-face features.</summary>
/// <param name="Status">The validation outcome.</param>
/// <param name="LongitudinalStationMetres">The caller-supplied station, when the evidence is valid.</param>
/// <param name="WheelOutwardCrossSectionNormal">Wheel material outward normal in the lateral/vertical plane.</param>
/// <param name="RailOutwardCrossSectionNormal">Rail material outward normal in the lateral/vertical plane.</param>
/// <param name="WheelToRailCrossSectionDirection">The wheel outward normal oriented toward rail material.</param>
public sealed record WheelRailExtrudedMaterialContactNormalResult(
    WheelRailExtrudedMaterialContactNormalStatus Status,
    double? LongitudinalStationMetres,
    Vector2d? WheelOutwardCrossSectionNormal,
    Vector2d? RailOutwardCrossSectionNormal,
    Vector2d? WheelToRailCrossSectionDirection);

/// <summary>Validates an explicit pair of constant-prism side-face features at one supplied station.</summary>
/// <remarks>
/// The caller selects both cross-section edges, the shared lateral/vertical point, and the longitudinal
/// station. The station must lie within both inclusive extents. A valid result describes only the
/// cross-section components of the selected parallel side-face normals; their longitudinal components
/// are zero by construction of this constant-section prism model. It does not infer a contact feature,
/// physical contact patch, penetration, normal load, force, friction, support, or derailment response.
/// </remarks>
public static class WheelRailExtrudedMaterialContactNormalQuery
{
    private const double DefaultAngularTolerance = 1e-10d;

    /// <summary>Validates caller-selected side-face features for two explicitly bounded prisms.</summary>
    public static WheelRailExtrudedMaterialContactNormalResult Evaluate(
        WheelRailExtrudedMaterialRegion3D wheel,
        int wheelEdgeIndex,
        WheelRailExtrudedMaterialRegion3D rail,
        int railEdgeIndex,
        Vector2d crossSectionContactPoint,
        double longitudinalStationMetres,
        double angularTolerance = DefaultAngularTolerance)
    {
        ArgumentNullException.ThrowIfNull(wheel);
        ArgumentNullException.ThrowIfNull(rail);
        if (!double.IsFinite(longitudinalStationMetres))
            throw new ArgumentOutOfRangeException(nameof(longitudinalStationMetres));
        if (!double.IsFinite(angularTolerance) || angularTolerance <= 0d || angularTolerance >= 1d)
            throw new ArgumentOutOfRangeException(nameof(angularTolerance));

        var wheelNormal = wheel.CrossSection.GetOutwardUnitNormal(wheelEdgeIndex);
        var railNormal = rail.CrossSection.GetOutwardUnitNormal(railEdgeIndex);

        if (longitudinalStationMetres < wheel.LongitudinalExtent.StartMetres ||
            longitudinalStationMetres > wheel.LongitudinalExtent.EndMetres ||
            longitudinalStationMetres < rail.LongitudinalExtent.StartMetres ||
            longitudinalStationMetres > rail.LongitudinalExtent.EndMetres)
            return Unavailable(WheelRailExtrudedMaterialContactNormalStatus.LongitudinalStationOutsideExtent);

        if (WheelRailMaterialRegionRelationshipQuery.ClassifyCrossSections(
                wheel.CrossSection, rail.CrossSection) != WheelRailMaterialRegionRelationship.BoundaryTouching)
            return Unavailable(WheelRailExtrudedMaterialContactNormalStatus.CrossSectionsNotBoundaryTouching);

        if (wheel.CrossSection.Locate(crossSectionContactPoint) != WheelRailMaterialRegionPointLocation.Boundary ||
            rail.CrossSection.Locate(crossSectionContactPoint) != WheelRailMaterialRegionPointLocation.Boundary ||
            !IsOnSelectedEdge(wheel.CrossSection, wheelEdgeIndex, crossSectionContactPoint) ||
            !IsOnSelectedEdge(rail.CrossSection, railEdgeIndex, crossSectionContactPoint))
            return Unavailable(WheelRailExtrudedMaterialContactNormalStatus.ContactPointNotOnBothSelectedEdges);

        var cross = Math.Abs((wheelNormal.X * railNormal.Y) - (wheelNormal.Y * railNormal.X));
        var dot = (wheelNormal.X * railNormal.X) + (wheelNormal.Y * railNormal.Y);
        if (cross > angularTolerance || dot >= 0d)
            return Unavailable(WheelRailExtrudedMaterialContactNormalStatus.FeatureNormalsNotOpposed);

        return new(
            WheelRailExtrudedMaterialContactNormalStatus.Valid,
            longitudinalStationMetres,
            wheelNormal,
            railNormal,
            wheelNormal);
    }

    private static bool IsOnSelectedEdge(WheelRailClosedMaterialRegion2D region, int edgeIndex, Vector2d point)
    {
        var start = region.Vertices[edgeIndex];
        var end = region.Vertices[(edgeIndex + 1) % region.EdgeCount];
        return Geometry2d.Orient(start, end, point) == Orientation2d.Collinear &&
               point.X >= Math.Min(start.X, end.X) && point.X <= Math.Max(start.X, end.X) &&
               point.Y >= Math.Min(start.Y, end.Y) && point.Y <= Math.Max(start.Y, end.Y);
    }

    private static WheelRailExtrudedMaterialContactNormalResult Unavailable(
        WheelRailExtrudedMaterialContactNormalStatus status) => new(status, null, null, null, null);
}
