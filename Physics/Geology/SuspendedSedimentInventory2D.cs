namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>One material-resolved suspended-sediment mass entry for a terrain cell.</summary>
/// <param name="CellIndex">Row-major terrain cell index.</param>
/// <param name="MaterialId">Defined physical material identity carried by this suspended fraction.</param>
/// <param name="MassKilograms">Non-negative suspended mass in kilograms.</param>
public readonly record struct SuspendedSedimentFraction2D(
    int CellIndex,
    string MaterialId,
    double MassKilograms);

/// <summary>
/// Immutable per-cell, per-material suspended sediment inventory bound to an exact terrain revision.
/// </summary>
/// <remarks>
/// Unlike the aggregate suspended-mass field in <see cref="BedSedimentInventory2D"/>, this contract
/// retains a separate mass for every cell/material pair. It permits a cell to contain suspended
/// material different from its local bed material. Entries are integrated masses in kilograms,
/// not concentrations or flux rates. This type does not perform transport or mutate terrain.
/// </remarks>
public sealed class SuspendedSedimentInventory2D
{
    /// <summary>Stable schema identity for material-resolved suspended sediment.</summary>
    public const string SchemaId = "physics.geology.suspended-sediment-inventory-2d.v1";

    private readonly SuspendedSedimentFraction2D[] _fractions;
    private readonly double[] _cellMasses;
    private readonly IReadOnlyDictionary<(int CellIndex, string MaterialId), double> _massByCellAndMaterial;

    /// <summary>Creates an immutable material-resolved suspended inventory for one terrain revision.</summary>
    /// <param name="terrainRevision">Exact immutable terrain revision defining the row-major grid.</param>
    /// <param name="materials">Evidence-bearing material definitions referenced by fractions.</param>
    /// <param name="fractions">Sparse cell/material mass entries; each pair may occur at most once.</param>
    public SuspendedSedimentInventory2D(
        GeologicalTerrainRevision2D terrainRevision,
        IReadOnlyDictionary<string, BedMaterialProperties2D> materials,
        IReadOnlyList<SuspendedSedimentFraction2D> fractions)
    {
        TerrainRevision = terrainRevision ?? throw new ArgumentNullException(nameof(terrainRevision));
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentNullException.ThrowIfNull(fractions);

        var terrain = terrainRevision.Terrain;
        if (!string.Equals(terrain.LinearUnit, "m", StringComparison.Ordinal))
            throw new ArgumentException("Suspended sediment inventory requires a metre-based terrain revision.", nameof(terrainRevision));

        var materialCopy = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal);
        foreach (var pair in materials)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null ||
                !string.Equals(pair.Key, pair.Value.MaterialId, StringComparison.Ordinal) ||
                !materialCopy.TryAdd(pair.Key, pair.Value))
                throw new ArgumentException("Material definitions must have unique, non-empty keys matching their identities.", nameof(materials));
        }

        var count = checked(terrain.Width * terrain.Height);
        _cellMasses = new double[count];
        _fractions = new SuspendedSedimentFraction2D[fractions.Count];
        var byPair = new Dictionary<(int CellIndex, string MaterialId), double>();
        for (var i = 0; i < fractions.Count; i++)
        {
            var fraction = fractions[i];
            if (fraction.CellIndex < 0 || fraction.CellIndex >= count)
                throw new ArgumentOutOfRangeException(nameof(fractions), $"Fraction {i} has a cell index outside the terrain grid.");
            if (string.IsNullOrWhiteSpace(fraction.MaterialId) || !materialCopy.ContainsKey(fraction.MaterialId))
                throw new ArgumentException($"Fraction {i} references an undefined material identity.", nameof(fractions));
            if (!double.IsFinite(fraction.MassKilograms) || fraction.MassKilograms < 0d)
                throw new ArgumentOutOfRangeException(nameof(fractions), $"Fraction {i} mass must be finite and non-negative.");

            var key = (fraction.CellIndex, fraction.MaterialId);
            if (!byPair.TryAdd(key, fraction.MassKilograms))
                throw new ArgumentException($"Cell {fraction.CellIndex} contains duplicate entries for material '{fraction.MaterialId}'.", nameof(fractions));

            var next = _cellMasses[fraction.CellIndex] + fraction.MassKilograms;
            if (!double.IsFinite(next))
                throw new ArithmeticException($"Suspended mass accumulation overflowed at cell {fraction.CellIndex}.");
            _cellMasses[fraction.CellIndex] = next;
            _fractions[i] = fraction;
        }

        Materials = new System.Collections.ObjectModel.ReadOnlyDictionary<string, BedMaterialProperties2D>(materialCopy);
        Fractions = Array.AsReadOnly(_fractions);
        CellMassKilograms = Array.AsReadOnly(_cellMasses);
        _massByCellAndMaterial = new System.Collections.ObjectModel.ReadOnlyDictionary<(int CellIndex, string MaterialId), double>(byPair);
    }

    /// <summary>Gets the stable schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact terrain revision defining the grid.</summary>
    public GeologicalTerrainRevision2D TerrainRevision { get; }
    /// <summary>Gets grid width in cells.</summary>
    public int Width => TerrainRevision.Terrain.Width;
    /// <summary>Gets grid height in cells.</summary>
    public int Height => TerrainRevision.Terrain.Height;
    /// <summary>Gets immutable material definitions referenced by the inventory.</summary>
    public IReadOnlyDictionary<string, BedMaterialProperties2D> Materials { get; }
    /// <summary>Gets immutable sparse per-cell, per-material suspended mass entries.</summary>
    public IReadOnlyList<SuspendedSedimentFraction2D> Fractions { get; }
    /// <summary>Gets total suspended sediment mass per cell, row-major kg.</summary>
    public IReadOnlyList<double> CellMassKilograms { get; }

    /// <summary>Gets suspended mass for one cell/material pair, or zero when the pair is absent.</summary>
    public double GetMassKilograms(int cellIndex, string materialId)
    {
        if (cellIndex < 0 || cellIndex >= Width * Height)
            throw new ArgumentOutOfRangeException(nameof(cellIndex));
        if (string.IsNullOrWhiteSpace(materialId) || !Materials.ContainsKey(materialId))
            throw new ArgumentException("Material identity must resolve in this inventory.", nameof(materialId));
        return _massByCellAndMaterial.TryGetValue((cellIndex, materialId), out var mass) ? mass : 0d;
    }
}
