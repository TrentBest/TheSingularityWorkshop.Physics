namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// Immutable composition of bed state and material-resolved suspended sediment for one terrain revision.
/// </summary>
/// <remarks>
/// The legacy <see cref="BedSedimentInventory2D"/> contains an aggregate suspended-mass field.
/// This composition requires that field to be exactly zero so suspended mass is represented only
/// by <see cref="SuspendedSedimentInventory2D"/> and cannot be counted twice. Bed and suspended
/// components must reference the exact same immutable terrain revision. This type composes state;
/// it does not apply transfers, alter the bed, or advance a sediment model.
/// </remarks>
public sealed class MaterialResolvedSedimentInventory2D
{
    /// <summary>Stable schema identity for the composed sediment inventory.</summary>
    public const string SchemaId = "physics.geology.material-resolved-sediment-inventory-2d.v1";

    /// <summary>Composes bed state with material-resolved suspended state without duplicate suspended mass.</summary>
    public MaterialResolvedSedimentInventory2D(
        BedSedimentInventory2D bedInventory,
        SuspendedSedimentInventory2D suspendedInventory)
    {
        BedInventory = bedInventory ?? throw new ArgumentNullException(nameof(bedInventory));
        SuspendedInventory = suspendedInventory ?? throw new ArgumentNullException(nameof(suspendedInventory));

        if (!ReferenceEquals(bedInventory.TerrainRevision, suspendedInventory.TerrainRevision))
            throw new ArgumentException(
                "Bed and suspended inventories must reference the exact same immutable terrain revision.",
                nameof(suspendedInventory));

        if (bedInventory.Width != suspendedInventory.Width || bedInventory.Height != suspendedInventory.Height)
            throw new ArgumentException("Bed and suspended inventories must have identical grid dimensions.", nameof(suspendedInventory));

        for (var cell = 0; cell < bedInventory.Width * bedInventory.Height; cell++)
        {
            if (bedInventory.SuspendedSedimentMassKilograms[cell] != 0d)
                throw new ArgumentException(
                    $"Legacy aggregate suspended mass must be zero at cell {cell}; use the material-resolved suspended inventory.",
                    nameof(bedInventory));
        }
    }

    /// <summary>Gets the stable composition schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the bed-solid, pore-volume, erodible-capacity, and bed-material state.</summary>
    public BedSedimentInventory2D BedInventory { get; }
    /// <summary>Gets the per-cell, per-material suspended sediment state.</summary>
    public SuspendedSedimentInventory2D SuspendedInventory { get; }
    /// <summary>Gets the exact immutable terrain revision shared by both components.</summary>
    public GeologicalTerrainRevision2D TerrainRevision => BedInventory.TerrainRevision;
    /// <summary>Gets row-major total suspended mass per cell, kg.</summary>
    public IReadOnlyList<double> SuspendedMassKilogramsByCell => SuspendedInventory.CellMassKilograms;
}
