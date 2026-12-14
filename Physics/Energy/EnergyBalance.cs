namespace TheSingularityWorkshop.Physics.Energy;

/// <summary>Evaluates a declared system-boundary energy balance for one observation interval.</summary>
/// <remarks>
/// supplied = exported + (final stored - initial stored) + residual.
/// A positive residual is energy not accounted for by declared exports or storage; a negative
/// residual means declared exports and storage increase exceed declared supply. This calculator
/// does not identify the physical destination of a residual or infer hidden losses.
/// </remarks>
public static class EnergyBalance
{
    /// <summary>Evaluates energy accounting across one declared system boundary.</summary>
    public static EnergyBalanceObservation Observe(
        double suppliedEnergyJoules,
        double exportedEnergyJoules,
        double initialStoredEnergyJoules,
        double finalStoredEnergyJoules,
        double absoluteToleranceJoules = 1e-9,
        double relativeTolerance = 1e-9)
    {
        ValidateEnergy(suppliedEnergyJoules, nameof(suppliedEnergyJoules));
        ValidateEnergy(exportedEnergyJoules, nameof(exportedEnergyJoules));
        ValidateEnergy(initialStoredEnergyJoules, nameof(initialStoredEnergyJoules));
        ValidateEnergy(finalStoredEnergyJoules, nameof(finalStoredEnergyJoules));

        if (!double.IsFinite(absoluteToleranceJoules) || absoluteToleranceJoules < 0d)
            throw new ArgumentOutOfRangeException(nameof(absoluteToleranceJoules), "Absolute tolerance must be finite and non-negative.");
        if (!double.IsFinite(relativeTolerance) || relativeTolerance < 0d)
            throw new ArgumentOutOfRangeException(nameof(relativeTolerance), "Relative tolerance must be finite and non-negative.");

        var storedEnergyChange = finalStoredEnergyJoules - initialStoredEnergyJoules;
        var residual = suppliedEnergyJoules - exportedEnergyJoules - storedEnergyChange;
        var energyScale = Math.Max(
            Math.Max(suppliedEnergyJoules, exportedEnergyJoules),
            Math.Max(initialStoredEnergyJoules, finalStoredEnergyJoules));
        var relativeToleranceJoules = relativeTolerance * energyScale;

        if (!double.IsFinite(storedEnergyChange) ||
            !double.IsFinite(residual) ||
            !double.IsFinite(relativeToleranceJoules))
            throw new OverflowException("The calculated energy balance is outside the finite double range.");

        var toleranceJoules = Math.Max(absoluteToleranceJoules, relativeToleranceJoules);
        return new EnergyBalanceObservation(
            suppliedEnergyJoules,
            exportedEnergyJoules,
            initialStoredEnergyJoules,
            finalStoredEnergyJoules,
            storedEnergyChange,
            residual,
            toleranceJoules,
            Math.Abs(residual) <= toleranceJoules);
    }

    private static void ValidateEnergy(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(parameterName, "Energy values must be finite and non-negative.");
    }
}

/// <summary>Immutable energy accounting and residual evidence for one declared system boundary.</summary>
public sealed record EnergyBalanceObservation(
    double SuppliedEnergyJoules,
    double ExportedEnergyJoules,
    double InitialStoredEnergyJoules,
    double FinalStoredEnergyJoules,
    double StoredEnergyChangeJoules,
    double ResidualJoules,
    double ToleranceJoules,
    bool IsBalanced);
