using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Topological relationship between two placed wheel/rail cross-section material regions.</summary>
public enum WheelRailMaterialRegionRelationship
{
    /// <summary>The region boundaries and interiors are disjoint in the shared cross-section.</summary>
    Separated,
    /// <summary>The regions meet at one or more boundary points or shared boundary intervals, without interior overlap.</summary>
    BoundaryTouching,
    /// <summary>The material interiors overlap in the shared cross-section.</summary>
    InteriorOverlap,
    /// <summary>The regions are at different longitudinal stations and cannot be compared as one cross-section.</summary>
    DifferentLongitudinalStation
}

/// <summary>Classifies the 2D relationship of two explicitly placed wheel/rail material regions.</summary>
/// <remarks>
/// This query compares closed polygon regions in the same track-local cross-section only.
/// It does not calculate 3D contact, contact patches, penetration response, normals between bodies,
/// normal load, forces, friction, support, or derailment. Exact represented-coordinate predicates
/// are used; no physical tolerance or measurement uncertainty is implied.
/// </remarks>
public static class WheelRailMaterialRegionRelationshipQuery
{
    /// <summary>Classifies two placed material regions at a shared longitudinal station.</summary>
    /// <returns>The topological relationship, or DifferentLongitudinalStation when the 2D comparison is inapplicable.</returns>
    public static WheelRailMaterialRegionRelationship Classify(
        WheelRailPlacedMaterialRegion2D first,
        WheelRailPlacedMaterialRegion2D second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (first.LongitudinalOffsetMetres != second.LongitudinalOffsetMetres)
            return WheelRailMaterialRegionRelationship.DifferentLongitudinalStation;

        return ClassifyCrossSections(first.Region, second.Region);
    }

    /// <summary>Classifies two closed material regions already expressed in one shared cross-section plane.</summary>
    /// <remarks>
    /// Unlike the placed-region overload, this overload has no longitudinal station to compare.
    /// Callers must establish that both regions use the same track-local frame and units.
    /// </remarks>
    public static WheelRailMaterialRegionRelationship ClassifyCrossSections(
        WheelRailClosedMaterialRegion2D first,
        WheelRailClosedMaterialRegion2D second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        var a = first;
        var b = second;
        var boundaryContact = false;

        for (var i = 0; i < a.EdgeCount; i++)
        {
            var aStart = a.Vertices[i];
            var aEnd = a.Vertices[(i + 1) % a.EdgeCount];
            for (var j = 0; j < b.EdgeCount; j++)
            {
                var bStart = b.Vertices[j];
                var bEnd = b.Vertices[(j + 1) % b.EdgeCount];
                var intersection = Geometry2dSegments.ClassifyIntersection(
                    aStart, aEnd, bStart, bEnd);

                if (intersection == SegmentIntersectionKind2d.ProperIntersection)
                    return WheelRailMaterialRegionRelationship.InteriorOverlap;

                if (intersection != SegmentIntersectionKind2d.Disjoint)
                    boundaryContact = true;
            }
        }

        // Strict containment and coincident boundaries have no proper edge crossing.
        // Test vertices, interior witnesses, and one point in the open span of every edge.
        // With no proper boundary crossings, each open edge span is wholly inside or outside
        // the other simple polygon; an edge-interior sample therefore detects vertex-only
        // boundary configurations whose material sectors overlap.
        if (a.Vertices.Any(point => b.Locate(point) == WheelRailMaterialRegionPointLocation.Inside) ||
            b.Vertices.Any(point => a.Locate(point) == WheelRailMaterialRegionPointLocation.Inside) ||
            b.Locate(a.InteriorWitness) == WheelRailMaterialRegionPointLocation.Inside ||
            a.Locate(b.InteriorWitness) == WheelRailMaterialRegionPointLocation.Inside ||
            Enumerable.Range(0, a.EdgeCount).Any(i =>
                b.Locate(Midpoint(a.Vertices[i], a.Vertices[(i + 1) % a.EdgeCount])) ==
                WheelRailMaterialRegionPointLocation.Inside) ||
            Enumerable.Range(0, b.EdgeCount).Any(i =>
                a.Locate(Midpoint(b.Vertices[i], b.Vertices[(i + 1) % b.EdgeCount])) ==
                WheelRailMaterialRegionPointLocation.Inside))
            return WheelRailMaterialRegionRelationship.InteriorOverlap;

        return boundaryContact
            ? WheelRailMaterialRegionRelationship.BoundaryTouching
            : WheelRailMaterialRegionRelationship.Separated;
    }
    private static Vector2d Midpoint(Vector2d first, Vector2d second) =>
        new(first.X / 2d + second.X / 2d, first.Y / 2d + second.Y / 2d);

}
