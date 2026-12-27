using System.Collections.ObjectModel;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>One material-resolved mass transferred from suspension to the settled bed-surface store.</summary>
/// <param name="CellIndex">Row-major terrain cell index.</param>
/// <param name="MaterialId">Physical material identity retained during settling.</param>
/// <param name="MassKilograms">Integrated settled mass in kilograms.</param>
public readonly record struct SettledSedimentFraction2D(int CellIndex, string MaterialId, double MassKilograms);

/// <summary>Immutable material-resolved sediment mass accumulated at the bed surface.</summary>
/// <remarks>
/// This is a separate surface-deposit inventory, not a mutation of the substrate bed inventory.
/// It retains material identity and integrated mass only. It does not assign deposit thickness,
/// pore volume, stratigraphic order, or terrain elevation.
/// </remarks>
public sealed class SettledSedimentInventory2D
{
    /// <summary>Stable schema identity for the settled surface-sediment inventory.</summary>
    public const string SchemaId = "physics.geology.settled-sediment-inventory-2d.v1";

    private readonly IReadOnlyDictionary<(int CellIndex, string MaterialId), double> _massByCellAndMaterial;

    /// <summary>Creates an immutable settled inventory bound to an exact terrain revision.</summary>
    public SettledSedimentInventory2D(
        GeologicalTerrainRevision2D terrainRevision,
        IReadOnlyDictionary<string, BedMaterialProperties2D> materials,
        IReadOnlyList<SettledSedimentFraction2D> fractions)
    {
        TerrainRevision = terrainRevision ?? throw new ArgumentNullException(nameof(terrainRevision));
        ArgumentNullException.ThrowIfNull(materials);
        ArgumentNullException.ThrowIfNull(fractions);

        if (!string.Equals(terrainRevision.Terrain.LinearUnit, "m", StringComparison.Ordinal))
            throw new ArgumentException("Settled sediment requires a metre-based terrain revision.", nameof(terrainRevision));

        var materialCopy = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal);
        foreach (var pair in materials)
        {
            if (string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null ||
                !string.Equals(pair.Key, pair.Value.MaterialId, StringComparison.Ordinal) ||
                !materialCopy.TryAdd(pair.Key, pair.Value))
                throw new ArgumentException("Material definitions must have unique, non-empty keys matching their identities.", nameof(materials));
        }

        var count = checked(terrainRevision.Terrain.Width * terrainRevision.Terrain.Height);
        var masses = new Dictionary<(int CellIndex, string MaterialId), double>();
        foreach (var fraction in fractions)
        {
            if (fraction.CellIndex < 0 || fraction.CellIndex >= count)
                throw new ArgumentOutOfRangeException(nameof(fractions), "A settled fraction references a cell outside the terrain grid.");
            if (string.IsNullOrWhiteSpace(fraction.MaterialId) || !materialCopy.ContainsKey(fraction.MaterialId))
                throw new ArgumentException("Every settled fraction must reference a defined material.", nameof(fractions));
            if (!double.IsFinite(fraction.MassKilograms) || fraction.MassKilograms <= 0d)
                throw new ArgumentOutOfRangeException(nameof(fractions), "Settled fraction masses must be finite and strictly positive.");
            if (!masses.TryAdd((fraction.CellIndex, fraction.MaterialId), fraction.MassKilograms))
                throw new ArgumentException("A cell/material pair may occur only once.", nameof(fractions));
        }

        Materials = new ReadOnlyDictionary<string, BedMaterialProperties2D>(materialCopy);
        Fractions = Array.AsReadOnly(masses
            .OrderBy(pair => pair.Key.CellIndex)
            .ThenBy(pair => pair.Key.MaterialId, StringComparer.Ordinal)
            .Select(pair => new SettledSedimentFraction2D(pair.Key.CellIndex, pair.Key.MaterialId, pair.Value))
            .ToArray());
        _massByCellAndMaterial = new ReadOnlyDictionary<(int CellIndex, string MaterialId), double>(masses);
    }

    /// <summary>Gets the stable inventory schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact immutable terrain revision defining the grid.</summary>
    public GeologicalTerrainRevision2D TerrainRevision { get; }
    /// <summary>Gets the number of cells along X.</summary>
    public int Width => TerrainRevision.Terrain.Width;
    /// <summary>Gets the number of cells along Y.</summary>
    public int Height => TerrainRevision.Terrain.Height;
    /// <summary>Gets the immutable material definitions referenced by settled fractions.</summary>
    public IReadOnlyDictionary<string, BedMaterialProperties2D> Materials { get; }
    /// <summary>Gets immutable sparse per-cell, per-material settled masses in kilograms.</summary>
    public IReadOnlyList<SettledSedimentFraction2D> Fractions { get; }

    /// <summary>Gets settled mass for a cell/material pair, or zero when the pair is absent.</summary>
    public double GetMassKilograms(int cellIndex, string materialId)
    {
        if (cellIndex < 0 || cellIndex >= checked(Width * Height))
            throw new ArgumentOutOfRangeException(nameof(cellIndex));
        if (string.IsNullOrWhiteSpace(materialId) || !Materials.ContainsKey(materialId))
            throw new ArgumentException("Material identity must resolve in this inventory.", nameof(materialId));
        return _massByCellAndMaterial.TryGetValue((cellIndex, materialId), out var mass) ? mass : 0d;
    }
}

/// <summary>One immutable result from the evidence-backed suspended-sediment settling step.</summary>
public sealed class MaterialResolvedSedimentSettlingResult2D
{
    internal MaterialResolvedSedimentSettlingResult2D(
        MaterialResolvedSedimentInventory2D updatedInventory,
        SettledSedimentInventory2D updatedSettledInventory,
        BathymetricShallowWaterSnapshot2D waterSnapshot,
        double deltaTimeSeconds,
        IReadOnlyList<SettledSedimentFraction2D> transfers)
    {
        UpdatedInventory = updatedInventory;
        UpdatedSettledInventory = updatedSettledInventory;
        WaterSnapshot = waterSnapshot;
        DeltaTimeSeconds = deltaTimeSeconds;
        Transfers = Array.AsReadOnly(transfers.ToArray());
    }

    /// <summary>Gets the updated bed-plus-suspended inventory.</summary>
    public MaterialResolvedSedimentInventory2D UpdatedInventory { get; }
    /// <summary>Gets the updated material-resolved surface-deposit inventory.</summary>
    public SettledSedimentInventory2D UpdatedSettledInventory { get; }
    /// <summary>Gets the exact immutable water observation used by the calculation.</summary>
    public BathymetricShallowWaterSnapshot2D WaterSnapshot { get; }
    /// <summary>Gets the represented physical interval in seconds.</summary>
    public double DeltaTimeSeconds { get; }
    /// <summary>Gets the immutable per-cell, per-material integrated settling transfers in kilograms.</summary>
    public IReadOnlyList<SettledSedimentFraction2D> Transfers { get; }
}

/// <summary>Calculates conservative vertical settling from suspension into a material-resolved bed-surface store.</summary>
/// <remarks>
/// V1 assumes a vertically well-mixed suspended concentration in each water column and constant
/// depth and settling velocity over the interval. The settling flux is therefore w_s C, giving
/// a settled fraction min(1, w_s Δt / h). This is an explicit column closure, not a turbulence,
/// flocculation, hindered-settling, or particle trajectory model.
/// </remarks>
public static class MaterialResolvedSedimentSettling2D
{
    /// <summary>Stable identity of this settling model.</summary>
    public const string ModelIdentity = "physics.geology.material-resolved-sediment-settling-2d";
    /// <summary>Version of this settling model contract.</summary>
    public const string ModelVersion = "1.0.0";
    /// <summary>Stable identity of the well-mixed-column settling algorithm.</summary>
    public const string AlgorithmIdentity = "well-mixed-column-kinematic-settling";

    /// <summary>Advances one settling interval without mutating the input inventories or terrain.</summary>
    public static MaterialResolvedSedimentSettlingResult2D Advance(
        MaterialResolvedSedimentInventory2D initialInventory,
        SettledSedimentInventory2D initialSettledInventory,
        TerrainHydrodynamicsGridAlignment2D alignment,
        double deltaTimeSeconds)
    {
        ArgumentNullException.ThrowIfNull(initialInventory);
        ArgumentNullException.ThrowIfNull(initialSettledInventory);
        ArgumentNullException.ThrowIfNull(alignment);
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds), "The settling interval must be finite and positive.");

        var terrain = initialInventory.TerrainRevision;
        var suspended = initialInventory.SuspendedInventory;
        var water = alignment.WaterSnapshot;
        if (!ReferenceEquals(terrain, alignment.TerrainRevision) ||
            !ReferenceEquals(terrain, initialSettledInventory.TerrainRevision))
            throw new ArgumentException("Bed, suspended, settled, and alignment state must reference the exact same terrain revision.", nameof(alignment));
        if (suspended.Width != water.Width || suspended.Height != water.Height ||
            initialSettledInventory.Width != water.Width || initialSettledInventory.Height != water.Height)
            throw new ArgumentException("Suspended, settled, and water grids must have identical dimensions.", nameof(alignment));

        foreach (var pair in suspended.Materials)
        {
            if (!initialSettledInventory.Materials.TryGetValue(pair.Key, out var settledMaterial) ||
                !ReferenceEquals(pair.Value, settledMaterial))
                throw new ArgumentException("Settled and suspended inventories must share the exact immutable material definitions.", nameof(initialSettledInventory));
        }
        foreach (var pair in initialSettledInventory.Materials)
        {
            if (!suspended.Materials.TryGetValue(pair.Key, out var suspendedMaterial) ||
                !ReferenceEquals(pair.Value, suspendedMaterial))
                throw new ArgumentException("Settled and suspended inventories must share the same material-definition set.", nameof(initialSettledInventory));
        }

        var depths = water.DepthMeters;
        for (var cell = 0; cell < depths.Count; cell++)
        {
            if (!double.IsFinite(depths[cell]) || depths[cell] < 0d)
                throw new ArgumentException($"Water depth at cell {cell} must be finite and non-negative.", nameof(alignment));
        }

        var suspendedMasses = suspended.Fractions.ToDictionary(
            fraction => (fraction.CellIndex, fraction.MaterialId),
            fraction => fraction.MassKilograms);
        var settledMasses = initialSettledInventory.Fractions.ToDictionary(
            fraction => (fraction.CellIndex, fraction.MaterialId),
            fraction => fraction.MassKilograms);
        var transfers = new List<SettledSedimentFraction2D>();

        foreach (var fraction in suspended.Fractions)
        {
            var depth = depths[fraction.CellIndex];
            if (depth <= 0d)
                throw new ArgumentException($"Cell {fraction.CellIndex} contains suspended sediment without a positive water depth.", nameof(initialInventory));

            var material = suspended.Materials[fraction.MaterialId];
            if (material.SettlingVelocity is not { } settlingVelocity)
                throw new InvalidOperationException($"Material '{fraction.MaterialId}' has no evidence-backed settling velocity.");

            var velocity = settlingVelocity.Value;
            if (velocity == 0d)
                continue;

            // Compare against depth / time first so a very large settling distance safely means full capture.
            var depthPerSecond = depth / deltaTimeSeconds;
            var fractionSettled = velocity >= depthPerSecond
                ? 1d
                : velocity / depthPerSecond;
            if (fractionSettled <= 0d)
                continue;

            var settledMass = fraction.MassKilograms * fractionSettled;
            if (!double.IsFinite(settledMass) || settledMass < 0d || settledMass > fraction.MassKilograms)
                throw new ArithmeticException("Settling calculation produced an invalid transferred mass.");
            if (settledMass == 0d)
                continue;

            suspendedMasses[(fraction.CellIndex, fraction.MaterialId)] = fraction.MassKilograms - settledMass;
            var key = (fraction.CellIndex, fraction.MaterialId);
            var nextSettled = settledMasses.GetValueOrDefault(key) + settledMass;
            if (!double.IsFinite(nextSettled))
                throw new ArithmeticException("Settled sediment accumulation overflowed.");
            settledMasses[key] = nextSettled;
            transfers.Add(new SettledSedimentFraction2D(fraction.CellIndex, fraction.MaterialId, settledMass));
        }

        var updatedSuspended = new SuspendedSedimentInventory2D(
            terrain,
            suspended.Materials,
            suspendedMasses
                .Where(pair => pair.Value > 0d)
                .OrderBy(pair => pair.Key.CellIndex)
                .ThenBy(pair => pair.Key.MaterialId, StringComparer.Ordinal)
                .Select(pair => new SuspendedSedimentFraction2D(pair.Key.CellIndex, pair.Key.MaterialId, pair.Value))
                .ToArray());
        var updatedSettled = new SettledSedimentInventory2D(
            terrain,
            suspended.Materials,
            settledMasses
                .Where(pair => pair.Value > 0d)
                .OrderBy(pair => pair.Key.CellIndex)
                .ThenBy(pair => pair.Key.MaterialId, StringComparer.Ordinal)
                .Select(pair => new SettledSedimentFraction2D(pair.Key.CellIndex, pair.Key.MaterialId, pair.Value))
                .ToArray());
        var updatedInventory = new MaterialResolvedSedimentInventory2D(initialInventory.BedInventory, updatedSuspended);

        return new MaterialResolvedSedimentSettlingResult2D(
            updatedInventory, updatedSettled, water, deltaTimeSeconds, transfers);
    }
}
