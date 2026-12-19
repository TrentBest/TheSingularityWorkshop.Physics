using TheSingularityWorkshop.Physics.Thermodynamics;

namespace TheSingularityWorkshop.Physics.Nuclear;

/// <summary>
/// Explicitly transfers every joule reported by a declared nuclear thermal-source interval
/// into one lumped thermal receiver. No coolant, transport loss, heat rejection, or conversion
/// is inferred at this boundary.
/// </summary>
public static class NuclearThermalSourceCoupling
{
    /// <summary>
    /// Advances the declared source and applies its complete interval energy input to a receiver.
    /// </summary>
    /// <param name="definition">Versioned declared source and provenance.</param>
    /// <param name="sourceState">Cumulative source state before the interval.</param>
    /// <param name="receiver">Valid lumped thermal receiver.</param>
    /// <param name="durationSeconds">Positive interval duration in seconds.</param>
    /// <param name="residualHeatPowerWatts">Independent caller-declared residual-heat power in watts.</param>
    /// <param name="absoluteBalanceToleranceJoules">Non-negative finite energy-balance tolerance in joules.</param>
    /// <returns>Immutable source, receiver, transfer, and conservation evidence.</returns>
    public static NuclearThermalSourceCouplingObservation Advance(
        DeclaredNuclearThermalSourceDefinition definition,
        NuclearThermalSourceState sourceState,
        LumpedThermalState receiver,
        double durationSeconds,
        double residualHeatPowerWatts = 0d,
        double absoluteBalanceToleranceJoules = 1e-8d)
    {
        if (!receiver.IsValid)
            throw new ArgumentException("The receiving thermal state must be valid.", nameof(receiver));
        if (!double.IsFinite(absoluteBalanceToleranceJoules) || absoluteBalanceToleranceJoules < 0d)
            throw new ArgumentOutOfRangeException(nameof(absoluteBalanceToleranceJoules),
                "Energy-balance tolerance must be finite and non-negative.");

        var source = DeclaredNuclearThermalSource.Advance(
            definition, sourceState, durationSeconds, residualHeatPowerWatts);
        var nextReceiver = receiver.ApplyNetEnergyTransfer(source.TotalThermalEnergyInputJoules);
        var receiverEnergyChange = nextReceiver.SensibleEnergyRelativeToReferenceJoules
            - receiver.SensibleEnergyRelativeToReferenceJoules;
        var balanceResidual = source.TotalThermalEnergyInputJoules - receiverEnergyChange;

        if (!double.IsFinite(receiverEnergyChange) || !double.IsFinite(balanceResidual))
            throw new OverflowException("The source-to-receiver energy balance is outside finite double range.");

        return new NuclearThermalSourceCouplingObservation(
            source,
            receiver,
            nextReceiver,
            source.TotalThermalEnergyInputJoules,
            receiverEnergyChange,
            balanceResidual,
            absoluteBalanceToleranceJoules,
            Math.Abs(balanceResidual) <= absoluteBalanceToleranceJoules);
    }
}

/// <summary>Immutable evidence for one declared-source to lumped-receiver transfer.</summary>
public sealed record NuclearThermalSourceCouplingObservation(
    NuclearThermalSourceObservation SourceObservation,
    LumpedThermalState InitialReceiver,
    LumpedThermalState FinalReceiver,
    double EnergyTransferredToReceiverJoules,
    double ReceiverSensibleEnergyChangeJoules,
    double EnergyBalanceResidualJoules,
    double AbsoluteBalanceToleranceJoules,
    bool IsEnergyBalanced);
