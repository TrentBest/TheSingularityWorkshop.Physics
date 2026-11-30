using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>
/// Diagonal body-frame mass moments of inertia for a rigid body.
/// </summary>
/// <remarks>
/// The principal axes are aligned with the body's local X, Y, and Z axes.
/// Values are in kg·m² and must be strictly positive. Products of inertia
/// are intentionally not represented by this first rotational slice.
/// </remarks>
public sealed record DiagonalInertia
{
    public double Ixx { get; }
    public double Iyy { get; }
    public double Izz { get; }

    public DiagonalInertia(double ixx, double iyy, double izz)
    {
        ValidatePositiveFinite(ixx, nameof(ixx));
        ValidatePositiveFinite(iyy, nameof(iyy));
        ValidatePositiveFinite(izz, nameof(izz));
        Ixx = ixx;
        Iyy = iyy;
        Izz = izz;
    }

    public Vector3d Multiply(Vector3d angularVelocity) =>
        new(Ixx * angularVelocity.X, Iyy * angularVelocity.Y, Izz * angularVelocity.Z);

    public Vector3d Solve(Vector3d angularMomentum) =>
        new(angularMomentum.X / Ixx, angularMomentum.Y / Iyy, angularMomentum.Z / Izz);

    private static void ValidatePositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Principal moments of inertia must be finite and positive.");
    }
}

/// <summary>Applies a world-frame force and body-frame torque to a free rigid body.</summary>
/// <remarks>
/// Angular velocity is stored in world coordinates by <see cref="RigidBodyState"/>,
/// while inertia and torque are expressed in body coordinates. The Euler rigid-body
/// equation is evaluated in the body frame: τ = I·α + ω × (I·ω). This model assumes
/// constant diagonal principal inertia and does not resolve contact constraints.
/// </remarks>
public static class RigidBodyWrenchIntegrator
{
    /// <summary>Advances one fixed step using force, torque, mass, and diagonal inertia.</summary>
    public static RigidBodyState Advance(
        RigidBodyState state,
        double massKilograms,
        DiagonalInertia inertia,
        Vector3d forceWorldNewtons,
        Vector3d torqueBodyNewtonMeters,
        double deltaTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(inertia);
        if (!state.IsValid)
            throw new ArgumentException("A valid rigid-body state is required.", nameof(state));
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massKilograms), "Mass must be finite and positive.");
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds), "The timestep must be finite and positive.");

        var orientation = state.Pose.Orientation.Normalized();
        var omegaBody = orientation.Conjugate().Rotate(state.AngularVelocity);
        var angularMomentumBody = inertia.Multiply(omegaBody);
        var gyroscopicTorque = omegaBody.Cross(angularMomentumBody);
        var angularAccelerationBody = inertia.Solve(torqueBodyNewtonMeters - gyroscopicTorque);
        var nextOmegaBody = omegaBody + (angularAccelerationBody * deltaTimeSeconds);
        var nextOmegaWorld = orientation.Rotate(nextOmegaBody);

        var stateWithUpdatedAngularVelocity = new RigidBodyState(
            state.BodyId,
            state.Pose,
            state.LinearVelocity,
            nextOmegaWorld,
            state.StepIndex,
            state.ElapsedTime);

        return RigidBodyIntegrator.Advance(
            stateWithUpdatedAngularVelocity,
            forceWorldNewtons / massKilograms,
            deltaTimeSeconds);
    }
}
