using TheSingularityWorkshop.Physics.Materials;

namespace TheSingularityWorkshop.Physics.Thermodynamics;

/// <summary>
/// Performs one explicit conduction interval between two lumped bodies whose sensible
/// enthalpy is defined by caller-supplied temperature-dependent heat-capacity curves.
/// </summary>
/// <remarks>
/// The transfer uses Q = k A (T1 - T2) Δt / L, then inverts each body's integrated
/// enthalpy curve to obtain its final temperature. Conductivity is held constant over
/// the interval and must be valid at both initial temperatures. The update is rejected
/// if either body leaves its declared heat-capacity range or if the bodies exchange
/// temperature ordering. This is a lumped two-body model, not a spatial heat equation.
/// </remarks>
public static class TemperatureDependentThermalConduction
{
    /// <summary>Calculates one signed, bounded conduction transfer between two variable-capacity bodies.</summary>
    /// <param name="firstCurve">First body's caller-supplied heat-capacity curve.</param>
    /// <param name="firstMassKilograms">First body's positive mass in kilograms.</param>
    /// <param name="firstTemperatureKelvin">First body's initial absolute temperature.</param>
    /// <param name="secondCurve">Second body's caller-supplied heat-capacity curve.</param>
    /// <param name="secondMassKilograms">Second body's positive mass in kilograms.</param>
    /// <param name="secondTemperatureKelvin">Second body's initial absolute temperature.</param>
    /// <param name="thermalConductivity">Declared conductivity in W/(m*K), with temperature validity conditions.</param>
    /// <param name="contactAreaSquareMeters">Effective conducting area in square metres.</param>
    /// <param name="separationMeters">Conducting path length in metres.</param>
    /// <param name="durationSeconds">Positive explicit interval in seconds.</param>
    /// <returns>Initial/final body observations, declared property evidence, and signed transfer.</returns>
    public static TemperatureDependentThermalConductionResult Transfer(
        TemperatureDependentHeatCapacity firstCurve,
        double firstMassKilograms,
        double firstTemperatureKelvin,
        TemperatureDependentHeatCapacity secondCurve,
        double secondMassKilograms,
        double secondTemperatureKelvin,
        MaterialPropertyDefinition thermalConductivity,
        double contactAreaSquareMeters,
        double separationMeters,
        double durationSeconds)
    {
        ArgumentNullException.ThrowIfNull(firstCurve);
        ArgumentNullException.ThrowIfNull(secondCurve);
        ArgumentNullException.ThrowIfNull(thermalConductivity);

        ValidateBody(firstCurve, firstMassKilograms, firstTemperatureKelvin, nameof(firstMassKilograms));
        ValidateBody(secondCurve, secondMassKilograms, secondTemperatureKelvin, nameof(secondMassKilograms));
        ValidateConductivity(thermalConductivity, firstTemperatureKelvin, secondTemperatureKelvin);

        if (!double.IsFinite(contactAreaSquareMeters) || contactAreaSquareMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(contactAreaSquareMeters), "Conducting area must be finite and positive.");
        if (!double.IsFinite(separationMeters) || separationMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(separationMeters), "Conducting path length must be finite and positive.");
        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Duration must be finite and positive.");

        var conductance = thermalConductivity.Value * contactAreaSquareMeters / separationMeters;
        if (!double.IsFinite(conductance) || conductance <= 0d)
            throw new OverflowException("Thermal conductance is outside finite positive double range.");

        var transferredEnergy = conductance * (firstTemperatureKelvin - secondTemperatureKelvin) * durationSeconds;
        if (!double.IsFinite(transferredEnergy))
            throw new OverflowException("Thermal energy transfer is outside finite double range.");

        var finalFirstTemperature = firstCurve.ApplyNetEnergyTransfer(
            firstMassKilograms, firstTemperatureKelvin, -transferredEnergy);
        var finalSecondTemperature = secondCurve.ApplyNetEnergyTransfer(
            secondMassKilograms, secondTemperatureKelvin, transferredEnergy);

        if (firstTemperatureKelvin > secondTemperatureKelvin &&
            finalFirstTemperature < finalSecondTemperature)
            throw new InvalidOperationException("The interval would reverse the bodies' temperature ordering; reduce duration.");
        if (firstTemperatureKelvin < secondTemperatureKelvin &&
            finalFirstTemperature > finalSecondTemperature)
            throw new InvalidOperationException("The interval would reverse the bodies' temperature ordering; reduce duration.");

        var first = CreateBodyObservation(firstCurve, firstMassKilograms, firstTemperatureKelvin, finalFirstTemperature);
        var second = CreateBodyObservation(secondCurve, secondMassKilograms, secondTemperatureKelvin, finalSecondTemperature);
        return new TemperatureDependentThermalConductionResult(
            conductance,
            contactAreaSquareMeters,
            separationMeters,
            durationSeconds,
            thermalConductivity,
            transferredEnergy,
            first,
            second);
    }

    private static void ValidateBody(
        TemperatureDependentHeatCapacity curve,
        double massKilograms,
        double temperatureKelvin,
        string massParameterName)
    {
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(massParameterName, "Mass must be finite and positive.");
        _ = curve.GetSpecificEnthalpyChangeJoulesPerKilogram(temperatureKelvin, temperatureKelvin);
    }

    private static void ValidateConductivity(
        MaterialPropertyDefinition conductivity,
        double firstTemperatureKelvin,
        double secondTemperatureKelvin)
    {
        conductivity.EnsureValid();
        if (!string.Equals(conductivity.PropertyId, "thermal-conductivity", StringComparison.Ordinal))
            throw new ArgumentException("PropertyId must be 'thermal-conductivity'.", nameof(conductivity));
        if (!string.Equals(conductivity.Unit, "W/(m*K)", StringComparison.Ordinal))
            throw new ArgumentException("Thermal conductivity unit must be W/(m*K).", nameof(conductivity));
        if (conductivity.Value <= 0d)
            throw new ArgumentOutOfRangeException(nameof(conductivity), "Thermal conductivity must be positive.");
        if (!string.Equals(conductivity.ValidityQuantity, "temperature", StringComparison.Ordinal) ||
            !string.Equals(conductivity.ValidityUnit, "K", StringComparison.Ordinal))
            throw new ArgumentException("Thermal conductivity validity conditions must be expressed as temperature in kelvin.", nameof(conductivity));
        if (firstTemperatureKelvin < conductivity.ValidMinimum ||
            firstTemperatureKelvin > conductivity.ValidMaximum ||
            secondTemperatureKelvin < conductivity.ValidMinimum ||
            secondTemperatureKelvin > conductivity.ValidMaximum)
            throw new ArgumentOutOfRangeException(nameof(conductivity), "Both initial body temperatures must be inside the property's declared validity range.");
    }

    private static TemperatureDependentThermalBodyObservation CreateBodyObservation(
        TemperatureDependentHeatCapacity curve,
        double massKilograms,
        double initialTemperatureKelvin,
        double finalTemperatureKelvin) =>
        new(
            curve.MaterialId,
            curve.EvidenceStatus,
            curve.EvidenceSource,
            curve.EvidenceVersion,
            curve.EvidenceConditions,
            massKilograms,
            initialTemperatureKelvin,
            finalTemperatureKelvin,
            curve.GetSpecificEnthalpyChangeJoulesPerKilogram(initialTemperatureKelvin, finalTemperatureKelvin) * massKilograms);
}

/// <summary>Evidence for one lumped body participating in a variable-capacity conduction interval.</summary>
/// <param name="MaterialId">Caller-supplied material/reference identity from the heat-capacity curve.</param>
/// <param name="EvidenceStatus">Epistemic class of the heat-capacity curve.</param>
/// <param name="EvidenceSource">Source or fixture identifier for the curve.</param>
/// <param name="EvidenceVersion">Source or fixture revision for the curve.</param>
/// <param name="EvidenceConditions">Declared applicability conditions for the curve.</param>
/// <param name="MassKilograms">Body mass in kilograms.</param>
/// <param name="InitialTemperatureKelvin">Initial absolute temperature.</param>
/// <param name="FinalTemperatureKelvin">Final absolute temperature.</param>
/// <param name="StoredEnthalpyChangeJoules">Signed sensible-enthalpy change relative to the initial state.</param>
public sealed record TemperatureDependentThermalBodyObservation(
    string MaterialId,
    PropertyEvidenceStatus EvidenceStatus,
    string EvidenceSource,
    string EvidenceVersion,
    string EvidenceConditions,
    double MassKilograms,
    double InitialTemperatureKelvin,
    double FinalTemperatureKelvin,
    double StoredEnthalpyChangeJoules);

/// <summary>Immutable result of one variable-capacity, two-body conduction interval.</summary>
/// <param name="ThermalConductanceWattsPerKelvin">Conductance kA/L in W/K.</param>
/// <param name="ContactAreaSquareMeters">Effective conducting area in m².</param>
/// <param name="SeparationMeters">Conducting path length in m.</param>
/// <param name="DurationSeconds">Explicit interval in seconds.</param>
/// <param name="ThermalConductivity">The exact caller-supplied conductivity definition.</param>
/// <param name="EnergyTransferredFromFirstToSecondJoules">Signed internal transfer; positive means first to second.</param>
/// <param name="FirstBody">First body's curve provenance and before/after state.</param>
/// <param name="SecondBody">Second body's curve provenance and before/after state.</param>
public sealed record TemperatureDependentThermalConductionResult(
    double ThermalConductanceWattsPerKelvin,
    double ContactAreaSquareMeters,
    double SeparationMeters,
    double DurationSeconds,
    MaterialPropertyDefinition ThermalConductivity,
    double EnergyTransferredFromFirstToSecondJoules,
    TemperatureDependentThermalBodyObservation FirstBody,
    TemperatureDependentThermalBodyObservation SecondBody)
{
    /// <summary>Signed sum of the two bodies' stored sensible-enthalpy changes; internal transfer should cancel.</summary>
    public double EnergyBalanceResidualJoules =>
        FirstBody.StoredEnthalpyChangeJoules + SecondBody.StoredEnthalpyChangeJoules;
}
