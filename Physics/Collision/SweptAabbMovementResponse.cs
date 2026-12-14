using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Classification of a bounded swept-AABB movement response.</summary>
public enum SweptAabbMovementStatus
{
    /// <summary>The requested translation is clear and is fully achieved.</summary>
    Completed,
    /// <summary>A single unambiguous impact plane truncates the requested translation.</summary>
    StoppedAtImpact,
    /// <summary>The visitor begins overlapped; this response does not depenetrate.</summary>
    UnsupportedInitialOverlap,
    /// <summary>Multiple simultaneous constraints or an ambiguous normal prevent a unique response.</summary>
    UnsupportedAmbiguousImpact
}

/// <summary>Immutable requested-versus-achieved result for one bounded AABB translation.</summary>
public sealed class SweptAabbMovementResult
{
    /// <summary>Gets the movement classification.</summary>
    public SweptAabbMovementStatus Status { get; }
    /// <summary>Gets the caller's requested world-frame displacement in metres.</summary>
    public Vector3d RequestedDisplacement { get; }
    /// <summary>Gets the displacement achieved by this response in metres.</summary>
    public Vector3d AchievedDisplacement { get; }
    /// <summary>Gets the collision query evidence used to produce this response.</summary>
    public SweptAabbQueryResult CollisionEvidence { get; }
    /// <summary>True when the requested movement was resolved within this model's declared scope.</summary>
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
