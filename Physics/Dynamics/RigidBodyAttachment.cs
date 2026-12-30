using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>
/// Immutable evidence that a rigid body is kinematically attached to a named
/// world-frame anchor. The stored local pose is relative to that anchor.
/// </summary>
/// <remarks>
/// This contract records attachment state and computes the requested held pose;
/// it does not detect hands, perform reach/raycast tests, resolve collisions,
/// or apply forces. The caller owns interaction evidence and simulation ordering.
/// Revision is a compare-and-swap token: every successful transition increments it.
/// </remarks>
public readonly record struct RigidBodyAttachmentState
{
    /// <summary>Gets the stable identity of the attached body.</summary>
    public string BodyId { get; }

    /// <summary>Gets the stable identity of the holding anchor.</summary>
    public string AnchorId { get; }

    /// <summary>Gets the body pose expressed in anchor-local coordinates.</summary>
    public Pose3d AnchorLocalPose { get; }

    /// <summary>Gets the most recently computed world-frame body pose.</summary>
    public Pose3d WorldPose { get; }

    /// <summary>Gets the monotonically increasing transition revision.</summary>
    public long Revision { get; }

    /// <summary>Gets the logical step at which this snapshot was committed.</summary>
    public long StepIndex { get; }

    /// <summary>Gets elapsed logical time in seconds.</summary>
    public double ElapsedTime { get; }

    /// <summary>Gets whether this attachment snapshot is initialized and valid.</summary>
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(BodyId) &&
        !string.IsNullOrWhiteSpace(AnchorId) &&
        AnchorLocalPose.IsValid &&
        WorldPose.IsValid &&
        Revision >= 0 &&
        StepIndex >= 0 &&
        double.IsFinite(ElapsedTime) && ElapsedTime >= 0d;

    internal RigidBodyAttachmentState(
        string bodyId,
        string anchorId,
        Pose3d anchorLocalPose,
        Pose3d worldPose,
        long revision,
        long stepIndex,
        double elapsedTime)
    {
        BodyId = bodyId;
        AnchorId = anchorId;
        AnchorLocalPose = anchorLocalPose;
        WorldPose = worldPose;
        Revision = revision;
        StepIndex = stepIndex;
        ElapsedTime = elapsedTime;
    }
}

/// <summary>Deterministic transitions for attaching, moving, and releasing a rigid body.</summary>
public static class RigidBodyAttachment
{
    /// <summary>Creates an anchor-relative attachment from a valid achieved body snapshot.</summary>
    public static RigidBodyAttachmentState Attach(
        RigidBodyState body,
        string anchorId,
        Pose3d anchorPose)
    {
        if (!body.IsValid)
            throw new ArgumentException("A valid achieved body state is required.", nameof(body));
        if (string.IsNullOrWhiteSpace(anchorId))
            throw new ArgumentException("A stable anchor identity is required.", nameof(anchorId));
        if (!anchorPose.IsValid)
            throw new ArgumentException("A valid anchor pose is required.", nameof(anchorPose));

        var inverse = anchorPose.Orientation.Conjugate().Normalized();
        var localPosition = inverse.Rotate(body.Pose.Position - anchorPose.Position);
        var localOrientation = (inverse * body.Pose.Orientation).Normalized();
        return new RigidBodyAttachmentState(
            body.BodyId,
            anchorId,
            new Pose3d(localPosition, localOrientation),
            body.Pose,
            revision: 0,
            body.StepIndex,
            body.ElapsedTime);
    }

    /// <summary>Computes the held body's world pose from the latest anchor pose.</summary>
    /// <param name="attachment">Current valid attachment snapshot.</param>
    /// <param name="expectedRevision">Revision observed by the caller; stale values are rejected.</param>
    /// <param name="anchorPose">Latest achieved world-frame anchor pose.</param>
    /// <param name="stepIndex">New committed logical step, strictly greater than the prior step.</param>
    /// <param name="elapsedTime">New elapsed logical time, not less than prior time.</param>
    public static RigidBodyAttachmentState UpdateHeld(
        RigidBodyAttachmentState attachment,
        long expectedRevision,
        Pose3d anchorPose,
        long stepIndex,
        double elapsedTime)
    {
        ValidateCurrent(attachment, expectedRevision);
        ValidateTime(attachment, stepIndex, elapsedTime);
        if (!anchorPose.IsValid)
            throw new ArgumentException("A valid anchor pose is required.", nameof(anchorPose));

        var worldPosition = anchorPose.Position + anchorPose.Orientation.Rotate(attachment.AnchorLocalPose.Position);
        var worldOrientation = (anchorPose.Orientation * attachment.AnchorLocalPose.Orientation).Normalized();
        return new RigidBodyAttachmentState(
            attachment.BodyId,
            attachment.AnchorId,
            attachment.AnchorLocalPose,
            new Pose3d(worldPosition, worldOrientation),
            checked(attachment.Revision + 1),
            stepIndex,
            elapsedTime);
    }

    /// <summary>Releases the body as a free rigid-body snapshot with caller-supplied world velocities.</summary>
    public static RigidBodyState Release(
        RigidBodyAttachmentState attachment,
        long expectedRevision,
        Vector3d linearVelocity,
        Vector3d angularVelocity,
        long stepIndex,
        double elapsedTime)
    {
        ValidateCurrent(attachment, expectedRevision);
        ValidateTime(attachment, stepIndex, elapsedTime);
        return new RigidBodyState(
            attachment.BodyId,
            attachment.WorldPose,
            linearVelocity,
            angularVelocity,
            stepIndex,
            elapsedTime);
    }

    private static void ValidateCurrent(RigidBodyAttachmentState attachment, long expectedRevision)
    {
        if (!attachment.IsValid)
            throw new ArgumentException("A valid attachment snapshot is required.", nameof(attachment));
        if (expectedRevision != attachment.Revision)
            throw new InvalidOperationException("The attachment revision is stale.");
    }

    private static void ValidateTime(RigidBodyAttachmentState attachment, long stepIndex, double elapsedTime)
    {
        if (stepIndex <= attachment.StepIndex)
            throw new ArgumentOutOfRangeException(nameof(stepIndex), "A transition must advance the logical step.");
        if (!double.IsFinite(elapsedTime) || elapsedTime < attachment.ElapsedTime)
            throw new ArgumentOutOfRangeException(nameof(elapsedTime), "Elapsed time must be finite and monotonic.");
    }
}
