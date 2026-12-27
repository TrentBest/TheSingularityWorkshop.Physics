using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Conservative first-order upwind advection of material-resolved suspended sediment.</summary>
/// <remarks>
/// Face-normal water discharge is reconstructed as the arithmetic mean of the two adjacent
/// cell-centred depth-integrated velocities (h × u). Suspended concentration is cell-integrated
/// material mass divided by cell water volume. Each face uses the upwind donor concentration.
/// Domain-edge faces are impermeable in V1. This is a separate sediment post-step driven by an
/// immutable shallow-water observation; it does not reuse or modify the shallow-water solver's
/// water fluxes, and it does not calculate erosion, settling, deposition, or bed change.
/// </remarks>
public static class MaterialResolvedSuspendedSedimentAdvection2D
{
    /// <summary>Stable schema identity for the explicit suspended-sediment advection step.</summary>
    public const string SchemaId = "physics.geology.material-resolved-suspended-sediment-advection-2d.v1";

    /// <summary>
    /// Advances suspended material through one closed, impermeable domain using a first-order
    /// donor-cell finite-volume update.
    /// </summary>
    /// <param name="initialInventory">Immutable bed and material-resolved suspended state.</param>
    /// <param name="alignment">Exact terrain/water alignment for the snapshot used to drive transport.</param>
    /// <param name="deltaTimeSeconds">Positive physical interval, seconds.</param>
    /// <param name="maximumCourantNumber">Caller-declared upper bound in (0,1]; defaults to 0.45.</param>
    public static MaterialResolvedSedimentAdvectionResult2D Advance(
        MaterialResolvedSedimentInventory2D initialInventory,
        TerrainHydrodynamicsGridAlignment2D alignment,
        double deltaTimeSeconds,
        double maximumCourantNumber = 0.45d)
    {
        ArgumentNullException.ThrowIfNull(initialInventory);
        ArgumentNullException.ThrowIfNull(alignment);
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds));
        if (!double.IsFinite(maximumCourantNumber) || maximumCourantNumber <= 0d || maximumCourantNumber > 1d)
            throw new ArgumentOutOfRangeException(nameof(maximumCourantNumber));

        var water = alignment.WaterSnapshot;
        if (!ReferenceEquals(initialInventory.TerrainRevision, alignment.TerrainRevision))
            throw new ArgumentException("The alignment must reference the exact terrain revision owned by the sediment inventory.", nameof(alignment));
        if (initialInventory.SuspendedInventory.Width != water.Width ||
            initialInventory.SuspendedInventory.Height != water.Height)
            throw new ArgumentException("The suspended inventory and aligned water snapshot must have identical dimensions.", nameof(alignment));

        var width = water.Width;
        var height = water.Height;
        var count = checked(width * height);
        var cellArea = water.CellWidthMeters * water.CellHeightMeters;
        var waterVolumes = new double[count];
        var outgoingWaterVolumesPerSecond = new double[count];
        var faces = new List<FaceTransfer>();

        for (var i = 0; i < count; i++)
        {
            var depth = water.DepthMeters[i];
            if (!double.IsFinite(depth) || depth < 0d)
                throw new ArgumentException($"Water depth at cell {i} must be finite and non-negative.", nameof(alignment));
            var volume = depth * cellArea;
            if (!double.IsFinite(volume))
                throw new ArithmeticException($"Water volume overflowed at cell {i}.");
            waterVolumes[i] = volume;
            if (volume == 0d && initialInventory.SuspendedInventory.CellMassKilograms[i] > 0d)
                throw new ArgumentException($"Dry cell {i} contains suspended sediment; the state cannot be advected as a water suspension.", nameof(initialInventory));
        }

        // Positive X and Y face discharge points from the lower-index cell to its neighbour.
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width - 1; x++)
        {
            var left = y * width + x;
            var right = left + 1;
            var qLeft = water.DepthMeters[left] * water.VelocityXMetersPerSecond[left];
            var qRight = water.DepthMeters[right] * water.VelocityXMetersPerSecond[right];
            AddFace(left, right, 0.5d * (qLeft + qRight), water.CellHeightMeters);
        }

        for (var y = 0; y < height - 1; y++)
        for (var x = 0; x < width; x++)
        {
            var lower = y * width + x;
            var upper = lower + width;
            var qLower = water.DepthMeters[lower] * water.VelocityYMetersPerSecond[lower];
            var qUpper = water.DepthMeters[upper] * water.VelocityYMetersPerSecond[upper];
            AddFace(lower, upper, 0.5d * (qLower + qUpper), water.CellWidthMeters);
        }

        var maximumCourant = 0d;
        for (var i = 0; i < count; i++)
        {
            var outflow = outgoingWaterVolumesPerSecond[i];
            if (outflow == 0d)
                continue;
            if (waterVolumes[i] <= 0d)
                throw new InvalidOperationException($"Cell {i} has outward water discharge but no water volume.");
            var courant = deltaTimeSeconds * outflow / waterVolumes[i];
            if (!double.IsFinite(courant))
                throw new ArithmeticException($"Sediment Courant number overflowed at cell {i}.");
            maximumCourant = Math.Max(maximumCourant, courant);
        }

        if (maximumCourant > maximumCourantNumber)
            throw new InvalidOperationException(
                $"Sediment advection Courant number {maximumCourant:R} exceeds the declared limit {maximumCourantNumber:R}; reduce the interval.");

        var fractionsByCell = new List<SuspendedSedimentFraction2D>[count];
        foreach (var fraction in initialInventory.SuspendedInventory.Fractions)
        {
            fractionsByCell[fraction.CellIndex] ??= new List<SuspendedSedimentFraction2D>();
            fractionsByCell[fraction.CellIndex].Add(fraction);
        }

        var transfers = new List<SedimentCellTransfer2D>();
        foreach (var face in faces)
        {
            var donorVolume = waterVolumes[face.DonorCell];
            if (donorVolume <= 0d)
                throw new InvalidOperationException($"Sediment donor cell {face.DonorCell} has no water volume.");
            var exportedWaterFraction = deltaTimeSeconds * face.WaterVolumePerSecond / donorVolume;
            if (!double.IsFinite(exportedWaterFraction) || exportedWaterFraction <= 0d)
                throw new ArithmeticException("A face export fraction is invalid.");
            var donorFractions = fractionsByCell[face.DonorCell];
            if (donorFractions is null)
                continue;

            foreach (var fraction in donorFractions)
            {
                var mass = fraction.MassKilograms * exportedWaterFraction;
                if (!double.IsFinite(mass))
                    throw new ArithmeticException("A face sediment-mass transfer overflowed.");
                if (mass > 0d)
                    transfers.Add(new SedimentCellTransfer2D(
                        face.DonorCell, face.ReceiverCell, fraction.MaterialId, mass));
            }
        }

        var updated = MaterialResolvedSedimentTransferApplication2D.Apply(
            initialInventory, deltaTimeSeconds, transfers, Array.Empty<SedimentBoundaryTransfer2D>());

        return new MaterialResolvedSedimentAdvectionResult2D(
            initialInventory, updated, water, deltaTimeSeconds, maximumCourant, transfers);

        void AddFace(int lowerIndex, int upperIndex, double dischargePerUnitWidth, double faceLength)
        {
            if (!double.IsFinite(dischargePerUnitWidth))
                throw new ArithmeticException("Face water discharge is non-finite.");
            if (dischargePerUnitWidth == 0d)
                return;
            var volumeRate = Math.Abs(dischargePerUnitWidth) * faceLength;
            if (!double.IsFinite(volumeRate))
                throw new ArithmeticException("Face water-volume discharge overflowed.");
            var donor = dischargePerUnitWidth > 0d ? lowerIndex : upperIndex;
            var receiver = dischargePerUnitWidth > 0d ? upperIndex : lowerIndex;
            var next = outgoingWaterVolumesPerSecond[donor] + volumeRate;
            if (!double.IsFinite(next))
                throw new ArithmeticException($"Outgoing water-volume accumulation overflowed at cell {donor}.");
            outgoingWaterVolumesPerSecond[donor] = next;
            faces.Add(new FaceTransfer(donor, receiver, volumeRate));
        }
    }

    private readonly record struct FaceTransfer(int DonorCell, int ReceiverCell, double WaterVolumePerSecond);
}

/// <summary>Immutable result of one material-resolved suspended-sediment advection interval.</summary>
public sealed class MaterialResolvedSedimentAdvectionResult2D
{
    private readonly SedimentCellTransfer2D[] _transfers;

    internal MaterialResolvedSedimentAdvectionResult2D(
        MaterialResolvedSedimentInventory2D initialInventory,
        MaterialResolvedSedimentInventory2D updatedInventory,
        BathymetricShallowWaterSnapshot2D waterSnapshot,
        double deltaTimeSeconds,
        double maximumCourantNumber,
        IReadOnlyList<SedimentCellTransfer2D> transfers)
    {
        InitialInventory = initialInventory;
        UpdatedInventory = updatedInventory;
        WaterSnapshot = waterSnapshot;
        DeltaTimeSeconds = deltaTimeSeconds;
        MaximumCourantNumber = maximumCourantNumber;
        _transfers = transfers.ToArray();
        CellTransfers = Array.AsReadOnly(_transfers);
    }

    /// <summary>Gets the exact immutable starting inventory.</summary>
    public MaterialResolvedSedimentInventory2D InitialInventory { get; }
    /// <summary>Gets the new immutable inventory after conservative internal transfers.</summary>
    public MaterialResolvedSedimentInventory2D UpdatedInventory { get; }
    /// <summary>Gets the exact immutable water observation used to calculate face discharge.</summary>
    public BathymetricShallowWaterSnapshot2D WaterSnapshot { get; }
    /// <summary>Gets the represented physical interval, seconds.</summary>
    public double DeltaTimeSeconds { get; }
    /// <summary>Gets the maximum donor-cell water-volume Courant number.</summary>
    public double MaximumCourantNumber { get; }
    /// <summary>Gets the immutable integrated per-material internal transfer list, kilograms.</summary>
    public IReadOnlyList<SedimentCellTransfer2D> CellTransfers { get; }
}
