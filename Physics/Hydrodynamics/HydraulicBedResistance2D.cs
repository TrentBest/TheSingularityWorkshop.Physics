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
    public const string SchemaId = "physics.hydrodynamics.hydraulic-bed-resistance-2d.v1";
    private readonly MaterialPropertyEvidence[] _factors;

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

    public string Schema => SchemaId;
    public BathymetricShallowWaterSnapshot2D WaterSnapshot { get; }
    public IReadOnlyList<MaterialPropertyEvidence> DarcyFrictionFactors { get; }
}
