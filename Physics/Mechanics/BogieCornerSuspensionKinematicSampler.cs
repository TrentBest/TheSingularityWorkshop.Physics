using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Derives four synchronized vertical suspension compression samples from
/// achieved sprung-body and wheelset-body snapshots.
/// </summary>
/// <remarks>
/// The suspension axis is the supplied track-frame normal. Compression is the
/// reduction from an explicit uncompressed attachment separation, projected
/// onto that axis. Point velocities include each body's angular contribution.
/// This is a kinematic sampler, not a suspension-force, contact, or constraint solver.
/// </remarks>
public static class BogieCornerSuspensionKinematicSampler
{
    /// <summary>All explicit geometry and achieved body snapshots for one corner element.</summary>
    public sealed record CornerAttachment(
        BogieCornerSuspensionLoadSet.Corner Position,
        VerticalSuspensionSpringDamper.Definition Definition,
        RigidBodyState SprungBody,
        RigidBodyState UnsprungWheelsetBody,
        Vector3d SprungAttachmentBodyLocalMetres,
        Vector3d UnsprungAttachmentBodyLocalMetres,
        double UncompressedSeparationMetres);

    /// <summary>Four corner samples derived from one synchronized logical instant.</summary>
    public sealed record Result(
        long StepIndex,
        double ElapsedTimeSeconds,
        TrackLocalFrame TrackFrame,
        IReadOnlyList<BogieCornerSuspensionLoadSet.CornerSample> CornerSamples);

    /// <summary>
    /// Samples exactly one attachment pair for each bogie corner. All four
    /// pairs must share the same sprung body, track frame, logical step, and
    /// elapsed time; leading corners share one wheelset body and trailing
    /// corners share a distinct wheelset body.
    /// </summary>
    /// <param name="attachments">Four explicit corner attachment definitions and achieved body snapshots.</param>
    /// <param name="trackFrame">The validated track frame whose upward normal is the suspension axis.</param>
    /// <returns>Deterministically ordered achieved compression and compression-velocity samples.</returns>
    /// <exception cref="ArgumentException">The corner topology or synchronized snapshots are inconsistent.</exception>
    /// <exception cref="ArgumentNullException">A required reference input is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An uncompressed separation is not finite and positive.</exception>
    /// <exception cref="ArithmeticException">A derived point, velocity, compression, or compression rate is not finite.</exception>
    public static Result Sample(
        IEnumerable<CornerAttachment> attachments,
        TrackLocalFrame trackFrame)
    {
        ArgumentNullException.ThrowIfNull(attachments);
        ArgumentNullException.ThrowIfNull(trackFrame);
        if (!trackFrame.IsValid)
            throw new ArgumentException("A valid track frame is required.", nameof(trackFrame));

        var supplied = attachments.ToArray();
        if (supplied.Length != 4 || supplied.Any(item => item is null))
            throw new ArgumentException("Exactly four non-null corner attachments are required.", nameof(attachments));

        var byCorner = new Dictionary<BogieCornerSuspensionLoadSet.Corner, CornerAttachment>();
        var elementIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in supplied)
        {
            if (!Enum.IsDefined(item.Position))
                throw new ArgumentOutOfRangeException(nameof(attachments), "Every attachment must identify a defined bogie corner.");
            if (!byCorner.TryAdd(item.Position, item))
                throw new ArgumentException("Each bogie corner must be supplied exactly once.", nameof(attachments));
            ArgumentNullException.ThrowIfNull(item.Definition);
            item.Definition.Validate();
            if (!elementIds.Add(item.Definition.ElementId))
                throw new ArgumentException("Each corner suspension element must have a unique identity.", nameof(attachments));
            if (!item.SprungBody.IsValid || !item.UnsprungWheelsetBody.IsValid)
                throw new ArgumentException("Every attachment requires valid achieved body snapshots.", nameof(attachments));
            if (item.SprungBody.BodyId == item.UnsprungWheelsetBody.BodyId)
                throw new ArgumentException("Sprung and unsprung bodies must have distinct identities.", nameof(attachments));
            if (!double.IsFinite(item.UncompressedSeparationMetres) || item.UncompressedSeparationMetres <= 0d)
                throw new ArgumentOutOfRangeException(nameof(attachments), "Uncompressed separation must be finite and positive.");
        }

        foreach (var corner in Enum.GetValues<BogieCornerSuspensionLoadSet.Corner>())
        {
            if (!byCorner.ContainsKey(corner))
                throw new ArgumentException("Each bogie corner must be supplied exactly once.", nameof(attachments));
        }

        var ordered = Enum.GetValues<BogieCornerSuspensionLoadSet.Corner>()
            .Select(corner => byCorner[corner])
            .ToArray();
        var referenceSprung = ordered[0].SprungBody;
        var referenceLeading = ordered[0].UnsprungWheelsetBody;
        var referenceTrailing = ordered[2].UnsprungWheelsetBody;

        if (ordered.Any(item =>
                item.SprungBody.BodyId != referenceSprung.BodyId ||
                item.SprungBody.StepIndex != referenceSprung.StepIndex ||
                item.SprungBody.ElapsedTime != referenceSprung.ElapsedTime ||
                item.UnsprungWheelsetBody.StepIndex != referenceSprung.StepIndex ||
                item.UnsprungWheelsetBody.ElapsedTime != referenceSprung.ElapsedTime))
            throw new ArgumentException("All body snapshots must share one sprung body identity, logical step, and elapsed time.", nameof(attachments));

        if (ordered[1].UnsprungWheelsetBody != referenceLeading ||
            ordered[2].UnsprungWheelsetBody != referenceTrailing ||
            ordered[3].UnsprungWheelsetBody != referenceTrailing ||
            ordered[1].SprungBody != referenceSprung ||
            ordered[2].SprungBody != referenceSprung ||
            ordered[3].SprungBody != referenceSprung ||
            referenceLeading.BodyId == referenceTrailing.BodyId)
            throw new ArgumentException("Repeated sprung and wheelset identities must carry identical snapshots, with distinct leading and trailing wheelsets.", nameof(attachments));

        var samples = new BogieCornerSuspensionLoadSet.CornerSample[4];
        for (var index = 0; index < ordered.Length; index++)
        {
            var item = ordered[index];
            var sprungPoint = WorldPoint(item.SprungBody, item.SprungAttachmentBodyLocalMetres);
            var unsprungPoint = WorldPoint(item.UnsprungWheelsetBody, item.UnsprungAttachmentBodyLocalMetres);
            var sprungVelocity = PointVelocity(item.SprungBody, sprungPoint);
            var unsprungVelocity = PointVelocity(item.UnsprungWheelsetBody, unsprungPoint);

            // Positive compression means the sprung attachment approaches the
            // unsprung attachment along the upward track normal.
            var separation = (sprungPoint - unsprungPoint).Dot(trackFrame.Normal);
            var compression = item.UncompressedSeparationMetres - separation;
            var compressionVelocity = -(sprungVelocity - unsprungVelocity).Dot(trackFrame.Normal);
            if (!double.IsFinite(separation) || !double.IsFinite(compression) || !double.IsFinite(compressionVelocity))
                throw new ArithmeticException("Suspension kinematic sampling produced a non-finite result.");

            samples[index] = new BogieCornerSuspensionLoadSet.CornerSample(
                item.Position,
                item.Definition,
                compression,
                compressionVelocity);
        }

        return new Result(
            referenceSprung.StepIndex,
            referenceSprung.ElapsedTime,
            trackFrame,
            Array.AsReadOnly(samples));
    }

    private static Vector3d WorldPoint(RigidBodyState body, Vector3d localPoint)
    {
        try
        {
            var world = body.Pose.Position + body.Pose.TransformDirectionToWorld(localPoint);
            EnsureFinite(world, "World attachment point");
            return world;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new ArithmeticException("World attachment point calculation exceeded finite vector range.", exception);
        }
    }

    private static Vector3d PointVelocity(RigidBodyState body, Vector3d worldPoint)
    {
        try
        {
            var offset = worldPoint - body.Pose.Position;
            var velocity = body.LinearVelocity + body.AngularVelocity.Cross(offset);
            EnsureFinite(velocity, "Attachment point velocity");
            return velocity;
        }
        catch (ArgumentOutOfRangeException exception)
        {
            throw new ArithmeticException("Attachment point velocity calculation exceeded finite vector range.", exception);
        }
    }

    private static void EnsureFinite(Vector3d value, string name)
    {
        if (!double.IsFinite(value.X) || !double.IsFinite(value.Y) || !double.IsFinite(value.Z))
            throw new ArithmeticException($"{name} must be finite.");
    }
}
