using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>Auditable flight result including the applied body torque and achieved angular state.</summary>
/// <param name="State">The achieved rigid-body state after the step.</param>
/// <param name="ThrustForceNewtons">World-frame thrust force.</param>
/// <param name="AerodynamicDragForceNewtons">World-frame aerodynamic drag force.</param>
/// <param name="GravityForceNewtons">World-frame gravity force.</param>
/// <param name="NetForceNewtons">Net world-frame force.</param>
/// <param name="ControlTorqueBodyNewtonMeters">Net supplied body-frame control torque.</param>
/// <param name="LinearAccelerationMetersPerSecondSquared">World-frame linear acceleration.</param>
/// <param name="AngularVelocityWorldRadiansPerSecond">Achieved world-frame angular velocity.</param>
public sealed record FlightDynamicsWrenchStepResult(
    RigidBodyState State,
    Vector3d ThrustForceNewtons,
    Vector3d AerodynamicDragForceNewtons,
    Vector3d GravityForceNewtons,
    Vector3d NetForceNewtons,
    Vector3d ControlTorqueBodyNewtonMeters,
    Vector3d LinearAccelerationMetersPerSecondSquared,
    Vector3d AngularVelocityWorldRadiansPerSecond);

/// <summary>Advances the translational flight model with an explicit body-frame control torque.</summary>
/// <remarks>
/// This composes the existing thrust/drag/gravity force model with the free-body
/// rotational integrator. The torque is an externally calculated net body-frame
/// moment; this class does not infer aerodynamic lift, control-surface moments,
/// thrust-vector moments, or actuator response from vehicle geometry.
/// </remarks>
public static class FlightDynamicsWrenchStepper
{
    /// <summary>Advances one flight step using supplied principal inertia and body torque.</summary>
    /// <param name="definition">Validated translational vehicle properties.</param>
    /// <param name="state">Initial achieved body state.</param>
    /// <param name="input">Throttle and environmental conditions.</param>
    /// <param name="inertia">Constant diagonal body-frame principal inertia.</param>
    /// <param name="controlTorqueBodyNewtonMeters">Net body-frame torque in newton-metres.</param>
    /// <param name="deltaTimeSeconds">Positive fixed timestep in seconds.</param>
    /// <returns>Force, torque, acceleration, and achieved state evidence.</returns>
    public static FlightDynamicsWrenchStepResult Advance(
        FlightDynamicsDefinition definition,
        RigidBodyState state,
        FlightDynamicsInput input,
        DiagonalInertia inertia,
        Vector3d controlTorqueBodyNewtonMeters,
        double deltaTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(inertia);

        var forceResult = FlightDynamicsStepper.Advance(definition, state, input, deltaTimeSeconds);
        var next = RigidBodyWrenchIntegrator.Advance(
            state,
            definition.MassKilograms,
            inertia,
            forceResult.NetForceNewtons,
            controlTorqueBodyNewtonMeters,
            deltaTimeSeconds);

        return new FlightDynamicsWrenchStepResult(
            next,
            forceResult.ThrustForceNewtons,
            forceResult.AerodynamicDragForceNewtons,
            forceResult.GravityForceNewtons,
            forceResult.NetForceNewtons,
            controlTorqueBodyNewtonMeters,
            forceResult.LinearAccelerationMetersPerSecondSquared,
            next.AngularVelocity);
    }
}
