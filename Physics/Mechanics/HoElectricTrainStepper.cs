namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Reduced-order HO electric locomotive and longitudinal train-consist model.
/// The controller requests throttle, braking, and direction; it never assigns
/// train speed or position. Track geometry supplies the local grade and electrical
/// supply, while this model calculates propulsion, adhesion-limited traction,
/// wheel rotation, and longitudinal motion.
/// </summary>
public static class HoElectricTrainStepper
{
    /// <summary>Maturity classification applied to every parameter in one locomotive profile.</summary>
    public enum ParameterMaturity
    {
        /// <summary>Explicit placeholder values, not fitted to a measured product.</summary>
        Illustrative = 0,
        /// <summary>Derived from a documented analytical relationship or source.</summary>
        Derived = 1,
        /// <summary>Fitted against identified measurement data and conditions.</summary>
        Fitted = 2,
        /// <summary>Independently validated against declared reference evidence.</summary>
        Validated = 3
    }

    /// <summary>Equivalent DC motor and driven-wheel parameters for one HO locomotive.</summary>
    public sealed record LocomotiveDefinition(
        string Id,
        double MassKg,
        double DrivenWheelRadiusMetres,
        double MotorResistanceOhms,
        double MotorTorqueConstantNewtonMetresPerAmpere,
        double MotorBackEmfConstantVoltSecondsPerRadian,
        double GearRatio,
        double GearEfficiency,
        double MaximumMotorCurrentAmperes,
        double AdhesionCoefficient,
        double RollingResistanceCoefficient,
        double DrivenWheelInertiaKgMetresSquared)
    {
        /// <summary>Stable identity for the complete parameter set.</summary>
        public string ParameterSetId { get; init; } = "illustrative-ho-electric-v1";

        /// <summary>Source or rationale applied to every parameter in this set.</summary>
        public string ParameterProvenance { get; init; } =
            "Illustrative reduced-order HO engineering defaults; not manufacturer-calibrated or measured.";

        /// <summary>Maturity classification applied to every parameter in this set.</summary>
        public ParameterMaturity Maturity { get; init; } = ParameterMaturity.Illustrative;

        /// <summary>Validates the explicitly supplied model-scale parameters.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ParameterSetId))
                throw new ArgumentException("Parameter-set identity is required.", nameof(ParameterSetId));
            if (string.IsNullOrWhiteSpace(ParameterProvenance))
                throw new ArgumentException("Parameter provenance is required.", nameof(ParameterProvenance));
            if (!Enum.IsDefined(Maturity))
                throw new ArgumentOutOfRangeException(nameof(Maturity));
            if (string.IsNullOrWhiteSpace(Id))
                throw new ArgumentException("Locomotive identity is required.", nameof(Id));
            Positive(MassKg, nameof(MassKg));
            Positive(DrivenWheelRadiusMetres, nameof(DrivenWheelRadiusMetres));
            Positive(MotorResistanceOhms, nameof(MotorResistanceOhms));
            Positive(MotorTorqueConstantNewtonMetresPerAmpere, nameof(MotorTorqueConstantNewtonMetresPerAmpere));
            Positive(MotorBackEmfConstantVoltSecondsPerRadian, nameof(MotorBackEmfConstantVoltSecondsPerRadian));
            Positive(GearRatio, nameof(GearRatio));
            Positive(MaximumMotorCurrentAmperes, nameof(MaximumMotorCurrentAmperes));
            Positive(DrivenWheelInertiaKgMetresSquared, nameof(DrivenWheelInertiaKgMetresSquared));
            UnitInterval(GearEfficiency, nameof(GearEfficiency), strictlyPositive: true);
            UnitInterval(AdhesionCoefficient, nameof(AdhesionCoefficient), strictlyPositive: false);
            UnitInterval(RollingResistanceCoefficient, nameof(RollingResistanceCoefficient), strictlyPositive: false);
        }
    }

    /// <summary>One passive car in the consist; coupler dynamics are a later model.</summary>
    public sealed record CarDefinition(string Id, double MassKg, double RollingResistanceCoefficient)
    {
        /// <summary>Validates car identity, mass, and rolling-resistance coefficient.</summary>
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(Id))
                throw new ArgumentException("Car identity is required.", nameof(Id));
            Positive(MassKg, nameof(MassKg));
            UnitInterval(RollingResistanceCoefficient, nameof(RollingResistanceCoefficient), strictlyPositive: false);
        }
    }

    /// <summary>Immutable, identity-unique train consist snapshot.</summary>
    public sealed class Consist
    {
        private readonly CarDefinition[] _cars;

        /// <summary>Creates a consist by defensively snapshotting its car definitions.</summary>
        public Consist(IEnumerable<CarDefinition> cars)
        {
            ArgumentNullException.ThrowIfNull(cars);
            _cars = cars.ToArray();
            if (_cars.Any(car => car is null))
                throw new ArgumentException("A consist cannot contain null cars.", nameof(cars));
            foreach (var car in _cars)
                car.Validate();
            if (_cars.Select(car => car.Id).Distinct(StringComparer.Ordinal).Count() != _cars.Length)
                throw new ArgumentException("Car identities must be unique within a consist.", nameof(cars));
        }

        /// <summary>Read-only cars in consist order.</summary>
        public IReadOnlyList<CarDefinition> Cars => Array.AsReadOnly(_cars);

        /// <summary>Mass of all cars, in kilograms.</summary>
        public double CarMassKg => _cars.Sum(car => car.MassKg);

        /// <summary>Combined locomotive and car mass, in kilograms.</summary>
        public double TotalMassKg(LocomotiveDefinition locomotive)
        {
            ArgumentNullException.ThrowIfNull(locomotive);
            locomotive.Validate();
            var total = locomotive.MassKg + CarMassKg;
            if (!double.IsFinite(total))
                throw new OverflowException("Combined train mass is outside finite double range.");
            return total;
        }

        /// <summary>Mass-weighted rolling-resistance coefficient for the complete train.</summary>
        public double CombinedRollingResistanceCoefficient(LocomotiveDefinition locomotive)
        {
            ArgumentNullException.ThrowIfNull(locomotive);
            locomotive.Validate();
            var mass = TotalMassKg(locomotive);
            var weighted = locomotive.MassKg * locomotive.RollingResistanceCoefficient +
                _cars.Sum(car => car.MassKg * car.RollingResistanceCoefficient);
            var result = weighted / mass;
            if (!double.IsFinite(result))
                throw new OverflowException("Combined rolling resistance is outside finite double range.");
            return result;
        }
    }

    /// <summary>Controller intent. Direction is -1, 0 (neutral), or +1.</summary>
    public readonly record struct ControllerCommand(double Throttle, double BrakeForceNewtons, int Direction)
    {
        /// <summary>Validates bounded player/controller intent.</summary>
        public void Validate()
        {
            if (!double.IsFinite(Throttle) || Throttle < 0d || Throttle > 1d)
                throw new ArgumentOutOfRangeException(nameof(Throttle), "Throttle must be between zero and one.");
            if (!double.IsFinite(BrakeForceNewtons) || BrakeForceNewtons < 0d)
                throw new ArgumentOutOfRangeException(nameof(BrakeForceNewtons), "Brake force must be finite and non-negative.");
            if (Direction is < -1 or > 1)
                throw new ArgumentOutOfRangeException(nameof(Direction), "Direction must be -1, 0, or +1.");
        }
    }

    /// <summary>Authoritative longitudinal and driven-wheel state at one logical step.</summary>
    public readonly record struct TrainState(
        long StepIndex,
        double ElapsedTimeSeconds,
        double DistanceMetres,
        double SpeedMetresPerSecond,
        double MotorAngularVelocityRadiansPerSecond,
        double ElectricalEnergyConsumedJoules)
    {
        /// <summary>True when every state component is finite and the clock is valid.</summary>
        public bool IsValid =>
            StepIndex >= 0 &&
            double.IsFinite(ElapsedTimeSeconds) && ElapsedTimeSeconds >= 0d &&
            double.IsFinite(DistanceMetres) &&
            double.IsFinite(SpeedMetresPerSecond) &&
            double.IsFinite(MotorAngularVelocityRadiansPerSecond) &&
            double.IsFinite(ElectricalEnergyConsumedJoules) && ElectricalEnergyConsumedJoules >= 0d;
    }

    /// <summary>One calculated train step with power, traction, resistance, and slip evidence.</summary>
    public sealed record StepObservation(
        TrainState State,
        string ParameterSetId,
        string ParameterProvenance,
        ParameterMaturity ParameterMaturity,
        double SupplyVoltageVolts,
        double SupplyCurrentAmperes,
        double ElectricalPowerWatts,
        double MotorTorqueNewtonMetres,
        double WheelTorqueNewtonMetres,
        double RequestedTractiveForceNewtons,
        double ActualTractiveForceNewtons,
        double AdhesionLimitNewtons,
        double RollingResistanceNewtons,
        double GradeResistanceNewtons,
        double BrakeForceNewtons,
        double WheelSurfaceSpeedMetresPerSecond,
        double SlipRatio,
        bool IsWheelSlipping,
        bool IsDirectionChangePending);

    /// <summary>
    /// Advances the train by one fixed timestep. Positive grade is uphill in the
    /// positive route direction. The route coordinate is integrated from force;
    /// it is not sampled from or snapped to a spline. This first slice uses a
    /// single longitudinal degree of freedom and one equivalent driven-wheel set.
    /// </summary>
    public static StepObservation Advance(
        LocomotiveDefinition locomotive,
        Consist consist,
        TrainState state,
        ControllerCommand command,
        double supplyVoltageVolts,
        double supplyCurrentLimitAmperes,
        double gradeRadians,
        double deltaTimeSeconds,
        double gravitationalAccelerationMetresPerSecondSquared = 9.80665d)
    {
        ArgumentNullException.ThrowIfNull(locomotive);
        ArgumentNullException.ThrowIfNull(consist);
        locomotive.Validate();
        command.Validate();
        if (!state.IsValid)
            throw new ArgumentException("Train state must be finite and have a valid logical clock.", nameof(state));
        if (!double.IsFinite(supplyVoltageVolts) || supplyVoltageVolts < 0d)
            throw new ArgumentOutOfRangeException(nameof(supplyVoltageVolts), "Supply voltage must be finite and non-negative.");
        if (!double.IsFinite(supplyCurrentLimitAmperes) || supplyCurrentLimitAmperes < 0d)
            throw new ArgumentOutOfRangeException(nameof(supplyCurrentLimitAmperes), "Supply current limit must be finite and non-negative.");
        if (!double.IsFinite(gradeRadians) || Math.Abs(gradeRadians) > (Math.PI / 4d))
            throw new ArgumentOutOfRangeException(nameof(gradeRadians), "Grade angle must be finite and within ±45 degrees.");
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d || deltaTimeSeconds > 0.25d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds), "Fixed timestep must be positive and no greater than 0.25 seconds.");
        if (!double.IsFinite(gravitationalAccelerationMetresPerSecondSquared) ||
            gravitationalAccelerationMetresPerSecondSquared <= 0d)
            throw new ArgumentOutOfRangeException(nameof(gravitationalAccelerationMetresPerSecondSquared));

        var totalMass = consist.TotalMassKg(locomotive);
        var rollingCoefficient = consist.CombinedRollingResistanceCoefficient(locomotive);
        var normalLoad = totalMass * gravitationalAccelerationMetresPerSecondSquared * Math.Cos(gradeRadians);
        var adhesionLimit = locomotive.AdhesionCoefficient * normalLoad;
        var gradeResistance = totalMass * gravitationalAccelerationMetresPerSecondSquared * Math.Sin(gradeRadians);
        var speedSign = Math.Sign(state.SpeedMetresPerSecond);
        var directionPending = command.Direction != 0 && speedSign != 0 && speedSign != command.Direction;
        var driveDirection = directionPending || command.Direction == 0 ? 0 : command.Direction;

        var wheelAngularVelocity = state.MotorAngularVelocityRadiansPerSecond / locomotive.GearRatio;
        var wheelSurfaceSpeed = wheelAngularVelocity * locomotive.DrivenWheelRadiusMetres;
        var motorAngularSpeed = Math.Abs(state.MotorAngularVelocityRadiansPerSecond);
        var availableCurrent = Math.Min(locomotive.MaximumMotorCurrentAmperes, supplyCurrentLimitAmperes);
        var commandedVoltage = supplyVoltageVolts * command.Throttle;
        var current = driveDirection == 0
            ? 0d
            : Math.Clamp((commandedVoltage -
                (locomotive.MotorBackEmfConstantVoltSecondsPerRadian * motorAngularSpeed)) /
                locomotive.MotorResistanceOhms, 0d, availableCurrent);
        var motorTorqueMagnitude = locomotive.MotorTorqueConstantNewtonMetresPerAmpere * current;
        var wheelTorqueMagnitude = motorTorqueMagnitude * locomotive.GearRatio * locomotive.GearEfficiency;
        var motorForceAtWheel = driveDirection * wheelTorqueMagnitude / locomotive.DrivenWheelRadiusMetres;
        var rollingMagnitude = rollingCoefficient * normalLoad;
        var resistanceDirection = speedSign != 0 ? speedSign : Math.Sign(motorForceAtWheel - gradeResistance);
        var rollingForce = resistanceDirection * rollingMagnitude;
        // Enforce rolling contact while adhesion is available. Wheel rotational
        // inertia contributes an equivalent mass; once the required contact force
        // exceeds adhesion, the contact force saturates and wheel speed can diverge.
        var rotationalEquivalentMass = locomotive.DrivenWheelInertiaKgMetresSquared /
            (locomotive.DrivenWheelRadiusMetres * locomotive.DrivenWheelRadiusMetres);
        var requestedTractiveForce = (motorForceAtWheel +
            (rotationalEquivalentMass * (gradeResistance + rollingForce) / totalMass)) /
            (1d + (rotationalEquivalentMass / totalMass));
        var slipping = Math.Abs(requestedTractiveForce) > adhesionLimit + 1e-12d;
        var tractiveForce = Math.Clamp(requestedTractiveForce, -adhesionLimit, adhesionLimit);
        var requestedTractiveMagnitude = Math.Abs(requestedTractiveForce);
        var actualTractiveMagnitude = Math.Abs(tractiveForce);
        var brakeMagnitude = Math.Min(command.BrakeForceNewtons, Math.Abs(state.SpeedMetresPerSecond) > 0d
            ? command.BrakeForceNewtons
            : Math.Abs(tractiveForce - gradeResistance - rollingForce));
        var brakeForce = speedSign != 0
            ? speedSign * brakeMagnitude
            : Math.Sign(tractiveForce - gradeResistance - rollingForce) * brakeMagnitude;
        var netForce = tractiveForce - gradeResistance - rollingForce - brakeForce;
        var acceleration = netForce / totalMass;
        var nextSpeed = state.SpeedMetresPerSecond + (acceleration * deltaTimeSeconds);

        // A braking/reversal command may bring the train to rest, but cannot flip
        // its velocity in one step. The opposite direction can propel next step.
        if (speedSign != 0 && Math.Sign(nextSpeed) != speedSign && Math.Sign(netForce) != speedSign)
            nextSpeed = 0d;

        var nextDistance = state.DistanceMetres + (nextSpeed * deltaTimeSeconds);
        double nextMotorAngularVelocity;
        if (!slipping)
        {
            nextMotorAngularVelocity = (nextSpeed / locomotive.DrivenWheelRadiusMetres) * locomotive.GearRatio;
        }
        else
        {
            var wheelContactTorque = tractiveForce * locomotive.DrivenWheelRadiusMetres;
            var wheelAngularAcceleration =
                (driveDirection * wheelTorqueMagnitude - wheelContactTorque) /
                locomotive.DrivenWheelInertiaKgMetresSquared;
            nextMotorAngularVelocity = state.MotorAngularVelocityRadiansPerSecond +
                (wheelAngularAcceleration * locomotive.GearRatio * deltaTimeSeconds);
        }
        var electricalPower = supplyVoltageVolts * current;
        var nextEnergy = state.ElectricalEnergyConsumedJoules + (electricalPower * deltaTimeSeconds);
        var nextElapsed = state.ElapsedTimeSeconds + deltaTimeSeconds;

        var wheelSurfaceNext = (nextMotorAngularVelocity / locomotive.GearRatio) *
            locomotive.DrivenWheelRadiusMetres;
        var slipDenominator = Math.Max(Math.Abs(nextSpeed), 0.05d);
        var slipRatio = (Math.Abs(wheelSurfaceNext) - Math.Abs(nextSpeed)) / slipDenominator;
        if (!double.IsFinite(normalLoad) || !double.IsFinite(adhesionLimit) ||
            !double.IsFinite(gradeResistance) || !double.IsFinite(rollingForce) ||
            !double.IsFinite(current) || !double.IsFinite(motorTorqueMagnitude) ||
            !double.IsFinite(wheelTorqueMagnitude) || !double.IsFinite(requestedTractiveMagnitude) ||
            !double.IsFinite(actualTractiveMagnitude) || !double.IsFinite(acceleration) ||
            !double.IsFinite(nextSpeed) || !double.IsFinite(nextDistance) ||
            !double.IsFinite(nextMotorAngularVelocity) || !double.IsFinite(electricalPower) ||
            !double.IsFinite(nextEnergy) || !double.IsFinite(nextElapsed) || !double.IsFinite(slipRatio))
            throw new OverflowException("The HO train step produced a value outside finite double range.");

        var nextState = new TrainState(
            checked(state.StepIndex + 1),
            nextElapsed,
            nextDistance,
            nextSpeed,
            nextMotorAngularVelocity,
            nextEnergy);

        return new StepObservation(
            nextState,
            locomotive.ParameterSetId,
            locomotive.ParameterProvenance,
            locomotive.Maturity,
            supplyVoltageVolts,
            current,
            electricalPower,
            driveDirection * motorTorqueMagnitude,
            driveDirection * wheelTorqueMagnitude,
            requestedTractiveMagnitude,
            tractiveForce,
            adhesionLimit,
            rollingForce,
            gradeResistance,
            brakeForce,
            wheelSurfaceNext,
            slipRatio,
            slipping,
            directionPending);
    }

    private static void Positive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be positive and finite.");
    }

    private static void UnitInterval(double value, string name, bool strictlyPositive)
    {
        if (!double.IsFinite(value) || value < 0d || value > 1d || (strictlyPositive && value == 0d))
            throw new ArgumentOutOfRangeException(name, "Value must be in the supported interval [0, 1].");
    }
}
