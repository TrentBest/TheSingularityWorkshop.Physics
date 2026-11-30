using TheSingularityWorkshop.Physics.Aerodynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>
/// Immutable translational flight model for a powered rigid body.
/// </summary>
/// <remarks>
/// This first flight slice combines body-fixed thrust, uniform world-frame gravity,
/// and quadratic aerodynamic drag. It deliberately does not claim lift, control-surface
/// aerodynamics, propellant depletion, thrust-vector dynamics, angular acceleration,
/// stall, compressibility, or contact/landing response. Orientation and angular velocity
/// are carried by <see cref="RigidBodyState"/> but are not changed by this translational
/// step. The caller owns the fixed-step schedule and supplies the atmospheric sample.
/// </remarks>
public sealed record FlightDynamicsDefinition
{
    /// <summary>Gets vehicle mass in kilograms.</summary>
    public double MassKilograms { get; }
    /// <summary>Gets maximum engine thrust in newtons.</summary>
    public double MaximumThrustNewtons { get; }
    /// <summary>Gets the dimensionless low-speed drag coefficient.</summary>
    public double DragCoefficient { get; }
    /// <summary>Gets the aerodynamic reference area in square metres.</summary>
    public double ReferenceAreaSquareMeters { get; }
    /// <summary>Gets the normalized body-local direction of positive thrust.</summary>
    public Vector3d LocalThrustDirection { get; }

    /// <summary>Creates a validated flight model with explicit mass, thrust, and drag properties.</summary>
    public FlightDynamicsDefinition(
        double massKilograms,
        double maximumThrustNewtons,
        double dragCoefficient,
        double referenceAreaSquareMeters,
        Vector3d localThrustDirection)
    {
        ValidatePositive(massKilograms, nameof(massKilograms));
        ValidateNonNegative(maximumThrustNewtons, nameof(maximumThrustNewtons));
        ValidateNonNegative(dragCoefficient, nameof(dragCoefficient));
        ValidateNonNegative(referenceAreaSquareMeters, nameof(referenceAreaSquareMeters));
        if (localThrustDirection.Magnitude == 0d)
            throw new ArgumentException("A non-zero local thrust direction is required.", nameof(localThrustDirection));

        MassKilograms = massKilograms;
        MaximumThrustNewtons = maximumThrustNewtons;
        DragCoefficient = dragCoefficient;
        ReferenceAreaSquareMeters = referenceAreaSquareMeters;
        LocalThrustDirection = localThrustDirection.Normalized();
    }

    private static void ValidatePositive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }

    private static void ValidateNonNegative(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }
}

/// <summary>External conditions and pilot throttle for one fixed flight step.</summary>
public readonly record struct FlightDynamicsInput(
    double Throttle,
    Vector3d GravityAccelerationMetersPerSecondSquared,
    Vector3d WindVelocityMetersPerSecond,
    double AirDensityKilogramsPerCubicMeter)
{
    /// <summary>Returns whether throttle and air density are physically bounded and finite.</summary>
    public bool IsValid =>
        double.IsFinite(Throttle) && Throttle is >= 0d and <= 1d &&
        double.IsFinite(AirDensityKilogramsPerCubicMeter) && AirDensityKilogramsPerCubicMeter >= 0d;
}

/// <summary>Auditable force breakdown and achieved body state for one fixed flight step.</summary>
public sealed record FlightDynamicsStepResult(
    RigidBodyState State,
    Vector3d ThrustForceNewtons,
    Vector3d AerodynamicDragForceNewtons,
    Vector3d GravityForceNewtons,
    Vector3d NetForceNewtons,
    Vector3d LinearAccelerationMetersPerSecondSquared);

/// <summary>Advances a powered body using explicitly supplied gravity and atmospheric conditions.</summary>
public static class FlightDynamicsStepper
{
    /// <summary>
    /// Computes thrust, drag, and gravity, then advances the body with the existing
    /// deterministic semi-implicit Euler integrator.
    /// </summary>
    public static FlightDynamicsStepResult Advance(
        FlightDynamicsDefinition definition,
        RigidBodyState state,
        FlightDynamicsInput input,
        double deltaTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (!state.IsValid)
            throw new ArgumentException("A valid rigid-body state is required.", nameof(state));
        if (!input.IsValid)
            throw new ArgumentOutOfRangeException(nameof(input), "Throttle and air density must be finite and within their physical ranges.");
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds), "The timestep must be finite and positive.");

        var thrustDirectionWorld = state.Pose.TransformDirectionToWorld(definition.LocalThrustDirection);
        var thrust = thrustDirectionWorld * (definition.MaximumThrustNewtons * input.Throttle);
        var drag = AerodynamicDrag.CalculateForce(
            state.LinearVelocity,
            input.WindVelocityMetersPerSecond,
            input.AirDensityKilogramsPerCubicMeter,
            definition.DragCoefficient,
            definition.ReferenceAreaSquareMeters);
        var gravity = input.GravityAccelerationMetersPerSecondSquared * definition.MassKilograms;
        var netForce = thrust + drag + gravity;
        var acceleration = netForce / definition.MassKilograms;
        var next = RigidBodyIntegrator.Advance(state, acceleration, deltaTimeSeconds);

        return new FlightDynamicsStepResult(next, thrust, drag, gravity, netForce, acceleration);
    }
}
