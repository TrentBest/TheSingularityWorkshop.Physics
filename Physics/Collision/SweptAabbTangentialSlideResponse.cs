using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Classification of a bounded one-plane tangential-slide response.</summary>
public enum SweptAabbTangentialSlideStatus
{
    /// <summary>The requested translation is clear and fully achieved.</summary>
    Completed,
    /// <summary>One unique impact plane is reached and the remaining tangential motion is clear.</summary>
    SlidAlongSinglePlane,
    /// <summary>The requested motion ends at the first impact with no tangential remainder.</summary>
    StoppedAtImpact,
    /// <summary>The visitor begins overlapped; no depenetration is attempted.</summary>
    UnsupportedInitialOverlap,
    /// <summary>The first impact has no unique obstacle and entry plane.</summary>
    UnsupportedAmbiguousImpact,
    /// <summary>The tangential continuation reaches another obstacle or begins overlapped.</summary>
    UnsupportedSecondaryImpact
}

/// <summary>Immutable evidence for one bounded single-plane tangential-slide response.</summary>
public sealed class SweptAabbTangentialSlideResult
{
    /// <summary>Gets the response classification.</summary>
    public SweptAabbTangentialSlideStatus Status { get; }
    /// <summary>Gets the caller's requested world-frame displacement in metres.</summary>
    public Vector3d RequestedDisplacement { get; }
    /// <summary>Gets the safely achieved world-frame displacement in metres.</summary>
    public Vector3d AchievedDisplacement { get; }
    /// <summary>Gets the first swept query evidence.</summary>
    public SweptAabbQueryResult InitialCollisionEvidence { get; }
    /// <summary>Gets the tangential continuation query evidence, or null when no continuation was needed.</summary>
    public SweptAabbQueryResult? TangentialCollisionEvidence { get; }
    /// <summary>True when the full requested movement was resolved within this model's declared scope.</summary>
    public bool IsSupported => Status is SweptAabbTangentialSlideStatus.Completed
        or SweptAabbTangentialSlideStatus.SlidAlongSinglePlane
        or SweptAabbTangentialSlideStatus.StoppedAtImpact;

    internal SweptAabbTangentialSlideResult(
        SweptAabbTangentialSlideStatus status,
        Vector3d requestedDisplacement,
        Vector3d achievedDisplacement,
        SweptAabbQueryResult initialCollisionEvidence,
        SweptAabbQueryResult? tangentialCollisionEvidence)
    {
        Status = status;
        RequestedDisplacement = requestedDisplacement;
        AchievedDisplacement = achievedDisplacement;
        InitialCollisionEvidence = initialCollisionEvidence;
        TangentialCollisionEvidence = tangentialCollisionEvidence;
    }
}

/// <summary>
/// Resolves one static-world AABB translation with at most one unambiguous impact plane
/// and one collision-free tangential continuation.
/// </summary>
/// <remarks>
/// The response preserves the initial requested translation up to first contact, removes
/// only the inward component of the remaining displacement, and verifies the tangential
/// leg against the other obstacles. The contacted convex AABB is excluded from that
/// continuation query because motion is constrained to its single planar face.
/// Any second obstacle impact or initial overlap during continuation is explicitly
/// unsupported; the achieved displacement remains the safe first-contact segment.
/// No corner, multi-plane, depenetration, support, step, capsule, mesh, dynamic-obstacle,
/// actor-state, world-revision, or logical-time policy is provided.
/// </remarks>
public static class SweptAabbTangentialSlideResponse
{
    /// <summary>Resolves one requested translation using a single-plane slide policy.</summary>
    public static SweptAabbTangentialSlideResult Resolve(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles)
    {
        ArgumentNullException.ThrowIfNull(obstacles);
        var snapshot = obstacles.ToArray();
        var first = SweptAabbCollisionQuery.Query(visitorBounds, requestedDisplacement, snapshot);

        if (first.Status == SweptAabbQueryStatus.Clear)
            return Result(SweptAabbTangentialSlideStatus.Completed, requestedDisplacement, requestedDisplacement, first);

        if (first.Status == SweptAabbQueryStatus.InitialOverlap)
            return Result(SweptAabbTangentialSlideStatus.UnsupportedInitialOverlap, requestedDisplacement, Vector3d.Zero, first);

        if (first.Impacts.Count != 1 || first.Impacts[0].IsAmbiguousNormal)
            return Result(SweptAabbTangentialSlideStatus.UnsupportedAmbiguousImpact, requestedDisplacement, Vector3d.Zero, first);

        var impact = first.Impacts[0];
        var fraction = first.EarliestTimeOfImpactFraction!.Value;
        var firstLeg = requestedDisplacement * fraction;
        var remainder = requestedDisplacement * (1d - fraction);
        var inward = remainder.X * impact.Normal.X + remainder.Y * impact.Normal.Y + remainder.Z * impact.Normal.Z;
        var tangent = remainder - impact.Normal * inward;

        if (tangent.X == 0d && tangent.Y == 0d && tangent.Z == 0d)
            return Result(SweptAabbTangentialSlideStatus.StoppedAtImpact, requestedDisplacement, firstLeg, first);

        var atImpact = Translate(visitorBounds, firstLeg);
        var continuationObstacles = snapshot.Where(item => !StringComparer.Ordinal.Equals(item.ObstacleId, impact.ObstacleId));
        var continuation = SweptAabbCollisionQuery.Query(atImpact, tangent, continuationObstacles);

        if (continuation.Status != SweptAabbQueryStatus.Clear)
            return new SweptAabbTangentialSlideResult(
                SweptAabbTangentialSlideStatus.UnsupportedSecondaryImpact,
                requestedDisplacement,
                firstLeg,
                first,
                continuation);

        return new SweptAabbTangentialSlideResult(
            SweptAabbTangentialSlideStatus.SlidAlongSinglePlane,
            requestedDisplacement,
            firstLeg + tangent,
            first,
            continuation);
    }

    private static SweptAabbTangentialSlideResult Result(
        SweptAabbTangentialSlideStatus status,
        Vector3d requested,
        Vector3d achieved,
        SweptAabbQueryResult evidence) =>
        new(status, requested, achieved, evidence, null);

    private static AxisAlignedBounds Translate(AxisAlignedBounds bounds, Vector3d displacement) =>
        new(
            bounds.Min.X + displacement.X,
            bounds.Min.Y + displacement.Y,
            bounds.Min.Z + displacement.Z,
            bounds.Max.X + displacement.X,
            bounds.Max.Y + displacement.Y,
            bounds.Max.Z + displacement.Z);
}
