using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

public enum SweptAabbMovementStatus
{
    Completed,
    StoppedAtImpact,
    UnsupportedInitialOverlap,
    UnsupportedAmbiguousImpact
}

/// <summary>Immutable requested-versus-achieved result for one bounded AABB translation.</summary>
public sealed class SweptAabbMovementResult
{
    public SweptAabbMovementStatus Status { get; }
    public Vector3d RequestedDisplacement { get; }
    public Vector3d AchievedDisplacement { get; }
    public SweptAabbQueryResult CollisionEvidence { get; }
    public bool IsSupported => Status is SweptAabbMovementStatus.Completed or SweptAabbMovementStatus.StoppedAtImpact;

    internal SweptAabbMovementResult(
        SweptAabbMovementStatus status,
        Vector3d requestedDisplacement,
        Vector3d achievedDisplacement,
        SweptAabbQueryResult collisionEvidence)
    {
        Status = status;
        RequestedDisplacement = requestedDisplacement;
        AchievedDisplacement = achievedDisplacement;
        CollisionEvidence = collisionEvidence;
    }
}

/// <summary>
/// Applies a bounded stop-at-first-impact policy to one translating AABB visitor proxy
/// against caller-supplied static AABB obstacles.
/// </summary>
/// <remarks>
/// Clear motion is fully achieved. One unique, unambiguous impact plane truncates motion
/// at the reported time of impact. Initial overlap, tied obstacle contacts, and ambiguous
/// corner normals return an unsupported result with zero achieved displacement. This
/// model does not slide, depenetrate, classify grounding, mutate actor state, own world
/// revisions, or assign logical time. The caller owns snapshot consistency and commit.
/// Bounds and displacement are world-frame metres over one caller-defined interval.
/// </remarks>
public static class SweptAabbMovementResponse
{
    /// <summary>Resolves one requested translation using stop-at-first-impact response.</summary>
    public static SweptAabbMovementResult Resolve(
        AxisAlignedBounds visitorBounds,
        Vector3d requestedDisplacement,
        IEnumerable<StaticAabbObstacle> obstacles)
    {
        var evidence = SweptAabbCollisionQuery.Query(visitorBounds, requestedDisplacement, obstacles);

        return evidence.Status switch
        {
            SweptAabbQueryStatus.Clear => new SweptAabbMovementResult(
                SweptAabbMovementStatus.Completed, requestedDisplacement, requestedDisplacement, evidence),

            SweptAabbQueryStatus.InitialOverlap => new SweptAabbMovementResult(
                SweptAabbMovementStatus.UnsupportedInitialOverlap, requestedDisplacement, Vector3d.Zero, evidence),

            SweptAabbQueryStatus.Impact when evidence.Impacts.Count != 1 || evidence.Impacts[0].IsAmbiguousNormal =>
                new SweptAabbMovementResult(
                    SweptAabbMovementStatus.UnsupportedAmbiguousImpact, requestedDisplacement, Vector3d.Zero, evidence),

            SweptAabbQueryStatus.Impact => new SweptAabbMovementResult(
                SweptAabbMovementStatus.StoppedAtImpact,
                requestedDisplacement,
                requestedDisplacement * evidence.EarliestTimeOfImpactFraction!.Value,
                evidence),

            _ => throw new InvalidOperationException($"Unknown collision query status: {evidence.Status}.")
        };
    }
}
