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
public sealed record DiagonalInertia : IRigidBodyInertia
{
    /// <summary>Gets the principal moment about the body-local X axis, in kg·m².</summary>
    public double Ixx { get; }

    /// <summary>Gets the principal moment about the body-local Y axis, in kg·m².</summary>
    public double Iyy { get; }

    /// <summary>Gets the principal moment about the body-local Z axis, in kg·m².</summary>
    public double Izz { get; }

    /// <summary>Creates diagonal principal moments of inertia, each finite and positive.</summary>
    /// <param name="ixx">Moment about the body-local X axis, in kg·m².</param>
    /// <param name="iyy">Moment about the body-local Y axis, in kg·m².</param>
    /// <param name="izz">Moment about the body-local Z axis, in kg·m².</param>
    /// <exception cref="ArgumentOutOfRangeException">A moment is not finite and positive.</exception>
    public DiagonalInertia(double ixx, double iyy, double izz)
    {
        ValidatePositiveFinite(ixx, nameof(ixx));
        ValidatePositiveFinite(iyy, nameof(iyy));
        ValidatePositiveFinite(izz, nameof(izz));
        Ixx = ixx;
        Iyy = iyy;
        Izz = izz;
    }

    /// <summary>Multiplies body-frame angular velocity by the inertia tensor.</summary>
    /// <param name="angularVelocity">Angular velocity in radians per second.</param>
    /// <returns>Body-frame angular momentum in kg·m²/s.</returns>
    public Vector3d Multiply(Vector3d angularVelocity) =>
        new(Ixx * angularVelocity.X, Iyy * angularVelocity.Y, Izz * angularVelocity.Z);

    /// <summary>Solves the diagonal inertia equation for angular velocity.</summary>
    /// <param name="angularMomentum">Body-frame angular momentum in kg·m²/s.</param>
    /// <returns>Body-frame angular velocity in radians per second.</returns>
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
    /// <param name="state">The initial rigid-body state.</param>
    /// <param name="massKilograms">Body mass in kilograms.</param>
    /// <param name="inertia">Constant diagonal principal inertia in kg·m².</param>
    /// <param name="forceWorldNewtons">Net force in world coordinates, in newtons.</param>
    /// <param name="torqueBodyNewtonMeters">Net torque in body coordinates, in newton-metres.</param>
    /// <param name="deltaTimeSeconds">Positive fixed timestep in seconds.</param>
    /// <returns>The rigid-body state after one integration step.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inertia"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="state"/> is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Mass or timestep is not finite and positive.</exception>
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

    
    /// <summary>Advances one fixed step using a full symmetric positive-definite body inertia tensor.</summary>
    /// <remarks>
    /// This overload supports products of inertia in the body frame. It uses the
    /// same explicit Euler angular-momentum update as the diagonal overload and
    /// retains the free-body/no-contact boundary.
    /// </remarks>
    public static RigidBodyState Advance(
        RigidBodyState state,
        double massKilograms,
        SymmetricInertiaTensor inertia,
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
