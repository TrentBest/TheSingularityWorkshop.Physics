using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Advances the translational state of a sprung bogie body using an explicitly
/// evaluated vertical force-balance result and the shared rigid-body integrator.
/// </summary>
/// <remarks>
/// The force-balance acceleration is mapped through the supplied track frame and
/// passed to <see cref="RigidBodyIntegrator.Advance"/>. The existing integrator
/// therefore retains its semi-implicit Euler position/velocity contract and
/// carries angular velocity/orientation forward without deriving angular
/// acceleration. This step does not update suspension compression, recompute
/// spring forces, solve pitch or roll, or perform wheel/rail contact response.
/// </remarks>
public static class BogieVerticalStateStepper
{
    /// <summary>Auditable result of one vertical-only bogie body-state step.</summary>
    public sealed record StepResult(
        RigidBodyState State,
        BogieVerticalForceBalance.Result ForceBalance,
        Vector3d WorldAccelerationMetresPerSecondSquared);

    /// <summary>
    /// Advances one valid body snapshot by one positive fixed timestep using
    /// the supplied force balance and track-frame upward normal.
    /// </summary>
    /// <param name="state">Achieved sprung-body snapshot at the start of the step.</param>
    /// <param name="forceBalance">Previously evaluated vertical force balance.</param>
    /// <param name="trackFrame">Valid frame defining the upward vertical direction.</param>
    /// <param name="deltaTimeSeconds">Positive fixed timestep in seconds.</param>
    /// <returns>The next immutable body snapshot and acceleration evidence.</returns>
    /// <exception cref="ArgumentException">The body snapshot or track frame is invalid.</exception>
    /// <exception cref="ArgumentNullException">A required reference input is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The timestep is not finite and positive.</exception>
    /// <exception cref="ArithmeticException">The supplied acceleration is non-finite.</exception>
    public static StepResult Advance(
        RigidBodyState state,
        BogieVerticalForceBalance.Result forceBalance,
        TrackLocalFrame trackFrame,
        double deltaTimeSeconds)
    {
        if (!state.IsValid)
            throw new ArgumentException("A valid sprung-body state is required.", nameof(state));
        ArgumentNullException.ThrowIfNull(forceBalance);
        ArgumentNullException.ThrowIfNull(trackFrame);
        if (!trackFrame.IsValid)
            throw new ArgumentException("A valid track frame is required.", nameof(trackFrame));
        if (!double.IsFinite(forceBalance.VerticalAccelerationMetresPerSecondSquared))
            throw new ArithmeticException("Vertical acceleration must be finite.");
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(
                nameof(deltaTimeSeconds),
                "The logical timestep must be finite and positive.");

        var worldAcceleration = forceBalance.ToWorldAcceleration(trackFrame);
        if (!double.IsFinite(worldAcceleration.X) ||
            !double.IsFinite(worldAcceleration.Y) ||
            !double.IsFinite(worldAcceleration.Z))
            throw new ArithmeticException("World-frame acceleration must be finite.");

        var next = RigidBodyIntegrator.Advance(state, worldAcceleration, deltaTimeSeconds);
        return new StepResult(next, forceBalance, worldAcceleration);
    }
}
