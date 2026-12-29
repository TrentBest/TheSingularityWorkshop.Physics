namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>One-dimensional wheel/rail rolling constraint for a single equivalent wheelset.</summary>
/// <remarks>
/// The vehicle translation and wheel spin are coupled by a Coulomb-limited contact
/// impulse. Positive route velocity and positive wheel angular velocity both mean
/// forward travel; the wheel/rail contact-point slip speed is v - r*omega.
/// This is a bounded longitudinal model: it does not model lateral guidance, flange
/// contact, suspension, multiple wheels, track geometry, or a 3D bogie constraint.
/// </remarks>
public static class WheelRailRollingContact
{
    /// <summary>Contact regime selected by the available adhesion impulse.</summary>
    public enum Regime
    {
        /// <summary>No longitudinal slip existed before contact resolution.</summary>
        NoSlip,
        /// <summary>The required impulse fit within the Coulomb limit and removed slip.</summary>
        Sticking,
        /// <summary>The required impulse exceeded the Coulomb limit and was capped.</summary>
        Sliding
    }

    /// <summary>Calculated result for one wheelset contact impulse.</summary>
    public sealed record Result(
        double VehicleSpeedMetresPerSecond,
        double WheelAngularVelocityRadiansPerSecond,
        double InitialSlipSpeedMetresPerSecond,
        double FinalSlipSpeedMetresPerSecond,
        double RequiredImpulseNewtonSeconds,
        double AppliedImpulseNewtonSeconds,
        double MaximumImpulseNewtonSeconds,
        double AverageContactForceNewtons,
        double EnergyDissipatedJoules,
        Regime ContactRegime)
    {
        /// <summary>True when the wheel/rail contact retains non-zero longitudinal slip.</summary>
        public bool IsSliding => ContactRegime == Regime.Sliding;
    }

    /// <summary>
    /// Resolves the longitudinal rolling constraint over one fixed timestep.
    /// Positive applied impulse accelerates the vehicle in the positive route direction
    /// and applies the equal/opposite tangential impulse to wheel spin.
    /// </summary>
    public static Result Resolve(
        double vehicleMassKg,
        double wheelsetRotationalInertiaKgMetresSquared,
        double wheelRadiusMetres,
        double normalLoadNewtons,
        double adhesionCoefficient,
        double vehicleSpeedMetresPerSecond,
        double wheelAngularVelocityRadiansPerSecond,
        double deltaTimeSeconds)
    {
        PositiveFinite(vehicleMassKg, nameof(vehicleMassKg));
        PositiveFinite(wheelsetRotationalInertiaKgMetresSquared, nameof(wheelsetRotationalInertiaKgMetresSquared));
        PositiveFinite(wheelRadiusMetres, nameof(wheelRadiusMetres));
        NonNegativeFinite(normalLoadNewtons, nameof(normalLoadNewtons));
        NonNegativeFinite(adhesionCoefficient, nameof(adhesionCoefficient));
        Finite(vehicleSpeedMetresPerSecond, nameof(vehicleSpeedMetresPerSecond));
        Finite(wheelAngularVelocityRadiansPerSecond, nameof(wheelAngularVelocityRadiansPerSecond));
        PositiveFinite(deltaTimeSeconds, nameof(deltaTimeSeconds));

        var initialSlip = vehicleSpeedMetresPerSecond -
            (wheelRadiusMetres * wheelAngularVelocityRadiansPerSecond);
        if (!double.IsFinite(initialSlip))
            throw new OverflowException("Initial wheel/rail slip is outside the finite numeric range.");

        var maximumImpulse = normalLoadNewtons * adhesionCoefficient * deltaTimeSeconds;
        if (!double.IsFinite(maximumImpulse))
            throw new OverflowException("Wheel/rail adhesion impulse bound is outside the finite numeric range.");

        if (initialSlip == 0d)
            return new Result(
                vehicleSpeedMetresPerSecond, wheelAngularVelocityRadiansPerSecond,
                0d, 0d, 0d, 0d, maximumImpulse,
                0d, 0d, Regime.NoSlip);

        var effectiveInverseMass = (1d / vehicleMassKg) +
            ((wheelRadiusMetres * wheelRadiusMetres) / wheelsetRotationalInertiaKgMetresSquared);
        var requiredImpulse = -initialSlip / effectiveInverseMass;
        if (!double.IsFinite(effectiveInverseMass) || effectiveInverseMass <= 0d ||
            !double.IsFinite(requiredImpulse))
            throw new OverflowException("Wheel/rail impulse calculation is outside the finite numeric range.");

        var appliedImpulse = Math.CopySign(Math.Min(Math.Abs(requiredImpulse), maximumImpulse), requiredImpulse);
        var nextVehicleSpeed = vehicleSpeedMetresPerSecond + (appliedImpulse / vehicleMassKg);
        var nextWheelAngularVelocity = wheelAngularVelocityRadiansPerSecond -
            ((wheelRadiusMetres * appliedImpulse) / wheelsetRotationalInertiaKgMetresSquared);
        var finalSlip = nextVehicleSpeed - (wheelRadiusMetres * nextWheelAngularVelocity);

        // The contact impulse is internal to the coupled vehicle/wheelset system.
        // Its kinetic-energy loss is the modeled frictional dissipation.
        var energyDissipated = -(
            (appliedImpulse * initialSlip) +
            (0.5d * appliedImpulse * appliedImpulse * effectiveInverseMass));
        if (energyDissipated < 0d && energyDissipated > -1e-12d)
            energyDissipated = 0d;

        var force = appliedImpulse / deltaTimeSeconds;
        if (!double.IsFinite(nextVehicleSpeed) || !double.IsFinite(nextWheelAngularVelocity) ||
            !double.IsFinite(finalSlip) || !double.IsFinite(energyDissipated) ||
            energyDissipated < 0d || !double.IsFinite(force))
            throw new ArithmeticException("Wheel/rail response produced an invalid state or energy result.");

        var regime = Math.Abs(requiredImpulse) <= maximumImpulse
            ? Regime.Sticking
            : Regime.Sliding;

        return new Result(
            nextVehicleSpeed,
            nextWheelAngularVelocity,
            initialSlip,
            finalSlip,
            requiredImpulse,
            appliedImpulse,
            maximumImpulse,
            force,
            energyDissipated,
            regime);
    }

    private static void PositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }

    private static void NonNegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }

    private static void Finite(double value, string name)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(name, "Value must be finite.");
    }
}
