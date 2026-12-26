namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Identifies the direction of sediment exchange at a domain boundary.</summary>
public enum SedimentBoundaryTransferDirection2D
{
    /// <summary>Sediment enters the modeled domain from outside.</summary>
    Inflow = 0,
    /// <summary>Sediment leaves the modeled domain to the outside.</summary>
    Outflow = 1
}

/// <summary>One integrated sediment-mass transfer between two adjacent cells.</summary>
/// <param name="SourceCellIndex">Row-major donor cell index.</param>
/// <param name="DestinationCellIndex">Row-major receiving cell index.</param>
/// <param name="MaterialId">Identity of the transported sediment; never inferred from the receiver.</param>
/// <param name="MassKilograms">Positive integrated mass transferred during the interval, kg.</param>
public readonly record struct SedimentCellTransfer2D(
    int SourceCellIndex,
    int DestinationCellIndex,
    string MaterialId,
    double MassKilograms);

/// <summary>One integrated sediment-mass exchange between a boundary cell and the exterior.</summary>
/// <param name="CellIndex">Row-major cell touching the modeled boundary.</param>
/// <param name="Direction">Whether sediment enters or exits the domain.</param>
/// <param name="MaterialId">Identity of the transported sediment.</param>
/// <param name="MassKilograms">Positive integrated mass exchanged during the interval, kg.</param>
public readonly record struct SedimentBoundaryTransfer2D(
    int CellIndex,
    SedimentBoundaryTransferDirection2D Direction,
    string MaterialId,
    double MassKilograms);

/// <summary>
/// Immutable, inventory-bound ledger of conservative cell-to-cell sediment transfers and
/// explicit boundary exchange over one positive time interval.
/// </summary>
/// <remarks>
/// This is an accounting contract, not a flux predictor, transport stepper, or inventory mutator.
/// Internal transfers debit and credit equal mass exactly once. All donor outflows are jointly
/// limited by the donor cell's initial suspended mass. Material identity follows each transfer;
/// it is not silently changed to match a receiving cell. Boundary exchange is integrated mass
/// in kilograms, not a rate. A later application stage must define how differing material
/// identities are represented in the receiving inventory before these transfers can be applied.
/// </remarks>
public sealed class SedimentTransferLedger2D
{
    /// <summary>Stable schema identity for this transfer-ledger contract.</summary>
    public const string SchemaId = "physics.geology.sediment-transfer-ledger-2d.v1";

    private readonly SedimentCellTransfer2D[] _cellTransfers;
    private readonly SedimentBoundaryTransfer2D[] _boundaryTransfers;
    private readonly double[] _cellNetMassChanges;

    /// <summary>Creates and validates a complete immutable transfer ledger for one inventory interval.</summary>
    /// <param name="initialInventory">Exact inventory state from which donor budgets and material identities are read.</param>
    /// <param name="deltaTimeSeconds">Positive elapsed physical time represented by the ledger, seconds.</param>
    /// <param name="cellTransfers">Integrated internal transfers between adjacent cells.</param>
    /// <param name="boundaryTransfers">Integrated inflows and outflows at boundary cells.</param>
    public SedimentTransferLedger2D(
        BedSedimentInventory2D initialInventory,
        double deltaTimeSeconds,
        IReadOnlyList<SedimentCellTransfer2D> cellTransfers,
        IReadOnlyList<SedimentBoundaryTransfer2D> boundaryTransfers)
    {
        InitialInventory = initialInventory ?? throw new ArgumentNullException(nameof(initialInventory));
        ArgumentNullException.ThrowIfNull(cellTransfers);
        ArgumentNullException.ThrowIfNull(boundaryTransfers);
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds), "The ledger interval must be finite and positive.");

        DeltaTimeSeconds = deltaTimeSeconds;
        var cellCount = checked(initialInventory.Width * initialInventory.Height);
        _cellTransfers = new SedimentCellTransfer2D[cellTransfers.Count];
        _boundaryTransfers = new SedimentBoundaryTransfer2D[boundaryTransfers.Count];
        _cellNetMassChanges = new double[cellCount];
        var donorOutflows = new double[cellCount];
        var boundaryInput = 0d;
        var boundaryOutput = 0d;

        for (var i = 0; i < cellTransfers.Count; i++)
        {
            var transfer = cellTransfers[i];
            ValidateCellIndex(transfer.SourceCellIndex, cellCount, nameof(cellTransfers));
            ValidateCellIndex(transfer.DestinationCellIndex, cellCount, nameof(cellTransfers));
            if (transfer.SourceCellIndex == transfer.DestinationCellIndex ||
                !AreOrthogonallyAdjacent(transfer.SourceCellIndex, transfer.DestinationCellIndex, initialInventory.Width))
                throw new ArgumentException($"Internal transfer {i} must connect two distinct orthogonally adjacent cells.", nameof(cellTransfers));
            ValidateMaterial(transfer.MaterialId, initialInventory, transfer.SourceCellIndex, nameof(cellTransfers));
            ValidatePositiveMass(transfer.MassKilograms, nameof(cellTransfers));

            _cellTransfers[i] = transfer;
            AddFinite(ref donorOutflows[transfer.SourceCellIndex], transfer.MassKilograms, "Donor outflow overflowed.");
            AddFinite(ref _cellNetMassChanges[transfer.SourceCellIndex], -transfer.MassKilograms, "Cell mass-change accumulation overflowed.");
            AddFinite(ref _cellNetMassChanges[transfer.DestinationCellIndex], transfer.MassKilograms, "Cell mass-change accumulation overflowed.");
        }

        for (var i = 0; i < boundaryTransfers.Count; i++)
        {
            var transfer = boundaryTransfers[i];
            ValidateCellIndex(transfer.CellIndex, cellCount, nameof(boundaryTransfers));
            if (!Enum.IsDefined(transfer.Direction))
                throw new ArgumentOutOfRangeException(nameof(boundaryTransfers), $"Boundary transfer {i} has an unsupported direction.");
            ValidateMaterial(transfer.MaterialId, initialInventory, transfer.CellIndex, nameof(boundaryTransfers));
            ValidatePositiveMass(transfer.MassKilograms, nameof(boundaryTransfers));

            _boundaryTransfers[i] = transfer;
            if (transfer.Direction == SedimentBoundaryTransferDirection2D.Inflow)
            {
                AddFinite(ref boundaryInput, transfer.MassKilograms, "Total boundary input overflowed.");
                AddFinite(ref _cellNetMassChanges[transfer.CellIndex], transfer.MassKilograms, "Cell mass-change accumulation overflowed.");
            }
            else
            {
                AddFinite(ref boundaryOutput, transfer.MassKilograms, "Total boundary output overflowed.");
                AddFinite(ref donorOutflows[transfer.CellIndex], transfer.MassKilograms, "Donor outflow overflowed.");
                AddFinite(ref _cellNetMassChanges[transfer.CellIndex], -transfer.MassKilograms, "Cell mass-change accumulation overflowed.");
            }
        }

        for (var i = 0; i < cellCount; i++)
        {
            if (donorOutflows[i] > initialInventory.SuspendedSedimentMassKilograms[i])
                throw new ArgumentException(
                    $"Cell {i} outgoing internal and boundary transfers ({donorOutflows[i]} kg) exceed its initial suspended sediment ({initialInventory.SuspendedSedimentMassKilograms[i]} kg).",
                    nameof(cellTransfers));
        }

        BoundaryInputKilograms = boundaryInput;
        BoundaryOutputKilograms = boundaryOutput;
        CellTransfers = Array.AsReadOnly(_cellTransfers);
        BoundaryTransfers = Array.AsReadOnly(_boundaryTransfers);
        CellNetMassChangeKilograms = Array.AsReadOnly(_cellNetMassChanges);
    }

    /// <summary>Gets the stable schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact immutable inventory used for material identity and donor budgets.</summary>
    public BedSedimentInventory2D InitialInventory { get; }
    /// <summary>Gets elapsed physical time represented by this ledger, seconds.</summary>
    public double DeltaTimeSeconds { get; }
    /// <summary>Gets the immutable row-major list of internal adjacent-cell transfers.</summary>
    public IReadOnlyList<SedimentCellTransfer2D> CellTransfers { get; }
    /// <summary>Gets the immutable list of explicit boundary transfers.</summary>
    public IReadOnlyList<SedimentBoundaryTransfer2D> BoundaryTransfers { get; }
    /// <summary>Gets total integrated sediment mass entering the domain, kg.</summary>
    public double BoundaryInputKilograms { get; }
    /// <summary>Gets total integrated sediment mass leaving the domain, kg.</summary>
    public double BoundaryOutputKilograms { get; }
    /// <summary>Gets per-cell net suspended-mass change implied by the ledger, row-major kg.</summary>
    public IReadOnlyList<double> CellNetMassChangeKilograms { get; }

    private static void ValidateCellIndex(int index, int count, string parameterName)
    {
        if (index < 0 || index >= count)
            throw new ArgumentOutOfRangeException(parameterName, $"Cell index {index} is outside the row-major inventory.");
    }

    private static void ValidateMaterial(string? materialId, BedSedimentInventory2D inventory, int sourceCellIndex, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(materialId) || !inventory.Materials.ContainsKey(materialId))
            throw new ArgumentException("Every transfer must retain a defined material identity.", parameterName);
        if (!string.Equals(materialId, inventory.MaterialIds[sourceCellIndex], StringComparison.Ordinal))
            throw new ArgumentException($"Transfer material '{materialId}' does not match donor cell {sourceCellIndex}'s material identity.", parameterName);
    }

    private static void ValidatePositiveMass(double massKilograms, string parameterName)
    {
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(parameterName, "Transfer masses must be finite and strictly positive.");
    }

    private static bool AreOrthogonallyAdjacent(int first, int second, int width)
    {
        var firstX = first % width;
        var firstY = first / width;
        var secondX = second % width;
        var secondY = second / width;
        return Math.Abs(firstX - secondX) + Math.Abs(firstY - secondY) == 1;
    }

    private static void AddFinite(ref double target, double value, string message)
    {
        var next = target + value;
        if (!double.IsFinite(next))
            throw new ArithmeticException(message);
        target = next;
    }
}
