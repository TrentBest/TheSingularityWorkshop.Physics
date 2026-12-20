using TheSingularityWorkshop.Physics.Chemistry;

namespace TheSingularityWorkshop.Physics.Radiation;

/// <summary>
/// Evaluates absorbed radiant power for a surface from an already-resolved incident gray irradiance.
/// </summary>
/// <remarks>
/// This evaluator does not locate or trace a source, calculate visibility or incidence angle, resolve
/// a spectrum, infer material properties, or update a thermal state. The caller supplies incident
/// irradiance at the surface and an explicit, condition-qualified gray absorptance fact.
/// </remarks>
public static class GraySurfaceAbsorption
{
    /// <summary>Stable property identifier required for the supplied gray absorptance fact.</summary>
    public const string GrayAbsorptancePropertyId = "optical.absorptance.gray";

    /// <summary>Unit identifier required for a dimensionless absorptance fraction.</summary>
    public const string FractionUnit = "1";

    /// <summary>Stable identity and version of this bounded evaluator.</summary>
    public const string ModelId = "physics.radiation.gray-surface-absorption.v1";

    /// <summary>
    /// Calculates the absorbed radiant power from incident gray irradiance and a sourced absorptance fact.
    /// </summary>
    /// <param name="observationId">Stable identity for this observation.</param>
    /// <param name="sourceId">Stable identity of the physical radiant source.</param>
    /// <param name="sourceRevision">Revision of the source observation that supplied incident irradiance.</param>
    /// <param name="surfaceId">Stable identity of the receiving surface.</param>
    /// <param name="materialId">Stable identity of the material assigned to the receiving surface.</param>
    /// <param name="logicalTick">Caller-owned logical simulation tick for this observation.</param>
    /// <param name="incidentIrradianceWattsPerSquareMeter">Already-resolved incident gray irradiance at the surface, in W/m².</param>
    /// <param name="surfaceAreaSquareMeters">Receiving area represented by the observation, in m².</param>
    /// <param name="sourceProvenance">Provenance for the incident-irradiance observation.</param>
    /// <param name="absorptanceFact">Known, condition-qualified, sourced gray absorptance point or range.</param>
    /// <returns>An immutable absorbed-power observation with lower and upper bounds in watts.</returns>
    public static GraySurfaceAbsorptionObservation Calculate(
        string observationId,
        string sourceId,
        string sourceRevision,
        string surfaceId,
        string materialId,
        long logicalTick,
        double incidentIrradianceWattsPerSquareMeter,
        double surfaceAreaSquareMeters,
        PropertyProvenance sourceProvenance,
        PropertyValueRecord absorptanceFact)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(observationId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRevision);
        ArgumentException.ThrowIfNullOrWhiteSpace(surfaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(materialId);
        if (logicalTick < 0)
            throw new ArgumentOutOfRangeException(nameof(logicalTick), "Logical tick must be non-negative.");

        ValidateNonNegativeFinite(
            incidentIrradianceWattsPerSquareMeter,
            nameof(incidentIrradianceWattsPerSquareMeter));
        ValidatePositiveFinite(surfaceAreaSquareMeters, nameof(surfaceAreaSquareMeters));

        ArgumentNullException.ThrowIfNull(sourceProvenance);
        if (!sourceProvenance.IsValid)
            throw new ArgumentException("Incident-irradiance provenance must be complete and valid.", nameof(sourceProvenance));

        ArgumentNullException.ThrowIfNull(absorptanceFact);
        absorptanceFact.EnsureValid();

        if (!StringComparer.Ordinal.Equals(absorptanceFact.SubjectId, materialId))
            throw new ArgumentException(
                "The absorptance fact subject must match the receiving material identity.",
                nameof(absorptanceFact));
        if (!StringComparer.Ordinal.Equals(absorptanceFact.PropertyId, GrayAbsorptancePropertyId))
            throw new ArgumentException(
                $"The property fact must use '{GrayAbsorptancePropertyId}'.",
                nameof(absorptanceFact));
        if (!StringComparer.Ordinal.Equals(absorptanceFact.Unit, FractionUnit))
            throw new ArgumentException(
                $"Gray absorptance must use the dimensionless unit '{FractionUnit}'.",
                nameof(absorptanceFact));
        if (absorptanceFact.Status != PropertyValueStatus.Known)
            throw new ArgumentException(
                "Gray absorptance must be explicitly known; unavailable states cannot be evaluated.",
                nameof(absorptanceFact));

        var minimumAbsorptance = absorptanceFact.MinimumValue!.Value;
        var maximumAbsorptance = absorptanceFact.MaximumValue!.Value;
        if (minimumAbsorptance < 0d || maximumAbsorptance > 1d)
            throw new ArgumentOutOfRangeException(
                nameof(absorptanceFact),
                "Gray absorptance bounds must lie within [0, 1].");

        var incidentPower = incidentIrradianceWattsPerSquareMeter * surfaceAreaSquareMeters;
        var minimumAbsorbedPower = incidentPower * minimumAbsorptance;
        var maximumAbsorbedPower = incidentPower * maximumAbsorptance;
        if (!double.IsFinite(incidentPower) ||
            !double.IsFinite(minimumAbsorbedPower) ||
            !double.IsFinite(maximumAbsorbedPower))
        {
            throw new ArithmeticException("Gray surface absorption exceeded the finite numeric range.");
        }

        return new GraySurfaceAbsorptionObservation(
            observationId,
            ModelId,
            sourceId,
            sourceRevision,
            surfaceId,
            materialId,
            logicalTick,
            incidentIrradianceWattsPerSquareMeter,
            surfaceAreaSquareMeters,
            incidentPower,
            minimumAbsorptance,
            maximumAbsorptance,
            minimumAbsorbedPower,
            maximumAbsorbedPower,
            absorptanceFact.Uncertainty,
            sourceProvenance,
            absorptanceFact.Conditions,
            absorptanceFact.Provenance);
    }

    private static void ValidateNonNegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }

    private static void ValidatePositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }
}

/// <summary>
/// Immutable source-backed observation of radiant power absorbed by one identified surface.
/// </summary>
/// <param name="ObservationId">Stable identity for this observation.</param>
/// <param name="ModelId">Exact evaluator identity and version.</param>
/// <param name="SourceId">Stable identity of the physical radiant source.</param>
/// <param name="SourceRevision">Revision of the source observation supplying incident irradiance.</param>
/// <param name="SurfaceId">Stable identity of the receiving surface.</param>
/// <param name="MaterialId">Stable identity of the receiving material.</param>
/// <param name="LogicalTick">Caller-owned logical simulation tick.</param>
/// <param name="IncidentIrradianceWattsPerSquareMeter">Incident gray irradiance at the surface, in W/m².</param>
/// <param name="SurfaceAreaSquareMeters">Receiving area, in m².</param>
/// <param name="IncidentPowerWatts">Incident radiant power over the receiving area, in W.</param>
/// <param name="MinimumAbsorptanceFraction">Lower bound of the sourced absorptance fact.</param>
/// <param name="MaximumAbsorptanceFraction">Upper bound of the sourced absorptance fact.</param>
/// <param name="MinimumAbsorbedPowerWatts">Lower bound of absorbed radiant power, in W.</param>
/// <param name="MaximumAbsorbedPowerWatts">Upper bound of absorbed radiant power, in W.</param>
/// <param name="AbsorptanceUncertainty">Optional source-declared uncertainty in the dimensionless absorptance unit.</param>
/// <param name="SourceProvenance">Provenance attached to the incident-irradiance observation.</param>
/// <param name="Conditions">Exact conditions attached to the absorptance fact.</param>
/// <param name="AbsorptanceProvenance">Source and evidence classification attached to the absorptance fact.</param>
public sealed record GraySurfaceAbsorptionObservation(
    string ObservationId,
    string ModelId,
    string SourceId,
    string SourceRevision,
    string SurfaceId,
    string MaterialId,
    long LogicalTick,
    double IncidentIrradianceWattsPerSquareMeter,
    double SurfaceAreaSquareMeters,
    double IncidentPowerWatts,
    double MinimumAbsorptanceFraction,
    double MaximumAbsorptanceFraction,
    double MinimumAbsorbedPowerWatts,
    double MaximumAbsorbedPowerWatts,
    double? AbsorptanceUncertainty,
    PropertyProvenance SourceProvenance,
    PropertyConditions Conditions,
    PropertyProvenance AbsorptanceProvenance);
