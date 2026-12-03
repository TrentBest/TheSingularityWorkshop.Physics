using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>Applies one instantaneous external linear impulse to an immutable rigid-body state.</summary>
/// <remarks>
/// The operation uses the impulse-momentum relation delta-v = impulse / mass. It changes
/// world-frame linear velocity only; pose, angular velocity, logical step, and elapsed time
/// are preserved. It does not model the physical source, propagation, duration, or spatial
/// distribution of the impulse, and it does not resolve contacts.
/// </remarks>
public static class LinearImpulseApplier
{
    /// <summary>
    /// Applies a declared external impulse to one body without advancing physical time.
    /// </summary>
    /// <param name="body">Valid immutable body state.</param>
    /// <param name="massKilograms">Positive body mass in kilograms.</param>
    /// <param name="impulseNewtonSeconds">World-frame external impulse in newton-seconds.</param>
    /// <returns>A new state with the impulse-induced linear velocity change.</returns>
    public static RigidBodyState Apply(
        RigidBodyState body,
        double massKilograms,
        Vector3d impulseNewtonSeconds)
    {
        if (!body.IsValid)
            throw new ArgumentException("A valid body state is required.", nameof(body));
        if (!IsFinite(body.LinearVelocity) || !IsFinite(body.AngularVelocity))
            throw new ArgumentException("Body velocities must be finite.", nameof(body));
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massKilograms), "Mass must be finite and positive.");

        var velocityChange = impulseNewtonSeconds / massKilograms;
        var achievedVelocity = body.LinearVelocity + velocityChange;
        if (!IsFinite(achievedVelocity))
            throw new OverflowException("The external impulse produced a non-finite linear velocity.");

        return new RigidBodyState(
            body.BodyId,
            body.Pose,
            achievedVelocity,
            body.AngularVelocity,
            body.StepIndex,
            body.ElapsedTime);
    }

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
