namespace TheSingularityWorkshop.Physics.Nuclear;

/// <summary>
/// Declares a constant macroscopic thermal-power input for an educational nuclear-energy
/// scenario. This is a source boundary, not a reactor-kinetics or neutron-transport model.
/// </summary>
/// <param name="ModelId">Stable identity for the declared source model.</param>
/// <param name="ModelVersion">Version of the declared source model.</param>
/// <param name="EvidenceReference">Provenance reference for the declared power assumption.</param>
/// <param name="DeclaredThermalPowerWatts">Constant declared thermal power in watts.</param>
public sealed record DeclaredNuclearThermalSourceDefinition(
    string ModelId,
    string ModelVersion,
    string EvidenceReference,
    double DeclaredThermalPowerWatts)
{
    /// <summary>Gets whether identity, provenance, and declared thermal power are admissible.</summary>
    public bool IsValid =>
        !string.IsNullOrWhiteSpace(ModelId) &&
        !string.IsNullOrWhiteSpace(ModelVersion) &&
        !string.IsNullOrWhiteSpace(EvidenceReference) &&
        double.IsFinite(DeclaredThermalPowerWatts) &&
        DeclaredThermalPowerWatts >= 0d;
}

/// <summary>Immutable cumulative state for a declared nuclear thermal-source boundary.</summary>
public readonly record struct NuclearThermalSourceState(
    double ElapsedSeconds,
    double CumulativeFissionEnergyJoules,
    double CumulativeResidualHeatEnergyJoules)
{
    /// <summary>Gets the zero-time, zero-energy initial state.</summary>
    public static NuclearThermalSourceState Initial => new(0d, 0d, 0d);

    /// <summary>Gets whether all cumulative quantities are finite and non-negative.</summary>
    public bool IsValid =>
        double.IsFinite(ElapsedSeconds) && ElapsedSeconds >= 0d &&
        double.IsFinite(CumulativeFissionEnergyJoules) && CumulativeFissionEnergyJoules >= 0d &&
        double.IsFinite(CumulativeResidualHeatEnergyJoules) && CumulativeResidualHeatEnergyJoules >= 0d;
}

/// <summary>
/// Advances a constant declared thermal-power source over explicit logical time.
/// Residual heat is an independent caller-supplied power input; it is never inferred from
/// shutdown, source power, or stored thermal energy.
/// </summary>
public static class DeclaredNuclearThermalSource
{
    /// <summary>
    /// Integrates declared source power and an independent residual-heat input over one interval.
    /// </summary>
    /// <param name="definition">Versioned source declaration and provenance.</param>
    /// <param name="state">Cumulative source state before this interval.</param>
    /// <param name="durationSeconds">Positive interval duration in seconds.</param>
    /// <param name="residualHeatPowerWatts">
    /// Explicitly declared residual-heat input during this interval, in watts. Defaults to zero.
    /// This is scenario input, not a decay-heat prediction.
    /// </param>
    /// <returns>An immutable interval observation and the next cumulative state.</returns>
    /// <exception cref="ArgumentException">The definition or initial state is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">An interval input is outside its admissible range.</exception>
    /// <exception cref="OverflowException">An integrated or cumulative quantity exceeds finite double range.</exception>
    public static NuclearThermalSourceObservation Advance(
        DeclaredNuclearThermalSourceDefinition definition,
        NuclearThermalSourceState state,
        double durationSeconds,
        double residualHeatPowerWatts = 0d)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (!definition.IsValid)
            throw new ArgumentException("The source definition, identity, provenance, and power must be valid.", nameof(definition));
        if (!state.IsValid)
            throw new ArgumentException("The initial source state must be finite and non-negative.", nameof(state));
        if (!double.IsFinite(durationSeconds) || durationSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), "Duration must be finite and positive.");
        if (!double.IsFinite(residualHeatPowerWatts) || residualHeatPowerWatts < 0d)
            throw new ArgumentOutOfRangeException(nameof(residualHeatPowerWatts), "Residual heat power must be finite and non-negative.");

        var fissionEnergy = definition.DeclaredThermalPowerWatts * durationSeconds;
        var residualHeatEnergy = residualHeatPowerWatts * durationSeconds;
        var totalHeatInput = fissionEnergy + residualHeatEnergy;
        var elapsed = state.ElapsedSeconds + durationSeconds;
        var cumulativeFission = state.CumulativeFissionEnergyJoules + fissionEnergy;
        var cumulativeResidual = state.CumulativeResidualHeatEnergyJoules + residualHeatEnergy;

        if (!double.IsFinite(fissionEnergy) ||
            !double.IsFinite(residualHeatEnergy) ||
            !double.IsFinite(totalHeatInput) ||
            !double.IsFinite(elapsed) ||
            !double.IsFinite(cumulativeFission) ||
            !double.IsFinite(cumulativeResidual))
            throw new OverflowException("The integrated or cumulative thermal-source quantities exceed finite double range.");

        var nextState = new NuclearThermalSourceState(elapsed, cumulativeFission, cumulativeResidual);
        return new NuclearThermalSourceObservation(
            definition.ModelId,
            definition.ModelVersion,
            definition.EvidenceReference,
            state,
            nextState,
            durationSeconds,
            definition.DeclaredThermalPowerWatts,
            residualHeatPowerWatts,
            fissionEnergy,
            residualHeatEnergy,
            totalHeatInput);
    }
}

/// <summary>Immutable interval evidence for one declared nuclear thermal-source boundary.</summary>
public sealed record NuclearThermalSourceObservation(
    string ModelId,
    string ModelVersion,
    string EvidenceReference,
    NuclearThermalSourceState InitialState,
    NuclearThermalSourceState FinalState,
    double DurationSeconds,
    double DeclaredThermalPowerWatts,
    double ResidualHeatPowerWatts,
    double FissionSourceEnergyJoules,
    double ResidualHeatEnergyJoules,
    double TotalThermalEnergyInputJoules);
