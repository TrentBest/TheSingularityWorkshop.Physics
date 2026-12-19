namespace TheSingularityWorkshop.Physics.Thermodynamics;

/// <summary>
/// An explicitly declared ideal fixed-temperature thermal reservoir.
/// </summary>
/// <remarks>
/// The reservoir has unlimited capacity and never changes temperature. Conductance is
/// caller-supplied; this definition does not infer convection, radiation, geometry, or flow.
/// Identity fields preserve the provenance of the boundary declaration in observations.
/// </remarks>
public sealed record FixedTemperatureThermalBoundary(
    double EnvironmentTemperatureKelvin,
    double ConductanceWattsPerKelvin,
    string ModelId,
    string ModelVersion,
    string EvidenceId)
{
    /// <summary>Validates the physical values and required model/evidence identity.</summary>
    public void EnsureValid()
    {
        if (!double.IsFinite(EnvironmentTemperatureKelvin) || EnvironmentTemperatureKelvin < 0d)
            throw new ArgumentOutOfRangeException(nameof(EnvironmentTemperatureKelvin), "Environment temperature must be finite and non-negative.");
        if (!double.IsFinite(ConductanceWattsPerKelvin) || ConductanceWattsPerKelvin < 0d)
            throw new ArgumentOutOfRangeException(nameof(ConductanceWattsPerKelvin), "Conductance must be finite and non-negative.");
        if (string.IsNullOrWhiteSpace(ModelId))
            throw new ArgumentException("A model identity is required.", nameof(ModelId));
        if (string.IsNullOrWhiteSpace(ModelVersion))
            throw new ArgumentException("A model version is required.", nameof(ModelVersion));
        if (string.IsNullOrWhiteSpace(EvidenceId))
            throw new ArgumentException("An evidence identity is required.", nameof(EvidenceId));
    }
}

/// <summary>
/// Applies one analytical exchange between a lumped body and an ideal fixed-temperature reservoir.
/// </summary>
/// <remarks>
/// For constant body heat capacity C and declared conductance G, the temperature difference
/// decays as (T - T_environment) exp(-G t / C). The reservoir is an ideal boundary, not a
/// second modeled body. This is not a spatial heat equation or a convection/radiation law.
/// </remarks>
public static class FixedTemperatureThermalBoundaryExchange
{
    /// <summary>Calculates one deterministic fixed-temperature boundary exchange.</summary>
    /// <param name="initialBody">Valid constant-capacity lumped body.</param>
    /// <param name="boundary">Caller-declared ideal reservoir and provenance.</param>
    /// <param name="durationSeconds">Positive finite logical interval in seconds.</param>
    /// <param name="absoluteToleranceJoules">Non-negative finite tolerance for the signed energy residual.</param>
    public static FixedTemperatureThermalBoundaryExchangeResult Transfer(
        LumpedThermalState initialBody,
        FixedTemperatureThermalBoundary boundary,
        double durationSeconds,
        double absoluteToleranceJoules = 1e-9d)
    {
        if (!initialBody.IsValid)
            throw new ArgumentException("The initial thermal body must be valid.", nameof(initialBody));
        ArgumentNullException.ThrowIfNull(boundary);
        boundary.EnsureValid();

        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Duration must be finite and positive.");
        if (!double.IsFinite(absoluteToleranceJoules) || absoluteToleranceJoules < 0d)
            throw new ArgumentOutOfRangeException(nameof(absoluteToleranceJoules), "Tolerance must be finite and non-negative.");

        var heatCapacity = initialBody.MassKilograms
            * initialBody.SpecificHeatCapacityJoulesPerKilogramKelvin;
        if (!double.IsFinite(heatCapacity) || heatCapacity <= 0d)
            throw new OverflowException("The body's heat capacity is outside finite positive double range.");

        var exponent = CalculateDimensionlessExposure(
            boundary.ConductanceWattsPerKelvin, durationSeconds, heatCapacity);
        var exchangedFraction = OneMinusExponentialDecay(exponent);
        var temperatureDifference = boundary.EnvironmentTemperatureKelvin - initialBody.TemperatureKelvin;
        var energyTransferredIntoBody = heatCapacity * (temperatureDifference * exchangedFraction);
        if (!double.IsFinite(energyTransferredIntoBody))
            throw new OverflowException("The boundary energy exchange is outside finite double range.");

        // Advance temperature from the analytical response directly. Routing this exact
        // exchange through the generic energy-inversion helper can lose the reservoir limit
        // to cancellation when the reference temperature is far from the body temperature.
        var finalTemperature = initialBody.TemperatureKelvin
            + (temperatureDifference * exchangedFraction);
        if (!double.IsFinite(finalTemperature))
            throw new OverflowException("The resulting body temperature is outside finite double range.");
        if (finalTemperature < 0d)
            throw new OverflowException("The analytical boundary response produced an unrepresentable temperature below absolute zero.");

        var finalBody = initialBody with { TemperatureKelvin = finalTemperature };
        if (!finalBody.IsValid)
            throw new OverflowException("The resulting thermal body state is not representable as a valid finite state.");

        var bodyEnergyChange = finalBody.SensibleEnergyRelativeToReferenceJoules
            - initialBody.SensibleEnergyRelativeToReferenceJoules;
        if (!double.IsFinite(bodyEnergyChange))
            throw new OverflowException("The body's sensible-energy change is outside finite double range.");

        var boundaryEnergyChange = -energyTransferredIntoBody;
        var residual = bodyEnergyChange + boundaryEnergyChange;
        if (!double.IsFinite(residual))
            throw new OverflowException("The boundary energy-balance residual is outside finite double range.");

        return new FixedTemperatureThermalBoundaryExchangeResult(
            boundary,
            durationSeconds,
            initialBody,
            finalBody,
            energyTransferredIntoBody,
            bodyEnergyChange,
            boundaryEnergyChange,
            residual,
            absoluteToleranceJoules,
            Math.Abs(residual) <= absoluteToleranceJoules);
    }

    private static double CalculateDimensionlessExposure(double conductance, double duration, double heatCapacity)
    {
        if (conductance == 0d)
            return 0d;

        // Logarithms avoid overflowing G * duration when the physically relevant quotient is finite.
        var logExposure = Math.Log(conductance) + Math.Log(duration) - Math.Log(heatCapacity);
        if (logExposure >= Math.Log(double.MaxValue))
            return double.PositiveInfinity;
        if (logExposure <= Math.Log(double.Epsilon))
            return 0d;
        return Math.Exp(logExposure);
    }

    private static double OneMinusExponentialDecay(double exposure)
    {
        if (exposure <= 0d)
            return 0d;
        if (exposure >= 50d)
            return 1d;

        // The short series avoids cancellation in 1 - exp(-x) for small x.
        if (exposure < 1e-4d)
        {
            var square = exposure * exposure;
            return exposure - (square / 2d) + (square * exposure / 6d)
                - (square * square / 24d) + (square * square * exposure / 120d);
        }

        return 1d - Math.Exp(-exposure);
    }
}

/// <summary>Immutable energy and state evidence for one fixed-temperature boundary interval.</summary>
/// <param name="Boundary">The exact immutable reservoir declaration used by the exchange.</param>
/// <param name="DurationSeconds">Explicit interval duration in seconds.</param>
/// <param name="InitialBody">Body state before the exchange.</param>
/// <param name="FinalBody">Body state after the exchange.</param>
/// <param name="EnergyTransferredIntoBodyJoules">Signed analytical energy transferred into the body.</param>
/// <param name="BodySensibleEnergyChangeJoules">Observed change in reference-relative body sensible energy.</param>
/// <param name="BoundaryEnergyChangeJoules">Equal-and-opposite ideal-boundary energy exchange.</param>
/// <param name="ResidualJoules">Body energy change plus the declared boundary exchange.</param>
/// <param name="ToleranceJoules">Caller-declared absolute residual tolerance.</param>
/// <param name="IsBalanced">Whether the absolute residual is within tolerance.</param>
public sealed record FixedTemperatureThermalBoundaryExchangeResult(
    FixedTemperatureThermalBoundary Boundary,
    double DurationSeconds,
    LumpedThermalState InitialBody,
    LumpedThermalState FinalBody,
    double EnergyTransferredIntoBodyJoules,
    double BodySensibleEnergyChangeJoules,
    double BoundaryEnergyChangeJoules,
    double ResidualJoules,
    double ToleranceJoules,
    bool IsBalanced);
