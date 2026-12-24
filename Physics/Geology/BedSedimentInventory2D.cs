using System.Collections.ObjectModel;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// Immutable, terrain-revision-bound per-cell bed and suspended-sediment inventory.
/// </summary>
/// <remarks>
/// Each cell currently has one material identity and separate quantities for bed solid volume,
/// bed pore volume, erodible solid volume, and suspended sediment mass. Volumes are cubic metres
/// per cell; suspended mass is kilograms per cell. This inventory does not infer bed thickness
/// from terrain elevation because no lower bed-layer datum is supplied. It does not perform
/// erosion, transport, settling, deposition, or terrain mutation.
/// </remarks>
public sealed class BedSedimentInventory2D
{
    /// <summary>Stable schema identity for this inventory contract.</summary>
    public const string SchemaId = "physics.geology.bed-sediment-inventory-2d.v1";

    private readonly string[] _materialIds;
    private readonly double[] _bedSolidVolumes;
    private readonly double[] _bedPoreVolumes;
    private readonly double[] _erodibleSolidVolumes;
    private readonly double[] _suspendedSedimentMasses;
    private readonly double _cellAreaSquareMetres;

    /// <summary>Creates an immutable inventory aligned to an exact geological terrain revision.</summary>
    public BedSedimentInventory2D(
        GeologicalTerrainRevision2D terrainRevision,
        IReadOnlyList<string> materialIds,
        IReadOnlyDictionary<string, BedMaterialProperties2D> materials,
        IReadOnlyList<double> bedSolidVolumeCubicMetres,
        IReadOnlyList<double> bedPoreVolumeCubicMetres,
        IReadOnlyList<double> erodibleSolidVolumeCubicMetres,
        IReadOnlyList<double> suspendedSedimentMassKilograms)
    {
        TerrainRevision = terrainRevision ?? throw new ArgumentNullException(nameof(terrainRevision));
        ArgumentNullException.ThrowIfNull(materialIds);
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentNullException.ThrowIfNull(bedSolidVolumeCubicMetres);
        ArgumentNullException.ThrowIfNull(bedPoreVolumeCubicMetres);
        ArgumentNullException.ThrowIfNull(erodibleSolidVolumeCubicMetres);
        ArgumentNullException.ThrowIfNull(suspendedSedimentMassKilograms);

        var terrain = terrainRevision.Terrain;
        if (!string.Equals(terrain.LinearUnit, "m", StringComparison.Ordinal))
            throw new ArgumentException("Bed sediment inventory requires terrain coordinates and elevations in metres.", nameof(terrainRevision));

        _cellAreaSquareMetres = terrain.CellWidth * terrain.CellHeight;
        if (!double.IsFinite(_cellAreaSquareMetres) || _cellAreaSquareMetres <= 0d)
            throw new ArgumentException("Terrain cell area must be finite and positive in square metres.", nameof(terrainRevision));

        var count = checked(terrain.Width * terrain.Height);
        RequireCount(materialIds.Count, count, nameof(materialIds));
        _bedSolidVolumes = CopyNonNegative(bedSolidVolumeCubicMetres, count, nameof(bedSolidVolumeCubicMetres));
        _bedPoreVolumes = CopyNonNegative(bedPoreVolumeCubicMetres, count, nameof(bedPoreVolumeCubicMetres));
        _erodibleSolidVolumes = CopyNonNegative(erodibleSolidVolumeCubicMetres, count, nameof(erodibleSolidVolumeCubicMetres));
        _suspendedSedimentMasses = CopyNonNegative(suspendedSedimentMassKilograms, count, nameof(suspendedSedimentMassKilograms));

        var materialCopy = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal);
        foreach (var pair in materials)
        {
            if (string.IsNullOrWhiteSpace(pair.Key))
                throw new ArgumentException("Material dictionary keys must be non-empty.", nameof(materials));
            if (pair.Value is null)
                throw new ArgumentException("Material definitions cannot be null.", nameof(materials));
            if (!string.Equals(pair.Key, pair.Value.MaterialId, StringComparison.Ordinal))
                throw new ArgumentException("Each material dictionary key must match its definition's material identity.", nameof(materials));
            if (!materialCopy.TryAdd(pair.Key, pair.Value))
                throw new ArgumentException("Material identities must be unique.", nameof(materials));
        }

        _materialIds = new string[count];
        for (var i = 0; i < count; i++)
        {
            var materialId = materialIds[i];
            if (string.IsNullOrWhiteSpace(materialId) || !materialCopy.ContainsKey(materialId))
                throw new ArgumentException($"Cell {i} refers to an undefined material identity.", nameof(materialIds));
            if (_erodibleSolidVolumes[i] > _bedSolidVolumes[i])
                throw new ArgumentException($"Cell {i} erodible solid volume cannot exceed its total bed solid volume.", nameof(erodibleSolidVolumeCubicMetres));
            _materialIds[i] = materialId;
        }

        Materials = new ReadOnlyDictionary<string, BedMaterialProperties2D>(materialCopy);
        MaterialIds = Array.AsReadOnly(_materialIds);
        BedSolidVolumeCubicMetres = Array.AsReadOnly(_bedSolidVolumes);
        BedPoreVolumeCubicMetres = Array.AsReadOnly(_bedPoreVolumes);
        ErodibleSolidVolumeCubicMetres = Array.AsReadOnly(_erodibleSolidVolumes);
        SuspendedSedimentMassKilograms = Array.AsReadOnly(_suspendedSedimentMasses);
    }

    /// <summary>Gets the stable inventory schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact immutable terrain revision to which each cell is aligned.</summary>
    public GeologicalTerrainRevision2D TerrainRevision { get; }
    /// <summary>Gets the terrain revision identity.</summary>
    public string TerrainRevisionId => TerrainRevision.RevisionId;
    /// <summary>Gets grid width in cells.</summary>
    public int Width => TerrainRevision.Terrain.Width;
    /// <summary>Gets grid height in cells.</summary>
    public int Height => TerrainRevision.Terrain.Height;
    /// <summary>Gets horizontal cell area in square metres.</summary>
    public double CellAreaSquareMetres => _cellAreaSquareMetres;
    /// <summary>Gets the immutable material definitions referenced by cells.</summary>
    public IReadOnlyDictionary<string, BedMaterialProperties2D> Materials { get; }
    /// <summary>Gets row-major per-cell material identities; one material identity per cell in V1.</summary>
    public IReadOnlyList<string> MaterialIds { get; }
    /// <summary>Gets row-major bed solid volumes in cubic metres per cell.</summary>
    public IReadOnlyList<double> BedSolidVolumeCubicMetres { get; }
    /// <summary>Gets row-major bed pore volumes in cubic metres per cell.</summary>
    public IReadOnlyList<double> BedPoreVolumeCubicMetres { get; }
    /// <summary>Gets row-major erodible bed solid volumes in cubic metres per cell.</summary>
    public IReadOnlyList<double> ErodibleSolidVolumeCubicMetres { get; }
    /// <summary>Gets row-major suspended sediment masses in kilograms per cell.</summary>
    public IReadOnlyList<double> SuspendedSedimentMassKilograms { get; }

    private static void RequireCount(int actual, int expected, string parameterName)
    {
        if (actual != expected)
            throw new ArgumentException("Every inventory field must match terrain width × height.", parameterName);
    }

    private static double[] CopyNonNegative(IReadOnlyList<double> values, int count, string parameterName)
    {
        RequireCount(values.Count, count, parameterName);
        var copy = new double[count];
        for (var i = 0; i < count; i++)
        {
            var value = values[i];
            if (!double.IsFinite(value) || value < 0d)
                throw new ArgumentException("Inventory values must be finite and non-negative.", parameterName);
            copy[i] = value;
        }
        return copy;
    }
}
