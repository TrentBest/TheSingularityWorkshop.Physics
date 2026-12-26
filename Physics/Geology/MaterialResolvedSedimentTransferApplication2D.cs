namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Applies material-preserving sediment transfers to an immutable composed inventory.</summary>
/// <remarks>
/// All donor budgets are evaluated against the initial suspended state. Incoming internal or
/// boundary mass cannot be re-exported during the same interval. Bed state is preserved exactly;
/// only the material-resolved suspended inventory is replaced. This is a conservative accounting
/// application, not a hydraulic flux predictor or erosion/deposition solver.
/// </remarks>
public static class MaterialResolvedSedimentTransferApplication2D
{
    /// <summary>Validates and applies one interval of internal and boundary sediment transfers.</summary>
    public static MaterialResolvedSedimentInventory2D Apply(
        MaterialResolvedSedimentInventory2D initialInventory,
        double deltaTimeSeconds,
        IReadOnlyList<SedimentCellTransfer2D> cellTransfers,
        IReadOnlyList<SedimentBoundaryTransfer2D> boundaryTransfers)
    {
        ArgumentNullException.ThrowIfNull(initialInventory);
        ArgumentNullException.ThrowIfNull(cellTransfers);
        ArgumentNullException.ThrowIfNull(boundaryTransfers);
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds), "The transfer interval must be finite and positive.");

        var initial = initialInventory.SuspendedInventory;
        var count = checked(initial.Width * initial.Height);
        var masses = new Dictionary<(int Cell, string Material), double>();
        foreach (var fraction in initial.Fractions)
            masses.Add((fraction.CellIndex, fraction.MaterialId), fraction.MassKilograms);

        var donorOutflows = new Dictionary<(int Cell, string Material), double>();
        foreach (var transfer in cellTransfers)
        {
            ValidateCell(transfer.SourceCellIndex, count, nameof(cellTransfers));
            ValidateCell(transfer.DestinationCellIndex, count, nameof(cellTransfers));
            if (transfer.SourceCellIndex == transfer.DestinationCellIndex ||
                !AreAdjacent(transfer.SourceCellIndex, transfer.DestinationCellIndex, initial.Width))
                throw new ArgumentException("Internal transfers must connect distinct orthogonally adjacent cells.", nameof(cellTransfers));
            ValidateMaterial(transfer.MaterialId, initial, nameof(cellTransfers));
            ValidateMass(transfer.MassKilograms, nameof(cellTransfers));
            Add(donorOutflows, (transfer.SourceCellIndex, transfer.MaterialId), transfer.MassKilograms);
        }

        foreach (var transfer in boundaryTransfers)
        {
            ValidateCell(transfer.CellIndex, count, nameof(boundaryTransfers));
            if (!Enum.IsDefined(transfer.Direction))
                throw new ArgumentOutOfRangeException(nameof(boundaryTransfers), "Boundary transfer direction is unsupported.");
            ValidateMaterial(transfer.MaterialId, initial, nameof(boundaryTransfers));
            ValidateMass(transfer.MassKilograms, nameof(boundaryTransfers));
            if (transfer.Direction == SedimentBoundaryTransferDirection2D.Outflow)
                Add(donorOutflows, (transfer.CellIndex, transfer.MaterialId), transfer.MassKilograms);
        }

        // Debit every donor against the initial inventory before crediting any receiver.
        foreach (var pair in donorOutflows)
        {
            var available = masses.GetValueOrDefault(pair.Key);
            if (pair.Value > available)
                throw new ArgumentException(
                    $"Cell {pair.Key.Cell} cannot export {pair.Value} kg of '{pair.Key.Material}'; only {available} kg existed at interval start.",
                    nameof(cellTransfers));
            masses[pair.Key] = available - pair.Value;
        }

        foreach (var transfer in cellTransfers)
            Add(masses, (transfer.DestinationCellIndex, transfer.MaterialId), transfer.MassKilograms);

        foreach (var transfer in boundaryTransfers)
        {
            if (transfer.Direction == SedimentBoundaryTransferDirection2D.Inflow)
                Add(masses, (transfer.CellIndex, transfer.MaterialId), transfer.MassKilograms);
        }

        var fractions = masses
            .Where(pair => pair.Value > 0d)
            .OrderBy(pair => pair.Key.Cell)
            .ThenBy(pair => pair.Key.Material, StringComparer.Ordinal)
            .Select(pair => new SuspendedSedimentFraction2D(pair.Key.Cell, pair.Key.Material, pair.Value))
            .ToArray();

        var updatedSuspended = new SuspendedSedimentInventory2D(
            initial.TerrainRevision, initial.Materials, fractions);
        return new MaterialResolvedSedimentInventory2D(initialInventory.BedInventory, updatedSuspended);
    }

    private static void ValidateCell(int index, int count, string parameterName)
    {
        if (index < 0 || index >= count)
            throw new ArgumentOutOfRangeException(parameterName, $"Cell index {index} is outside the inventory grid.");
    }

    private static void ValidateMaterial(string? materialId, SuspendedSedimentInventory2D inventory, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(materialId) || !inventory.Materials.ContainsKey(materialId))
            throw new ArgumentException("Every transfer material must resolve in the suspended inventory definitions.", parameterName);
    }

    private static void ValidateMass(double mass, string parameterName)
    {
        if (!double.IsFinite(mass) || mass <= 0d)
            throw new ArgumentOutOfRangeException(parameterName, "Transfer mass must be finite and strictly positive.");
    }

    private static bool AreAdjacent(int first, int second, int width)
    {
        var dx = Math.Abs(first % width - second % width);
        var dy = Math.Abs(first / width - second / width);
        return dx + dy == 1;
    }

    private static void Add<TKey>(Dictionary<TKey, double> values, TKey key, double amount) where TKey : notnull
    {
        var next = values.GetValueOrDefault(key) + amount;
        if (!double.IsFinite(next))
            throw new ArithmeticException("Sediment transfer accumulation overflowed.");
        values[key] = next;
    }
}
