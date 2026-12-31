using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>
/// Immutable terminal snapshot produced when a held rigid body is released.
/// </summary>
/// <remarks>
/// Revision advances beyond the held attachment revision. The caller must atomically
/// replace its held snapshot with this released snapshot and reject later operations
/// based on the older attachment revision. Physics does not own shared lifecycle storage.
/// </remarks>
public readonly record struct RigidBodyReleaseState
{
    /// <summary>Gets the free rigid-body state at the release step.</summary>
    public RigidBodyState Body { get; }

    /// <summary>Gets the revision committed by the release transition.</summary>
    public long Revision { get; }

    /// <summary>Gets the evidence identity authorizing release.</summary>
    public string EvidenceId { get; }

    /// <summary>Gets the anchor from which the body was released.</summary>
    public string AnchorId { get; }

    /// <summary>Gets whether this is a valid released lifecycle snapshot.</summary>
    public bool IsValid =>
        Body.IsValid &&
        Revision > 0 &&
        !string.IsNullOrWhiteSpace(EvidenceId) &&
        !string.IsNullOrWhiteSpace(AnchorId);

    internal RigidBodyReleaseState(
        RigidBodyState body,
        long revision,
        string evidenceId,
        string anchorId)
    {
        Body = body;
        Revision = revision;
        EvidenceId = evidenceId;
        AnchorId = anchorId;
    }
}
