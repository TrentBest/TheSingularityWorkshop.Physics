namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Immutable sediment mass-conservation audit between two inventory states.</summary>
/// <remarks>
/// Bed solid volume is converted to mass using each cell material's explicit solid density;
/// suspended sediment is already expressed as mass. Pore volume and erodible-volume capacity
/// are not sediment mass. Boundary imports and exports are integrated masses over the audited
/// interval, in kilograms. This audit observes two states; it does not advance or mutate either.
/// </remarks>
public sealed class SedimentMassBalance2D
{
    /// <summary>Stable schema identity for the sediment mass-balance audit.</summary>
    public const string SchemaId = "physics.geology.sediment-mass-balance-2d.v1";

    private SedimentMassBalance2D(
        BedSedimentInventory2D initialInventory,
        BedSedimentInventory2D finalInventory,
        double boundaryInputKilograms,
        double boundaryOutputKilograms,
        double absoluteToleranceKilograms,
        double initialMassKilograms,
        double finalMassKilograms,
        double residualKilograms)
    {
        InitialInventory = initialInventory;
        FinalInventory = finalInventory;
        BoundaryInputKilograms = boundaryInputKilograms;
        BoundaryOutputKilograms = boundaryOutputKilograms;
        AbsoluteToleranceKilograms = absoluteToleranceKilograms;
        InitialSedimentMassKilograms = initialMassKilograms;
        FinalSedimentMassKilograms = finalMassKilograms;
        ResidualKilograms = residualKilograms;
        IsBalanced = Math.Abs(residualKilograms) <= absoluteToleranceKilograms;
    }

    /// <summary>Audits total sediment mass between two compatible inventories.</summary>
    /// <param name="initialInventory">Inventory before the audited interval.</param>
    /// <param name="finalInventory">Inventory after the audited interval.</param>
    /// <param name="boundaryInputKilograms">Integrated sediment mass entering the domain, kg.</param>
    /// <param name="boundaryOutputKilograms">Integrated sediment mass leaving the domain, kg.</param>
    /// <param name="absoluteToleranceKilograms">Explicit absolute residual tolerance, kg.</param>
    /// <returns>An audit result; imbalance is reported rather than hidden or corrected.</returns>
    public static SedimentMassBalance2D Evaluate(
        BedSedimentInventory2D initialInventory,
        BedSedimentInventory2D finalInventory,
        double boundaryInputKilograms,
        double boundaryOutputKilograms,
        double absoluteToleranceKilograms)
    {
        ArgumentNullException.ThrowIfNull(initialInventory);
        ArgumentNullException.ThrowIfNull(finalInventory);
        ValidateNonNegativeFinite(boundaryInputKilograms, nameof(boundaryInputKilograms));
        ValidateNonNegativeFinite(boundaryOutputKilograms, nameof(boundaryOutputKilograms));
        ValidateNonNegativeFinite(absoluteToleranceKilograms, nameof(absoluteToleranceKilograms));
        ValidateCompatibleGrid(initialInventory, finalInventory);

        var initialMass = CalculateTotalMass(initialInventory);
        var finalMass = CalculateTotalMass(finalInventory);
        var residual = (finalMass - initialMass) - boundaryInputKilograms + boundaryOutputKilograms;
        if (!double.IsFinite(residual))
            throw new ArithmeticException("Sediment mass-balance residual overflowed.");
        return new SedimentMassBalance2D(
            initialInventory, finalInventory,
            boundaryInputKilograms, boundaryOutputKilograms,
            absoluteToleranceKilograms, initialMass, finalMass, residual);
    }

    /// <summary>Gets the stable schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact initial inventory audited.</summary>
    public BedSedimentInventory2D InitialInventory { get; }
    /// <summary>Gets the exact final inventory audited.</summary>
    public BedSedimentInventory2D FinalInventory { get; }
    /// <summary>Gets integrated sediment mass entering across the boundary, kg.</summary>
    public double BoundaryInputKilograms { get; }
    /// <summary>Gets integrated sediment mass leaving across the boundary, kg.</summary>
    public double BoundaryOutputKilograms { get; }
    /// <summary>Gets the caller-declared absolute residual tolerance, kg.</summary>
    public double AbsoluteToleranceKilograms { get; }
    /// <summary>Gets initial bed-solid plus suspended sediment mass, kg.</summary>
    public double InitialSedimentMassKilograms { get; }
    /// <summary>Gets final bed-solid plus suspended sediment mass, kg.</summary>
    public double FinalSedimentMassKilograms { get; }
    /// <summary>
    /// Gets the signed conservation residual, final − initial − boundary input + boundary output, kg.
    /// A positive value indicates unexplained mass gain; a negative value indicates unexplained loss.
    /// </summary>
    public double ResidualKilograms { get; }
    /// <summary>Gets whether the absolute residual is within the explicit tolerance.</summary>
    public bool IsBalanced { get; }

    private static double CalculateTotalMass(BedSedimentInventory2D inventory)
    {
        var sum = 0d;
        var compensation = 0d;
        for (var i = 0; i < inventory.Width * inventory.Height; i++)
        {
            var material = inventory.Materials[inventory.MaterialIds[i]];
            var density = material.SolidDensity
                ?? throw new InvalidOperationException($"Cell {i} material '{material.MaterialId}' has no evidence-backed solid density.");
            if (!string.Equals(density.Value.Unit, "kg/m^3", StringComparison.Ordinal) || density.Value.Value <= 0d)
                throw new InvalidOperationException($"Cell {i} material '{material.MaterialId}' requires positive solid density in kg/m^3.");

            var bedMass = inventory.BedSolidVolumeCubicMetres[i] * density.Value.Value;
            var cellMass = bedMass + inventory.SuspendedSedimentMassKilograms[i];
            if (!double.IsFinite(bedMass) || !double.IsFinite(cellMass))
                throw new ArithmeticException($"Sediment mass conversion overflowed at cell {i}.");

            // Neumaier-style compensated accumulation keeps small cell contributions visible.
            var next = sum + cellMass;
            if (!double.IsFinite(next))
                throw new ArithmeticException("Total sediment mass overflowed.");
            compensation += Math.Abs(sum) >= Math.Abs(cellMass)
                ? (sum - next) + cellMass
                : (cellMass - next) + sum;
            if (!double.IsFinite(compensation))
                throw new ArithmeticException("Sediment mass compensation overflowed.");
            sum = next;
        }

        var total = sum + compensation;
        if (!double.IsFinite(total) || total < 0d)
            throw new ArithmeticException("Total sediment mass is invalid or overflowed.");
        return total;
    }

    private static void ValidateCompatibleGrid(BedSedimentInventory2D initial, BedSedimentInventory2D final)
    {
        var a = initial.TerrainRevision.Terrain;
        var b = final.TerrainRevision.Terrain;
        if (initial.Width != final.Width || initial.Height != final.Height ||
            a.CellWidth != b.CellWidth || a.CellHeight != b.CellHeight ||
            a.OriginX != b.OriginX || a.OriginY != b.OriginY ||
            !string.Equals(a.CoordinateFrameId, b.CoordinateFrameId, StringComparison.Ordinal) ||
            !string.Equals(a.VerticalDatum, b.VerticalDatum, StringComparison.Ordinal) ||
            !string.Equals(a.LinearUnit, b.LinearUnit, StringComparison.Ordinal) ||
            !string.Equals(a.PositiveVerticalDirection, b.PositiveVerticalDirection, StringComparison.Ordinal))
            throw new ArgumentException("Initial and final inventories must use the same grid geometry and spatial conventions.");
    }

    private static void ValidateNonNegativeFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(parameterName, "Masses and tolerance must be finite and non-negative.");
    }
}
