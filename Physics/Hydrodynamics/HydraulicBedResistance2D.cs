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

    /// <summary>Gets the stable schema identifier.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact immutable water snapshot to which this field is bound.</summary>
    public BathymetricShallowWaterSnapshot2D WaterSnapshot { get; }
    /// <summary>Gets the per-cell Darcy friction factors with their evidence metadata.</summary>
    public IReadOnlyList<MaterialPropertyEvidence> DarcyFrictionFactors { get; }
}
