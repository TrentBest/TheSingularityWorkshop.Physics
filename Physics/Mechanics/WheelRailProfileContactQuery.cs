namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Geometric relationship between two open cross-section polylines.</summary>
public enum WheelRailProfileRelationship
{
    /// <summary>The closest boundary points are farther apart than the supplied tolerance.</summary>
    Separated,
    /// <summary>The boundaries meet or their minimum distance is within the supplied tolerance.</summary>
    Touching,
    /// <summary>The boundaries properly cross or share a collinear interval.</summary>
    Intersecting
}

/// <summary>Closest-point result for two placed wheel/rail profile boundaries.</summary>
/// <remarks>Coordinates are expressed as lateral (Z) and vertical (Y) track-local metres.</remarks>
public sealed record WheelRailProfileContactResult(
    WheelRailProfileRelationship Relationship,
    double MinimumDistanceMetres,
    WheelRailProfilePoint WheelPoint,
    WheelRailProfilePoint RailPoint,
    int WheelSegmentIndex,
    int RailSegmentIndex);

/// <summary>
/// Finds the minimum boundary-to-boundary distance between one placed wheel profile and one placed rail profile.
/// </summary>
/// <remarks>
/// This is a 2D open-polyline boundary query in the track-local cross-section plane. Proper segment crossings
/// and collinear overlap are classified as intersecting; endpoint contact and distances within tolerance are
/// touching. It does not interpret either polyline as a filled solid and therefore cannot determine solid
/// penetration, material overlap, contact patches, normals, forces, or load distribution.
/// </remarks>
public static class WheelRailProfileContactQuery
{
    private readonly record struct Point(double X, double Y);
    private readonly record struct Candidate(double DistanceSquared, Point A, Point B, int AIndex, int BIndex);
    private enum SegmentHit { None, Endpoint, ProperCrossing, CollinearOverlap }

    /// <summary>Queries two placed profiles using a nonnegative distance tolerance in metres.</summary>
    public static WheelRailProfileContactResult Evaluate(
        WheelRailCrossSectionProfile wheelProfile,
        WheelRailProfilePlacement wheelPlacement,
        WheelRailCrossSectionProfile railProfile,
        WheelRailProfilePlacement railPlacement,
        double toleranceMetres)
    {
        ArgumentNullException.ThrowIfNull(wheelProfile);
        ArgumentNullException.ThrowIfNull(wheelPlacement);
        ArgumentNullException.ThrowIfNull(railProfile);
        ArgumentNullException.ThrowIfNull(railPlacement);
        if (wheelProfile.Kind != WheelRailProfileKind.Wheel)
            throw new ArgumentException("The first profile must be a wheel profile.", nameof(wheelProfile));
        if (railProfile.Kind != WheelRailProfileKind.Rail)
            throw new ArgumentException("The second profile must be a rail profile.", nameof(railProfile));
        if (!double.IsFinite(toleranceMetres) || toleranceMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(toleranceMetres), "Tolerance must be finite and nonnegative.");

        var wheel = wheelPlacement.ToTrackLocalPoints(wheelProfile)
            .Select(p => new Point(p.Z, p.Y)).ToArray();
        var rail = railPlacement.ToTrackLocalPoints(railProfile)
            .Select(p => new Point(p.Z, p.Y)).ToArray();

        Candidate? best = null;
        var hasEndpointTouch = false;
        var hasIntersection = false;
        for (var wi = 0; wi < wheel.Length - 1; wi++)
        for (var ri = 0; ri < rail.Length - 1; ri++)
        {
            var hit = Classify(wheel[wi], wheel[wi + 1], rail[ri], rail[ri + 1], toleranceMetres);
            if (hit is SegmentHit.ProperCrossing or SegmentHit.CollinearOverlap)
            {
                hasIntersection = true;
                var witness = IntersectionWitness(wheel[wi], wheel[wi + 1], rail[ri], rail[ri + 1], hit);
                best = new Candidate(0d, witness, witness, wi, ri);
                break;
            }
            if (hit == SegmentHit.Endpoint)
            {
                hasEndpointTouch = true;
                var witness = TouchWitness(wheel[wi], wheel[wi + 1], rail[ri], rail[ri + 1], toleranceMetres);
                best = new Candidate(0d, witness, witness, wi, ri);
                continue;
            }

            Consider(ref best, Closest(wheel[wi], rail[ri], wi, ri));
            Consider(ref best, Closest(wheel[wi], rail[ri + 1], wi, ri));
            Consider(ref best, Closest(wheel[wi + 1], rail[ri], wi, ri));
            Consider(ref best, Closest(wheel[wi + 1], rail[ri + 1], wi, ri));
            Consider(ref best, PointToSegment(rail[ri], wheel[wi], wheel[wi + 1], wi, ri, true));
            Consider(ref best, PointToSegment(rail[ri + 1], wheel[wi], wheel[wi + 1], wi, ri, true));
            Consider(ref best, PointToSegment(wheel[wi], rail[ri], rail[ri + 1], wi, ri, false));
            Consider(ref best, PointToSegment(wheel[wi + 1], rail[ri], rail[ri + 1], wi, ri, false));
        }

        var selected = best ?? throw new InvalidOperationException("Profiles must contain at least one segment.");
        var distance = Math.Sqrt(selected.DistanceSquared);
        var relationship = hasIntersection
            ? WheelRailProfileRelationship.Intersecting
            : hasEndpointTouch || distance <= toleranceMetres
                ? WheelRailProfileRelationship.Touching
                : WheelRailProfileRelationship.Separated;

        return new WheelRailProfileContactResult(
            relationship, distance,
            new WheelRailProfilePoint(selected.A.X, selected.A.Y),
            new WheelRailProfilePoint(selected.B.X, selected.B.Y),
            selected.AIndex, selected.BIndex);
    }

    private static void Consider(ref Candidate? best, Candidate candidate)
    {
        if (best is null || candidate.DistanceSquared < best.Value.DistanceSquared)
            best = candidate;
    }

    private static Candidate Closest(Point a, Point b, int ai, int bi) =>
        new(SquaredDistance(a, b), a, b, ai, bi);

    private static Candidate PointToSegment(Point p, Point a, Point b, int ai, int bi, bool pointIsA)
    {
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var lengthSquared = (dx * dx) + (dy * dy);
        var t = Math.Clamp((((p.X - a.X) * dx) + ((p.Y - a.Y) * dy)) / lengthSquared, 0d, 1d);
        var q = new Point(a.X + (t * dx), a.Y + (t * dy));
        return pointIsA
            ? new Candidate(SquaredDistance(p, q), p, q, ai, bi)
            : new Candidate(SquaredDistance(q, p), q, p, ai, bi);
    }

    private static double SquaredDistance(Point a, Point b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return (dx * dx) + (dy * dy);
    }

    private static double Cross(Point a, Point b, Point c) =>
        ((b.X - a.X) * (c.Y - a.Y)) - ((b.Y - a.Y) * (c.X - a.X));

    private static SegmentHit Classify(Point a, Point b, Point c, Point d, double tolerance)
    {
        var abLength = Math.Sqrt(SquaredDistance(a, b));
        var cdLength = Math.Sqrt(SquaredDistance(c, d));
        var scale = Math.Max(1d, Math.Max(abLength, cdLength));
        var orientationEpsilon = 1e-14d * scale * scale;
        var abDistanceTolerance = (tolerance * abLength) + orientationEpsilon;
        var cdDistanceTolerance = (tolerance * cdLength) + orientationEpsilon;
        var o1 = Cross(a, b, c);
        var o2 = Cross(a, b, d);
        var o3 = Cross(c, d, a);
        var o4 = Cross(c, d, b);

        // A proper crossing is based on robust orientation signs, not the user contact tolerance.
        if (((o1 > orientationEpsilon && o2 < -orientationEpsilon) ||
             (o1 < -orientationEpsilon && o2 > orientationEpsilon)) &&
            ((o3 > orientationEpsilon && o4 < -orientationEpsilon) ||
             (o3 < -orientationEpsilon && o4 > orientationEpsilon)))
            return SegmentHit.ProperCrossing;

        var cOn = Math.Abs(o1) <= abDistanceTolerance && WithinBounds(c, a, b, tolerance);
        var dOn = Math.Abs(o2) <= abDistanceTolerance && WithinBounds(d, a, b, tolerance);
        var aOn = Math.Abs(o3) <= cdDistanceTolerance && WithinBounds(a, c, d, tolerance);
        var bOn = Math.Abs(o4) <= cdDistanceTolerance && WithinBounds(b, c, d, tolerance);
        if (!(cOn || dOn || aOn || bOn))
            return SegmentHit.None;

        // Only numerically collinear lines can share an interval. A small positive gap
        // must remain a tolerance-based touch, never be promoted to geometric overlap.
        var collinear = Math.Abs(o1) <= orientationEpsilon && Math.Abs(o2) <= orientationEpsilon &&
                        Math.Abs(o3) <= orientationEpsilon && Math.Abs(o4) <= orientationEpsilon;
        if (collinear)
        {
            var useX = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y);
            var a0 = useX ? a.X : a.Y;
            var a1 = useX ? b.X : b.Y;
            var c0 = useX ? c.X : c.Y;
            var c1 = useX ? d.X : d.Y;
            var overlap = Math.Min(Math.Max(a0, a1), Math.Max(c0, c1)) -
                          Math.Max(Math.Min(a0, a1), Math.Min(c0, c1));
            return overlap > tolerance ? SegmentHit.CollinearOverlap : SegmentHit.Endpoint;
        }
        return SegmentHit.Endpoint;
    }

    private static bool WithinBounds(Point p, Point a, Point b, double tolerance) =>
        p.X >= Math.Min(a.X, b.X) - tolerance && p.X <= Math.Max(a.X, b.X) + tolerance &&
        p.Y >= Math.Min(a.Y, b.Y) - tolerance && p.Y <= Math.Max(a.Y, b.Y) + tolerance;

    private static Point TouchWitness(Point a, Point b, Point c, Point d, double tolerance)
    {
        var r = new Point(b.X - a.X, b.Y - a.Y);
        var s = new Point(d.X - c.X, d.Y - c.Y);
        var denominator = (r.X * s.Y) - (r.Y * s.X);
        if (denominator != 0d)
        {
            var t = (((c.X - a.X) * s.Y) - ((c.Y - a.Y) * s.X)) / denominator;
            return new Point(a.X + (t * r.X), a.Y + (t * r.Y));
        }

        foreach (var p in new[] { a, b })
            if (Math.Abs(Cross(c, d, p)) <= tolerance * Math.Max(1d, Math.Sqrt(SquaredDistance(c, d))) &&
                WithinBounds(p, c, d, tolerance))
                return p;
        foreach (var p in new[] { c, d })
            if (Math.Abs(Cross(a, b, p)) <= tolerance * Math.Max(1d, Math.Sqrt(SquaredDistance(a, b))) &&
                WithinBounds(p, a, b, tolerance))
                return p;
        foreach (var p in new[] { a, b })
        foreach (var q in new[] { c, d })
            if (SquaredDistance(p, q) <= tolerance * tolerance + 1e-28d)
                return new Point((p.X + q.X) / 2d, (p.Y + q.Y) / 2d);
        return a;
    }

    private static Point IntersectionWitness(Point a, Point b, Point c, Point d, SegmentHit hit)
    {
        if (hit == SegmentHit.CollinearOverlap)
        {
            var useX = Math.Abs(b.X - a.X) >= Math.Abs(b.Y - a.Y);
            var a0 = useX ? a.X : a.Y;
            var a1 = useX ? b.X : b.Y;
            var c0 = useX ? c.X : c.Y;
            var c1 = useX ? d.X : d.Y;
            var coordinate = (Math.Max(Math.Min(a0, a1), Math.Min(c0, c1)) +
                              Math.Min(Math.Max(a0, a1), Math.Max(c0, c1))) / 2d;
            var delta = useX ? b.X - a.X : b.Y - a.Y;
            var t = (coordinate - a0) / delta;
            return new Point(a.X + (t * (b.X - a.X)), a.Y + (t * (b.Y - a.Y)));
        }
        var r = new Point(b.X - a.X, b.Y - a.Y);
        var s = new Point(d.X - c.X, d.Y - c.Y);
        var denominator = (r.X * s.Y) - (r.Y * s.X);
        var tCross = (((c.X - a.X) * s.Y) - ((c.Y - a.Y) * s.X)) / denominator;
        return new Point(a.X + (tCross * r.X), a.Y + (tCross * r.Y));
    }
}
