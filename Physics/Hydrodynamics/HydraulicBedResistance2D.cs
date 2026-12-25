namespace TheSingularityWorkshop.Physics.Hydrodynamics;

using TheSingularityWorkshop.Physics.Geology;

/// <summary>Evidence-bearing per-cell Darcy-Weisbach resistance for one exact water snapshot.</summary>
/// <remarks>
/// The Darcy friction factor is dimensionless and must be supplied for every cell with provenance.
/// It is not inferred from a material name or terrain slope. This contract does not calculate the
/// factor, advance the water solver, or modify its fixed-bed momentum equations.
/// </remarks>
public sealed class HydraulicBedResistance2D
{
    /// <summary>Stable schema identifier for this hydraulic resistance field.</summary>
    public const string SchemaId = "physics.hydrodynamics.hydraulic-bed-resistance-2d.v1";
    private readonly MaterialPropertyEvidence[] _factors;

    /// <summary>Creates a per-cell resistance field bound to one exact immutable water snapshot.</summary>
    /// <param name="waterSnapshot">The water snapshot whose cells define this field.</param>
    /// <param name="darcyFrictionFactors">One positive, dimensionless, evidence-bearing Darcy factor per cell.</param>
    public HydraulicBedResistance2D(
        BathymetricShallowWaterSnapshot2D waterSnapshot,
        IReadOnlyList<MaterialPropertyEvidence> darcyFrictionFactors)
    {
        WaterSnapshot = waterSnapshot ?? throw new ArgumentNullException(nameof(waterSnapshot));
        ArgumentNullException.ThrowIfNull(darcyFrictionFactors);
        var count = checked(waterSnapshot.Width * waterSnapshot.Height);
        if (darcyFrictionFactors.Count != count)
            throw new ArgumentException("One evidence-bearing Darcy friction factor is required per water cell.", nameof(darcyFrictionFactors));

        _factors = new MaterialPropertyEvidence[count];
        for (var i = 0; i < count; i++)
        {
            var factor = darcyFrictionFactors[i];
            if (factor.Value <= 0d || !string.Equals(factor.Unit, "1", StringComparison.Ordinal))
                throw new ArgumentException("Darcy friction factors must be positive, dimensionless values.", nameof(darcyFrictionFactors));
            _factors[i] = factor;
        }
        DarcyFrictionFactors = Array.AsReadOnly(_factors);
    }

    /// <summary>Builds a complete per-cell resistance field using bounded Limerinos grain roughness.</summary>
    /// <param name="waterSnapshot">Exact immutable snapshot defining the row-major cell grid.</param>
    /// <param name="hydraulicRadiusMeters">One independently established hydraulic radius in metres per cell.</param>
    /// <param name="d84">One evidence-bearing D84 measurement in metres per cell.</param>
    /// <param name="applicability">One explicit Limerinos reach-applicability declaration per cell.</param>
    /// <param name="gravityMetersPerSecondSquared">Local gravitational acceleration in m/s².</param>
    /// <remarks>
    /// This factory does not infer hydraulic radius from water depth, and does not infer reach
    /// applicability from the snapshot. All three per-cell inputs must match the snapshot cell count.
    /// </remarks>
    public static HydraulicBedResistance2D FromLimerinosGrainRoughness(
        BathymetricShallowWaterSnapshot2D waterSnapshot,
        IReadOnlyList<double> hydraulicRadiusMeters,
        IReadOnlyList<MaterialPropertyEvidence> d84,
        IReadOnlyList<LimerinosApplicability2D> applicability,
        double gravityMetersPerSecondSquared = 9.80665d)
    {
        ArgumentNullException.ThrowIfNull(waterSnapshot);
        ArgumentNullException.ThrowIfNull(hydraulicRadiusMeters);
        ArgumentNullException.ThrowIfNull(d84);
        ArgumentNullException.ThrowIfNull(applicability);
        var count = checked(waterSnapshot.Width * waterSnapshot.Height);
        if (hydraulicRadiusMeters.Count != count || d84.Count != count || applicability.Count != count)
            throw new ArgumentException("Hydraulic radius, D84, and applicability inputs must each contain exactly one entry per water cell.");

        var factors = new MaterialPropertyEvidence[count];
        for (var i = 0; i < count; i++)
        {
            var result = LimerinosGrainRoughnessResult2D.Calculate(
                hydraulicRadiusMeters[i], d84[i],
                applicability[i] ?? throw new ArgumentException($"Limerinos applicability is missing at cell {i}.", nameof(applicability)),
                gravityMetersPerSecondSquared);
            factors[i] = result.DarcyFrictionFactor;
        }

        return new HydraulicBedResistance2D(waterSnapshot, factors);
    }

    /// <summary>Gets the stable schema identifier.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact immutable water snapshot to which this field is bound.</summary>
    public BathymetricShallowWaterSnapshot2D WaterSnapshot { get; }
    /// <summary>Gets the per-cell Darcy friction factors with their evidence metadata.</summary>
    public IReadOnlyList<MaterialPropertyEvidence> DarcyFrictionFactors { get; }
}
