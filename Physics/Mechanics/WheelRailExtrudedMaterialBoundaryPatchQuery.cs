using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Outcome of validating a positive-area coincident boundary patch between two extruded material prisms.</summary>
public enum WheelRailExtrudedMaterialBoundaryPatchStatus
{
    /// <summary>The longitudinal extents do not overlap.</summary>
    LongitudinalExtentsSeparated,
    /// <summary>The longitudinal extents meet at only one station.</summary>
    LongitudinalOverlapHasZeroLength,
    /// <summary>The selected cross-section edges have no common segment of positive length.</summary>
    CrossSectionEdgeOverlapHasZeroLength,
    /// <summary>The selected features do not form a valid opposed side-face pair.</summary>
    SideFaceEvidenceUnavailable,
    /// <summary>The selected coincident boundary segment extrudes over a positive-length common interval.</summary>
    Valid
}

/// <summary>
/// Geometric dimensions of a rectangular coincident boundary patch in the constant-section prism model.
/// </summary>
/// <param name="Status">The validation outcome.</param>
/// <param name="CrossSectionStart">One endpoint of the shared cross-section boundary segment.</param>
/// <param name="CrossSectionEnd">The other endpoint of the shared cross-section boundary segment.</param>
/// <param name="CrossSectionLengthMetres">The shared segment length.</param>
/// <param name="LongitudinalStartMetres">Inclusive start of the common longitudinal interval.</param>
/// <param name="LongitudinalEndMetres">Inclusive end of the common longitudinal interval.</param>
/// <param name="LongitudinalLengthMetres">The positive length of the common longitudinal interval.</param>
/// <param name="AreaSquareMetres">The area of the rectangular coincident boundary patch.</param>
/// <param name="SideFaceEvidenceStatus">The underlying selected side-face validation status, when evaluated.</param>
public sealed record WheelRailExtrudedMaterialBoundaryPatchResult(
    WheelRailExtrudedMaterialBoundaryPatchStatus Status,
    Vector2d? CrossSectionStart,
    Vector2d? CrossSectionEnd,
    double? CrossSectionLengthMetres,
    double? LongitudinalStartMetres,
    double? LongitudinalEndMetres,
    double? LongitudinalLengthMetres,
    double? AreaSquareMetres,
    WheelRailExtrudedMaterialContactNormalStatus? SideFaceEvidenceStatus);

/// <summary>
/// Measures the coincident boundary rectangle formed by an explicitly selected pair of prism side faces.
/// </summary>
/// <remarks>
/// The caller selects one cross-section edge on each constant-section prism. The query requires those
/// edges to share a positive-length collinear segment, their outward normals to oppose, and the prisms
/// to share a positive-length longitudinal interval. The cross-section segment extruded over that interval
/// defines a rectangular coincident boundary patch in this geometric model.
///
/// This is not a physical pressure/contact solution. It does not infer a feature, establish that the
/// modeled bodies should physically interpenetrate or carry load, or calculate pressure, normal force,
/// friction, adhesion, support, or derailment response. Curved, tapered, swept, and deforming geometry
/// are outside this constant-section contract.
/// </remarks>
public static class WheelRailExtrudedMaterialBoundaryPatchQuery
{
    private const double DefaultAngularTolerance = 1e-10d;

    /// <summary>Evaluates the area of an explicit coincident side-face boundary patch.</summary>
    public static WheelRailExtrudedMaterialBoundaryPatchResult Evaluate(
        WheelRailExtrudedMaterialRegion3D wheel,
        int wheelEdgeIndex,
        WheelRailExtrudedMaterialRegion3D rail,
        int railEdgeIndex,
        double angularTolerance = DefaultAngularTolerance)
    {
        ArgumentNullException.ThrowIfNull(wheel);
        ArgumentNullException.ThrowIfNull(rail);
        if (!double.IsFinite(angularTolerance) || angularTolerance <= 0d || angularTolerance >= 1d)
            throw new ArgumentOutOfRangeException(nameof(angularTolerance));

        var wheelNormal = wheel.CrossSection.GetOutwardUnitNormal(wheelEdgeIndex);
        var railNormal = rail.CrossSection.GetOutwardUnitNormal(railEdgeIndex);

        var longitudinalStart = Math.Max(
            wheel.LongitudinalExtent.StartMetres, rail.LongitudinalExtent.StartMetres);
        var longitudinalEnd = Math.Min(
            wheel.LongitudinalExtent.EndMetres, rail.LongitudinalExtent.EndMetres);

        if (longitudinalEnd < longitudinalStart)
            return Unavailable(WheelRailExtrudedMaterialBoundaryPatchStatus.LongitudinalExtentsSeparated);

        if (longitudinalEnd == longitudinalStart)
            return Unavailable(WheelRailExtrudedMaterialBoundaryPatchStatus.LongitudinalOverlapHasZeroLength);

        var wheelStart = wheel.CrossSection.Vertices[wheelEdgeIndex];
        var wheelEnd = wheel.CrossSection.Vertices[(wheelEdgeIndex + 1) % wheel.CrossSection.EdgeCount];
        var railStart = rail.CrossSection.Vertices[railEdgeIndex];
        var railEnd = rail.CrossSection.Vertices[(railEdgeIndex + 1) % rail.CrossSection.EdgeCount];

        if (Geometry2d.Orient(wheelStart, wheelEnd, railStart) != Orientation2d.Collinear ||
            Geometry2d.Orient(wheelStart, wheelEnd, railEnd) != Orientation2d.Collinear)
            return Unavailable(WheelRailExtrudedMaterialBoundaryPatchStatus.CrossSectionEdgeOverlapHasZeroLength);

        var useX = Math.Abs(wheelEnd.X - wheelStart.X) >= Math.Abs(wheelEnd.Y - wheelStart.Y);
        var wheelMin = Math.Min(Coordinate(wheelStart, useX), Coordinate(wheelEnd, useX));
        var wheelMax = Math.Max(Coordinate(wheelStart, useX), Coordinate(wheelEnd, useX));
        var railMin = Math.Min(Coordinate(railStart, useX), Coordinate(railEnd, useX));
        var railMax = Math.Max(Coordinate(railStart, useX), Coordinate(railEnd, useX));
        var overlapMin = Math.Max(wheelMin, railMin);
        var overlapMax = Math.Min(wheelMax, railMax);

        if (overlapMax <= overlapMin)
            return Unavailable(WheelRailExtrudedMaterialBoundaryPatchStatus.CrossSectionEdgeOverlapHasZeroLength);

        var patchStart = FindEndpoint(wheelStart, wheelEnd, railStart, railEnd, overlapMin, useX);
        var patchEnd = FindEndpoint(wheelStart, wheelEnd, railStart, railEnd, overlapMax, useX);
        var dx = patchEnd.X - patchStart.X;
        var dy = patchEnd.Y - patchStart.Y;
        var scale = Math.Max(Math.Abs(dx), Math.Abs(dy));
        var crossSectionLength = scale * Math.Sqrt(((dx / scale) * (dx / scale)) + ((dy / scale) * (dy / scale)));
        var longitudinalLength = longitudinalEnd - longitudinalStart;
        var area = crossSectionLength * longitudinalLength;

        if (!double.IsFinite(crossSectionLength) || crossSectionLength <= 0d ||
            !double.IsFinite(longitudinalLength) || longitudinalLength <= 0d ||
            !double.IsFinite(area) || area <= 0d)
            throw new ArithmeticException("The coincident boundary patch dimensions or area are outside the finite positive binary64 range.");

        var sideFaceEvidence = WheelRailExtrudedMaterialContactNormalQuery.Evaluate(
            wheel, wheelEdgeIndex, rail, railEdgeIndex, patchStart, longitudinalStart, angularTolerance);

        if (sideFaceEvidence.Status != WheelRailExtrudedMaterialContactNormalStatus.Valid)
            return new(
                WheelRailExtrudedMaterialBoundaryPatchStatus.SideFaceEvidenceUnavailable,
                null, null, null, null, null, null, null, sideFaceEvidence.Status);

        return new(
            WheelRailExtrudedMaterialBoundaryPatchStatus.Valid,
            patchStart,
            patchEnd,
            crossSectionLength,
            longitudinalStart,
            longitudinalEnd,
            longitudinalLength,
            area,
            sideFaceEvidence.Status);
    }

    private static double Coordinate(Vector2d point, bool useX) => useX ? point.X : point.Y;

    private static Vector2d FindEndpoint(
        Vector2d aStart, Vector2d aEnd, Vector2d bStart, Vector2d bEnd,
        double coordinate, bool useX)
    {
        if (Coordinate(aStart, useX) == coordinate) return aStart;
        if (Coordinate(aEnd, useX) == coordinate) return aEnd;
        if (Coordinate(bStart, useX) == coordinate) return bStart;
        if (Coordinate(bEnd, useX) == coordinate) return bEnd;
        throw new ArithmeticException("The exact collinear segment overlap endpoint could not be resolved.");
    }

    private static WheelRailExtrudedMaterialBoundaryPatchResult Unavailable(
        WheelRailExtrudedMaterialBoundaryPatchStatus status) =>
        new(status, null, null, null, null, null, null, null, null);
}
