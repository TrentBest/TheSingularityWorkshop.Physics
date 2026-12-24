using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Describes how much direction information the wheel/rail boundary query supports.</summary>
public enum WheelRailContactNormalStatus
{
    /// <summary>A nonzero closest-point gap supplies a directed wheel-to-rail direction.</summary>
    GapDirection,
    /// <summary>Both closest segments are smooth, parallel interior regions; only an unoriented normal axis is known.</summary>
    UniqueUnorientedAxis,
    /// <summary>Corner, endpoint, or nonparallel geometry prevents a unique normal axis.</summary>
    Ambiguous,
    /// <summary>The boundaries intersect or do not represent a touching contact candidate.</summary>
    Unavailable
}

/// <summary>Conservative normal-direction evidence derived from a wheel/rail boundary query.</summary>
/// <remarks>
/// The vector uses X=lateral and Y=vertical in the track-local cross-section plane. A gap direction is
/// oriented from the wheel witness point toward the rail witness point. A zero-gap normal is only an
/// unoriented axis; its sign is deliberately not guessed from profile winding or component kind.
/// </remarks>
public sealed record WheelRailContactNormalResult(
    WheelRailContactNormalStatus Status,
    Vector3d? Direction,
    bool IsOriented);

/// <summary>Estimates only the direction information justified by a wheel/rail boundary query.</summary>
public static class WheelRailContactNormalQuery
{
    private const double DefaultAngularTolerance = 1e-10d;
    private const double DefaultEndpointTolerance = 1e-10d;

    /// <summary>
    /// Estimates a gap direction or a conservative zero-gap normal axis from the exact closest
    /// segment pair reported by <paramref name="contact"/>.
    /// </summary>
    /// <remarks>
    /// A nonzero measured gap yields a directed wheel-to-rail vector for separated or tolerance-touching boundaries. At zero gap, the two
    /// source segments must be parallel and neither witness may coincide with an interior polyline vertex. An outer open-profile endpoint
    /// is permitted when both local segments are parallel; its axis remains unoriented. Interior
    /// corners/cusps and nonparallel closest segments are reported as ambiguous. Proper crossings and collinear overlap are unavailable.
    /// This does not identify the material-facing side, contact force, or normal load.
    /// </remarks>
    public static WheelRailContactNormalResult Evaluate(
        WheelRailProfileContactResult contact,
        WheelRailCrossSectionProfile wheelProfile,
        WheelRailProfilePlacement wheelPlacement,
        WheelRailCrossSectionProfile railProfile,
        WheelRailProfilePlacement railPlacement,
        double angularTolerance = DefaultAngularTolerance,
        double endpointToleranceMetres = DefaultEndpointTolerance)
    {
        ArgumentNullException.ThrowIfNull(contact);
        ArgumentNullException.ThrowIfNull(wheelProfile);
        ArgumentNullException.ThrowIfNull(wheelPlacement);
        ArgumentNullException.ThrowIfNull(railProfile);
        ArgumentNullException.ThrowIfNull(railPlacement);
        if (wheelProfile.Kind != WheelRailProfileKind.Wheel)
            throw new ArgumentException("The first profile must be a wheel profile.", nameof(wheelProfile));
        if (railProfile.Kind != WheelRailProfileKind.Rail)
            throw new ArgumentException("The second profile must be a rail profile.", nameof(railProfile));
        if (!double.IsFinite(angularTolerance) || angularTolerance <= 0d || angularTolerance >= 1d)
            throw new ArgumentOutOfRangeException(nameof(angularTolerance));
        if (!double.IsFinite(endpointToleranceMetres) || endpointToleranceMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(endpointToleranceMetres));

        if (contact.Relationship == WheelRailProfileRelationship.Intersecting)
            return new(WheelRailContactNormalStatus.Unavailable, null, false);

        var wheelPoint = new Vector3d(contact.WheelPoint.LateralMetres, contact.WheelPoint.VerticalMetres, 0d);
        var railPoint = new Vector3d(contact.RailPoint.LateralMetres, contact.RailPoint.VerticalMetres, 0d);
        var gap = railPoint - wheelPoint;
        if (contact.MinimumDistanceMetres > 0d && gap.Magnitude > 0d)
            return new(WheelRailContactNormalStatus.GapDirection, gap.Normalized(), true);
        if (contact.Relationship != WheelRailProfileRelationship.Touching)
            return new(WheelRailContactNormalStatus.Unavailable, null, false);

        if (contact.WheelSegmentIndex < 0 || contact.WheelSegmentIndex >= wheelProfile.Points.Count - 1)
            throw new ArgumentOutOfRangeException(nameof(contact), "Wheel segment index is outside the supplied profile.");
        if (contact.RailSegmentIndex < 0 || contact.RailSegmentIndex >= railProfile.Points.Count - 1)
            throw new ArgumentOutOfRangeException(nameof(contact), "Rail segment index is outside the supplied profile.");

        var wheelPoints = wheelPlacement.ToTrackLocalPoints(wheelProfile);
        var railPoints = railPlacement.ToTrackLocalPoints(railProfile);
        var wi = contact.WheelSegmentIndex;
        var ri = contact.RailSegmentIndex;
        var wa = new Vector3d(wheelPoints[wi].Z, wheelPoints[wi].Y, 0d);
        var wb = new Vector3d(wheelPoints[wi + 1].Z, wheelPoints[wi + 1].Y, 0d);
        var ra = new Vector3d(railPoints[ri].Z, railPoints[ri].Y, 0d);
        var rb = new Vector3d(railPoints[ri + 1].Z, railPoints[ri + 1].Y, 0d);

        if (AtInteriorVertex(wheelPoint, wheelPoints, endpointToleranceMetres) ||
            AtInteriorVertex(railPoint, railPoints, endpointToleranceMetres))
            return new(WheelRailContactNormalStatus.Ambiguous, null, false);

        var wheelTangent = (wb - wa).Normalized();
        var railTangent = (rb - ra).Normalized();
        var cross = Math.Abs((wheelTangent.X * railTangent.Y) - (wheelTangent.Y * railTangent.X));
        if (cross > angularTolerance)
            return new(WheelRailContactNormalStatus.Ambiguous, null, false);

        // A normal axis is signless. Canonicalize only for stable serialization; do not
        // imply that this sign points out of either solid.
        var normal = new Vector3d(-wheelTangent.Y, wheelTangent.X, 0d).Normalized();
        if (normal.X < -angularTolerance ||
            (Math.Abs(normal.X) <= angularTolerance && normal.Y < 0d))
            normal = -normal;

        return new(WheelRailContactNormalStatus.UniqueUnorientedAxis, normal, false);
    }

    private static bool AtInteriorVertex(Vector3d point, IReadOnlyList<Vector3d> points, double tolerance)
    {
        for (var index = 1; index < points.Count - 1; index++)
        {
            var vertex = new Vector3d(points[index].Z, points[index].Y, 0d);
            if (Vector3d.Distance(point, vertex) <= tolerance)
                return true;
        }
        return false;
    }
}
