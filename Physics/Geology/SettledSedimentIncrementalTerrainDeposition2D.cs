namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// Immutable record of settled material mass already represented by terrain geometry.
/// </summary>
/// <remarks>
/// This cursor prevents cumulative settled inventories from being added to terrain more than once.
/// It is a mass watermark, not a stratigraphic substrate model. It must be advanced only after the
/// matching terrain candidate has been committed. All quantities remain material-resolved.
/// </remarks>
public sealed class SettledSedimentDepositionLedger2D
{
    private readonly IReadOnlyDictionary<(int CellIndex, string MaterialId), double> _massByCellAndMaterial;

    private SettledSedimentDepositionLedger2D(
        GeologicalTerrainRevision2D terrainRevision,
        IReadOnlyDictionary<string, BedMaterialProperties2D> materials,
        IReadOnlyList<SettledSedimentFraction2D> fractions)
    {
        TerrainRevision = terrainRevision;
        Materials = new System.Collections.ObjectModel.ReadOnlyDictionary<string, BedMaterialProperties2D>(
            materials.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal));
        var masses = new Dictionary<(int CellIndex, string MaterialId), double>();
        var cellCount = checked(terrainRevision.Terrain.Width * terrainRevision.Terrain.Height);
        foreach (var fraction in fractions)
        {
            if (fraction.CellIndex < 0 || fraction.CellIndex >= cellCount ||
                string.IsNullOrWhiteSpace(fraction.MaterialId) || !Materials.ContainsKey(fraction.MaterialId) ||
                !double.IsFinite(fraction.MassKilograms) || fraction.MassKilograms <= 0d ||
                !masses.TryAdd((fraction.CellIndex, fraction.MaterialId), fraction.MassKilograms))
                throw new ArgumentException("Deposition-ledger fractions must be unique, positive, finite, and reference a valid cell/material.", nameof(fractions));
        }

        Fractions = Array.AsReadOnly(masses
            .OrderBy(pair => pair.Key.CellIndex)
            .ThenBy(pair => pair.Key.MaterialId, StringComparer.Ordinal)
            .Select(pair => new SettledSedimentFraction2D(pair.Key.CellIndex, pair.Key.MaterialId, pair.Value))
            .ToArray());
        _massByCellAndMaterial = new System.Collections.ObjectModel.ReadOnlyDictionary<(int CellIndex, string MaterialId), double>(masses);
    }

    /// <summary>Gets the exact terrain revision whose geometry includes these deposited masses.</summary>
    public GeologicalTerrainRevision2D TerrainRevision { get; }

    /// <summary>Gets immutable material definitions used by the deposition history.</summary>
    public IReadOnlyDictionary<string, BedMaterialProperties2D> Materials { get; }

    /// <summary>Gets cumulative per-cell/per-material mass already projected into terrain geometry.</summary>
    public IReadOnlyList<SettledSedimentFraction2D> Fractions { get; }

    /// <summary>Creates a zero baseline: none of the current settled inventory has yet been deposited.</summary>
    public static SettledSedimentDepositionLedger2D CreateEmpty(
        GeologicalTerrainRevision2D terrainRevision,
        IReadOnlyDictionary<string, BedMaterialProperties2D> materials)
    {
        ArgumentNullException.ThrowIfNull(terrainRevision);
        ArgumentNullException.ThrowIfNull(materials);
        return new SettledSedimentDepositionLedger2D(terrainRevision, materials, Array.Empty<SettledSedimentFraction2D>());
    }

    /// <summary>Creates a baseline for a state whose complete settled inventory is already represented in terrain.</summary>
    public static SettledSedimentDepositionLedger2D CreateBaseline(SettledSedimentInventory2D settledInventory)
    {
        ArgumentNullException.ThrowIfNull(settledInventory);
        return new SettledSedimentDepositionLedger2D(
            settledInventory.TerrainRevision, settledInventory.Materials, settledInventory.Fractions);
    }

    /// <summary>Gets already-deposited mass for a cell/material pair, or zero.</summary>
    public double GetMassKilograms(int cellIndex, string materialId)
    {
        if (cellIndex < 0 || cellIndex >= checked(TerrainRevision.Terrain.Width * TerrainRevision.Terrain.Height))
            throw new ArgumentOutOfRangeException(nameof(cellIndex));
        if (string.IsNullOrWhiteSpace(materialId) || !Materials.ContainsKey(materialId))
            throw new ArgumentException("Material identity must resolve in this ledger.", nameof(materialId));
        return _massByCellAndMaterial.TryGetValue((cellIndex, materialId), out var mass) ? mass : 0d;
    }

    internal static SettledSedimentDepositionLedger2D FromCommittedInventory(
        SettledSedimentInventory2D inventory,
        GeologicalTerrainRevision2D committedRevision) =>
        new(committedRevision, inventory.Materials, inventory.Fractions);
}

/// <summary>Candidate terrain deposition for only the settled mass not yet represented in terrain.</summary>
public sealed class SettledSedimentIncrementalDepositionResult2D
{
    internal SettledSedimentIncrementalDepositionResult2D(
        SettledSedimentTerrainDepositionResult2D deposition,
        SettledSedimentInventory2D cumulativeInventory,
        double newlyDepositedMassKilograms)
    {
        Deposition = deposition;
        CumulativeInventory = cumulativeInventory;
        NewlyDepositedMassKilograms = newlyDepositedMassKilograms;
    }

    /// <summary>Gets the candidate and geometry calculated from only the new mass.</summary>
    public SettledSedimentTerrainDepositionResult2D Deposition { get; }

    /// <summary>Gets the cumulative settled inventory that must remain the mass ledger after commit.</summary>
    public SettledSedimentInventory2D CumulativeInventory { get; }

    /// <summary>Gets the mass newly projected into terrain by this candidate, kg.</summary>
    public double NewlyDepositedMassKilograms { get; }

    /// <summary>
    /// Advances the deposition watermark after the exact candidate has been committed.
    /// Calling this before commit or with another geological event is rejected.
    /// </summary>
    public SettledSedimentDepositionLedger2D CreateCommittedLedger(GeologicalTerrainRevision2D committedRevision)
    {
        ArgumentNullException.ThrowIfNull(committedRevision);
        var candidate = Deposition.Candidate;
        if (!string.Equals(committedRevision.ParentRevisionId, candidate.SourceRevision.RevisionId, StringComparison.Ordinal) ||
            !string.Equals(committedRevision.RevisionId, candidate.ResultRevisionId, StringComparison.Ordinal) ||
            !ReferenceEquals(committedRevision.Terrain, candidate.Terrain) ||
            !ReferenceEquals(committedRevision.AppliedEvent, candidate.GeologicalEvent) ||
            !string.Equals(committedRevision.AppliedEvent?.EventTypeId, SettledSedimentTerrainDeposition2D.EventTypeIdentity, StringComparison.Ordinal) ||
            !string.Equals(committedRevision.AppliedEvent?.SourceRevisionId, candidate.SourceRevision.RevisionId, StringComparison.Ordinal) ||
            !string.Equals(committedRevision.AppliedEvent?.ResultRevisionId, candidate.ResultRevisionId, StringComparison.Ordinal))
            throw new ArgumentException("The watermark can advance only to the exact committed revision produced by this deposition candidate.", nameof(committedRevision));

        return SettledSedimentDepositionLedger2D.FromCommittedInventory(CumulativeInventory, committedRevision);
    }
}

/// <summary>
/// Builds incremental settled-sediment terrain candidates using an explicit already-deposited mass watermark.
/// </summary>
public static class SettledSedimentIncrementalTerrainDeposition2D
{
    /// <summary>Creates a candidate that adds only the positive per-cell/per-material mass delta.</summary>
    public static SettledSedimentIncrementalDepositionResult2D CreateCandidate(
        SettledSedimentInventory2D cumulativeInventory,
        SettledSedimentDepositionLedger2D depositionLedger,
        string resultRevisionId,
        string eventId,
        GeologicalTimeInterval time)
    {
        ArgumentNullException.ThrowIfNull(cumulativeInventory);
        ArgumentNullException.ThrowIfNull(depositionLedger);
        if (!ReferenceEquals(cumulativeInventory.TerrainRevision, depositionLedger.TerrainRevision))
            throw new ArgumentException("The cumulative settled inventory and deposition ledger must reference the exact same terrain revision.", nameof(depositionLedger));

        if (cumulativeInventory.Materials.Count != depositionLedger.Materials.Count ||
            cumulativeInventory.Materials.Any(pair =>
                !depositionLedger.Materials.TryGetValue(pair.Key, out var definition) ||
                !ReferenceEquals(pair.Value, definition)))
            throw new ArgumentException("The cumulative inventory and deposition ledger must retain the exact same immutable material definitions.", nameof(depositionLedger));

        var current = cumulativeInventory.Fractions.ToDictionary(
            fraction => (fraction.CellIndex, fraction.MaterialId), fraction => fraction.MassKilograms);
        var previous = depositionLedger.Fractions.ToDictionary(
            fraction => (fraction.CellIndex, fraction.MaterialId), fraction => fraction.MassKilograms);

        foreach (var pair in previous)
        {
            if (!current.TryGetValue(pair.Key, out var mass) || mass < pair.Value)
                throw new InvalidOperationException(
                    $"Settled mass for cell {pair.Key.CellIndex}, material '{pair.Key.MaterialId}' decreased below the already-deposited watermark.");
        }

        var deltaFractions = new List<SettledSedimentFraction2D>();
        var newlyDepositedMass = 0d;
        foreach (var pair in current.OrderBy(pair => pair.Key.CellIndex).ThenBy(pair => pair.Key.MaterialId, StringComparer.Ordinal))
        {
            var delta = pair.Value - previous.GetValueOrDefault(pair.Key);
            if (delta <= 0d)
                continue;
            if (!double.IsFinite(delta))
                throw new ArithmeticException("Incremental settled-sediment mass overflowed.");
            newlyDepositedMass += delta;
            if (!double.IsFinite(newlyDepositedMass))
                throw new ArithmeticException("Incremental settled-sediment total mass overflowed.");
            deltaFractions.Add(new SettledSedimentFraction2D(pair.Key.CellIndex, pair.Key.MaterialId, delta));
        }

        if (deltaFractions.Count == 0)
            throw new InvalidOperationException("No new settled sediment is available; refusing to create a duplicate terrain-deposition revision.");

        var deltaInventory = new SettledSedimentInventory2D(
            cumulativeInventory.TerrainRevision, cumulativeInventory.Materials, deltaFractions);
        var deposition = SettledSedimentTerrainDeposition2D.CreateCandidate(
            deltaInventory, resultRevisionId, eventId, time);

        return new SettledSedimentIncrementalDepositionResult2D(
            deposition, cumulativeInventory, newlyDepositedMass);
    }
}
