namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// A constant cross-section polygon extruded over an explicit finite track-local longitudinal interval.
/// </summary>
/// <remarks>
/// This is an axis-aligned mathematical prism: the supplied 2D material region is constant over
/// the entire longitudinal extent. The cross-section must already be expressed in the same
/// track-local lateral/vertical frame as any region compared with it. This is not a swept wheel,
/// curved rail, mesh, or inferred physical component.
/// </remarks>
public sealed class WheelRailExtrudedMaterialRegion3D
{
    /// <summary>Gets the closed material polygon in the shared track-local lateral/vertical plane.</summary>
    public WheelRailClosedMaterialRegion2D CrossSection { get; }

    /// <summary>Gets the explicit inclusive longitudinal extent in track-local metres.</summary>
    public WheelRailLongitudinalExtent LongitudinalExtent { get; }

    /// <summary>Creates a constant cross-section prism from explicit material and longitudinal bounds.</summary>
    public WheelRailExtrudedMaterialRegion3D(
        WheelRailClosedMaterialRegion2D crossSection,
        WheelRailLongitudinalExtent longitudinalExtent)
    {
        CrossSection = crossSection ?? throw new ArgumentNullException(nameof(crossSection));
        LongitudinalExtent = longitudinalExtent ?? throw new ArgumentNullException(nameof(longitudinalExtent));
    }
}

/// <summary>Topological relationship between two constant cross-section material prisms.</summary>
public enum WheelRailExtrudedMaterialRegion3DRelationship
{
    /// <summary>The closed prism sets have no common point.</summary>
    Separated,
    /// <summary>The closed prism sets intersect only on their boundaries.</summary>
    BoundaryTouching,
    /// <summary>The prism interiors share a non-empty three-dimensional region.</summary>
    InteriorOverlap
}

/// <summary>Classifies the exact product geometry of two explicitly bounded cross-section prisms.</summary>
/// <remarks>
/// This query combines exact represented-coordinate 2D polygon topology with exact interval topology.
/// It is valid only for constant cross-sections extruded parallel to the track-local longitudinal axis.
/// It does not model curvature, taper, swept motion, elastic deformation, tolerances, measurement
/// uncertainty, contact patches, penetration response, forces, loads, friction, support, or derailment.
/// </remarks>
public static class WheelRailExtrudedMaterialRegion3DRelationshipQuery
{
    /// <summary>Classifies two constant cross-section prisms in one shared track-local frame.</summary>
    public static WheelRailExtrudedMaterialRegion3DRelationship Classify(
        WheelRailExtrudedMaterialRegion3D first,
        WheelRailExtrudedMaterialRegion3D second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        var longitudinal = WheelRailLongitudinalExtentRelationshipQuery.Classify(
            first.LongitudinalExtent, second.LongitudinalExtent);
        if (longitudinal == WheelRailLongitudinalExtentRelationship.Separated)
            return WheelRailExtrudedMaterialRegion3DRelationship.Separated;

        var crossSection = WheelRailMaterialRegionRelationshipQuery.ClassifyCrossSections(
            first.CrossSection, second.CrossSection);
        if (crossSection == WheelRailMaterialRegionRelationship.Separated)
            return WheelRailExtrudedMaterialRegion3DRelationship.Separated;

        return longitudinal == WheelRailLongitudinalExtentRelationship.InteriorOverlap &&
               crossSection == WheelRailMaterialRegionRelationship.InteriorOverlap
            ? WheelRailExtrudedMaterialRegion3DRelationship.InteriorOverlap
            : WheelRailExtrudedMaterialRegion3DRelationship.BoundaryTouching;
    }
}
