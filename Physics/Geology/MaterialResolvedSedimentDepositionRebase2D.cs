namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// Rebinds the immutable sediment inventories after a committed settled-sediment terrain deposition.
/// </summary>
/// <remarks>
/// This operation preserves bed solid/pore/erodible quantities, suspended material fractions, and
/// settled surface fractions exactly while moving their spatial identity to the exact committed
/// deposition revision. Settled mass remains in its separate surface-layer inventory; it is not
/// copied into substrate bed volume, so whole-state mass audits do not double-count it.
/// </remarks>
public sealed class MaterialResolvedSedimentDepositionRebaseResult2D
{
    internal MaterialResolvedSedimentDepositionRebaseResult2D(
        MaterialResolvedSedimentInventory2D inventory,
        SettledSedimentInventory2D settledInventory)
    {
        Inventory = inventory;
        SettledInventory = settledInventory;
    }

    /// <summary>Gets the bed-plus-suspended inventory bound to the committed deposition revision.</summary>
    public MaterialResolvedSedimentInventory2D Inventory { get; }

    /// <summary>Gets the separate settled surface-layer inventory bound to the committed deposition revision.</summary>
    public SettledSedimentInventory2D SettledInventory { get; }

    /// <summary>Gets the exact committed terrain revision shared by both inventories.</summary>
    public GeologicalTerrainRevision2D TerrainRevision => Inventory.TerrainRevision;
}

/// <summary>Rebinds material-resolved sediment state to the exact revision produced by terrain deposition.</summary>
public static class MaterialResolvedSedimentDepositionRebase2D
{
    /// <summary>Stable identity of the deposition-state rebase contract.</summary>
    public const string SchemaId = "physics.geology.material-resolved-sediment-deposition-rebase-2d.v1";

    /// <summary>
    /// Creates new immutable inventories on a committed deposition revision without changing any mass or volume.
    /// </summary>
    /// <param name="sourceInventory">Bed and suspended state on the deposition candidate's source revision.</param>
    /// <param name="sourceSettledInventory">Settled surface state on the same source revision.</param>
    /// <param name="committedRevision">Exact committed result of the settled-sediment terrain deposition candidate.</param>
    public static MaterialResolvedSedimentDepositionRebaseResult2D Rebind(
        MaterialResolvedSedimentInventory2D sourceInventory,
        SettledSedimentInventory2D sourceSettledInventory,
        GeologicalTerrainRevision2D committedRevision)
    {
        ArgumentNullException.ThrowIfNull(sourceInventory);
        ArgumentNullException.ThrowIfNull(sourceSettledInventory);
        ArgumentNullException.ThrowIfNull(committedRevision);

        var sourceRevision = sourceInventory.TerrainRevision;
        if (!ReferenceEquals(sourceRevision, sourceSettledInventory.TerrainRevision))
            throw new ArgumentException("Bed, suspended, and settled state must share the exact source terrain revision.", nameof(sourceSettledInventory));
        if (!string.Equals(committedRevision.ParentRevisionId, sourceRevision.RevisionId, StringComparison.Ordinal) ||
            !string.Equals(committedRevision.GeologicalEvent.EventTypeId, SettledSedimentTerrainDeposition2D.EventTypeIdentity, StringComparison.Ordinal) ||
            !string.Equals(committedRevision.GeologicalEvent.SourceRevisionId, sourceRevision.RevisionId, StringComparison.Ordinal) ||
            !string.Equals(committedRevision.GeologicalEvent.ResultRevisionId, committedRevision.RevisionId, StringComparison.Ordinal))
            throw new ArgumentException("The target revision must be the committed child produced by settled-sediment terrain deposition from the exact source revision.", nameof(committedRevision));

        EnsureSameGrid(sourceRevision.Terrain, committedRevision.Terrain);

        var sourceBed = sourceInventory.BedInventory;
        var bed = new BedSedimentInventory2D(
            committedRevision,
            sourceBed.MaterialIds,
            sourceBed.Materials,
            sourceBed.BedSolidVolumeCubicMetres,
            sourceBed.BedPoreVolumeCubicMetres,
            sourceBed.ErodibleSolidVolumeCubicMetres,
            sourceBed.SuspendedSedimentMassKilograms);

        var sourceSuspended = sourceInventory.SuspendedInventory;
        var suspended = new SuspendedSedimentInventory2D(
            committedRevision,
            sourceSuspended.Materials,
            sourceSuspended.Fractions);

        var settled = new SettledSedimentInventory2D(
            committedRevision,
            sourceSettledInventory.Materials,
            sourceSettledInventory.Fractions);

        return new MaterialResolvedSedimentDepositionRebaseResult2D(
            new MaterialResolvedSedimentInventory2D(bed, suspended),
            settled);
    }

    private static void EnsureSameGrid(TerrainHeightField2D source, TerrainHeightField2D target)
    {
        if (source.Width != target.Width || source.Height != target.Height ||
            source.CellWidth != target.CellWidth || source.CellHeight != target.CellHeight ||
            source.OriginX != target.OriginX || source.OriginY != target.OriginY ||
            !string.Equals(source.CoordinateFrameId, target.CoordinateFrameId, StringComparison.Ordinal) ||
            !string.Equals(source.VerticalDatum, target.VerticalDatum, StringComparison.Ordinal) ||
            !string.Equals(source.LinearUnit, target.LinearUnit, StringComparison.Ordinal) ||
            !string.Equals(source.PositiveVerticalDirection, target.PositiveVerticalDirection, StringComparison.Ordinal))
            throw new ArgumentException("The committed deposition revision must preserve the source sediment grid geometry and spatial conventions.", nameof(target));
    }
}
