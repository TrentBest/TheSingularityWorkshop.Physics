namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>One material-resolved contribution to a settled surface layer.</summary>
/// <param name="CellIndex">Row-major terrain cell index.</param>
/// <param name="MaterialId">Stable physical material identity.</param>
/// <param name="MassKilograms">Settled solid mass, kg.</param>
/// <param name="SolidVolumeCubicMetres">Material solid volume, m³.</param>
/// <param name="PoreVolumeCubicMetres">Intergranular pore volume implied by declared porosity, m³.</param>
/// <param name="BulkVolumeCubicMetres">Solid plus pore volume, m³.</param>
public readonly record struct SettledSedimentLayerFraction2D(
    int CellIndex,
    string MaterialId,
    double MassKilograms,
    double SolidVolumeCubicMetres,
    double PoreVolumeCubicMetres,
    double BulkVolumeCubicMetres);

/// <summary>Immutable geometric projection of material-resolved settled sediment on a terrain grid.</summary>
/// <remarks>
/// This projection converts settled mass using each material's evidence-backed solid density and
/// bed porosity. Material contributions are additive within each cell; no mixing, compaction,
/// sorting, stratigraphic order, or substrate displacement is modeled. Thickness is bulk deposit
/// volume divided by the terrain cell plan area. The source inventory and terrain are never mutated.
/// </remarks>
public sealed class SettledSedimentLayerGeometry2D
{
    /// <summary>Stable schema identity for the settled-layer geometry projection.</summary>
    public const string SchemaId = "physics.geology.settled-sediment-layer-geometry-2d.v1";

    private SettledSedimentLayerGeometry2D(
        SettledSedimentInventory2D sourceInventory,
        IReadOnlyList<SettledSedimentLayerFraction2D> fractions,
        double[] solidVolume,
        double[] poreVolume,
        double[] bulkVolume,
        double[] thickness)
    {
        SourceInventory = sourceInventory;
        Fractions = Array.AsReadOnly(fractions.ToArray());
        SolidVolumeCubicMetresByCell = Array.AsReadOnly(solidVolume);
        PoreVolumeCubicMetresByCell = Array.AsReadOnly(poreVolume);
        BulkVolumeCubicMetresByCell = Array.AsReadOnly(bulkVolume);
        ThicknessMetresByCell = Array.AsReadOnly(thickness);
    }

    /// <summary>Projects an immutable settled inventory into per-material volume and per-cell thickness.</summary>
    public static SettledSedimentLayerGeometry2D Project(SettledSedimentInventory2D inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        var terrain = inventory.TerrainRevision.Terrain;
        if (!string.Equals(terrain.LinearUnit, "m", StringComparison.Ordinal))
            throw new ArgumentException("Settled-layer geometry requires metre-based terrain.", nameof(inventory));

        var cellCount = checked(inventory.Width * inventory.Height);
        var cellArea = terrain.CellWidth * terrain.CellHeight;
        if (!double.IsFinite(cellArea) || cellArea <= 0d)
            throw new ArithmeticException("Terrain cell plan area must be finite and positive.");

        var fractions = new List<SettledSedimentLayerFraction2D>(inventory.Fractions.Count);
        var solid = new double[cellCount];
        var pore = new double[cellCount];
        var bulk = new double[cellCount];

        foreach (var fraction in inventory.Fractions)
        {
            var material = inventory.Materials[fraction.MaterialId];
            var density = material.SolidDensity
                ?? throw new InvalidOperationException($"Material '{fraction.MaterialId}' has no solid-density evidence.");
            var porosity = material.Porosity
                ?? throw new InvalidOperationException($"Material '{fraction.MaterialId}' has no porosity evidence.");

            if (!string.Equals(density.Unit, "kg/m^3", StringComparison.Ordinal) || density.Value <= 0d)
                throw new InvalidOperationException($"Material '{fraction.MaterialId}' requires positive solid density in kg/m^3.");
            if (!string.Equals(porosity.Unit, "1", StringComparison.Ordinal) || porosity.Value < 0d || porosity.Value >= 1d)
                throw new InvalidOperationException($"Material '{fraction.MaterialId}' requires porosity in [0,1).");

            var solidVolume = fraction.MassKilograms / density.Value;
            var bulkVolume = solidVolume / (1d - porosity.Value);
            var poreVolume = bulkVolume - solidVolume;
            if (!double.IsFinite(solidVolume) || solidVolume <= 0d ||
                !double.IsFinite(bulkVolume) || bulkVolume <= 0d ||
                !double.IsFinite(poreVolume) || poreVolume < 0d)
                throw new ArithmeticException("Settled sediment volume conversion produced an invalid result.");

            fractions.Add(new SettledSedimentLayerFraction2D(
                fraction.CellIndex, fraction.MaterialId, fraction.MassKilograms,
                solidVolume, poreVolume, bulkVolume));
            AddFinite(solid, fraction.CellIndex, solidVolume);
            AddFinite(pore, fraction.CellIndex, poreVolume);
            AddFinite(bulk, fraction.CellIndex, bulkVolume);
        }

        var thickness = new double[cellCount];
        for (var cell = 0; cell < cellCount; cell++)
        {
            thickness[cell] = bulk[cell] / cellArea;
            if (!double.IsFinite(thickness[cell]) || thickness[cell] < 0d)
                throw new ArithmeticException("Settled sediment thickness is invalid or overflowed.");
        }

        return new SettledSedimentLayerGeometry2D(inventory, fractions, solid, pore, bulk, thickness);
    }

    /// <summary>Gets the exact immutable settled inventory projected.</summary>
    public SettledSedimentInventory2D SourceInventory { get; }
    /// <summary>Gets deterministic per-cell/material mass and volume contributions.</summary>
    public IReadOnlyList<SettledSedimentLayerFraction2D> Fractions { get; }
    /// <summary>Gets total material solid volume by row-major cell, m³.</summary>
    public IReadOnlyList<double> SolidVolumeCubicMetresByCell { get; }
    /// <summary>Gets total intergranular pore volume by row-major cell, m³.</summary>
    public IReadOnlyList<double> PoreVolumeCubicMetresByCell { get; }
    /// <summary>Gets total bulk deposit volume by row-major cell, m³.</summary>
    public IReadOnlyList<double> BulkVolumeCubicMetresByCell { get; }
    /// <summary>Gets bulk deposit thickness by row-major cell, m.</summary>
    public IReadOnlyList<double> ThicknessMetresByCell { get; }

    private static void AddFinite(double[] values, int index, double amount)
    {
        var next = values[index] + amount;
        if (!double.IsFinite(next))
            throw new ArithmeticException("Settled sediment volume accumulation overflowed.");
        values[index] = next;
    }
}
