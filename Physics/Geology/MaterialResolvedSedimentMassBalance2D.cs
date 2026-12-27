namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Immutable conservation audit for bed solids and material-resolved suspended sediment.</summary>
/// <remarks>
/// Bed solid volume is converted using the evidence-backed density of each cell's bed material.
/// Every sparse suspended fraction is counted using its own material definition. Pore volume and
/// erodible capacity are excluded. The legacy aggregate suspended field must remain zero through
/// the composed inventory contract. This audit observes two states; it does not repair imbalance.
/// </remarks>
public sealed class MaterialResolvedSedimentMassBalance2D
{
    /// <summary>Stable schema identity for this audit.</summary>
    public const string SchemaId = "physics.geology.material-resolved-sediment-mass-balance-2d.v1";

    private MaterialResolvedSedimentMassBalance2D(
        MaterialResolvedSedimentInventory2D initialInventory,
        MaterialResolvedSedimentInventory2D finalInventory,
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

    /// <summary>Evaluates conservation between two compatible material-resolved states.</summary>
    public static MaterialResolvedSedimentMassBalance2D Evaluate(
        MaterialResolvedSedimentInventory2D initialInventory,
        MaterialResolvedSedimentInventory2D finalInventory,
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
        var residual = ((finalMass - initialMass) - boundaryInputKilograms) + boundaryOutputKilograms;
        if (!double.IsFinite(residual))
            throw new ArithmeticException("Material-resolved sediment mass-balance residual overflowed.");

        return new MaterialResolvedSedimentMassBalance2D(
            initialInventory, finalInventory, boundaryInputKilograms, boundaryOutputKilograms,
            absoluteToleranceKilograms, initialMass, finalMass, residual);
    }

    /// <summary>Gets the stable schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact initial composed inventory audited.</summary>
    public MaterialResolvedSedimentInventory2D InitialInventory { get; }
    /// <summary>Gets the exact final composed inventory audited.</summary>
    public MaterialResolvedSedimentInventory2D FinalInventory { get; }
    /// <summary>Gets integrated sediment mass entering the domain, kg.</summary>
    public double BoundaryInputKilograms { get; }
    /// <summary>Gets integrated sediment mass leaving the domain, kg.</summary>
    public double BoundaryOutputKilograms { get; }
    /// <summary>Gets the caller-declared absolute residual tolerance, kg.</summary>
    public double AbsoluteToleranceKilograms { get; }
    /// <summary>Gets initial bed-solid plus material-resolved suspended mass, kg.</summary>
    public double InitialSedimentMassKilograms { get; }
    /// <summary>Gets final bed-solid plus material-resolved suspended mass, kg.</summary>
    public double FinalSedimentMassKilograms { get; }
    /// <summary>Gets final − initial − boundary input + boundary output, kg.</summary>
    public double ResidualKilograms { get; }
    /// <summary>Gets whether the absolute residual is within the explicit tolerance.</summary>
    public bool IsBalanced { get; }

    private static double CalculateTotalMass(MaterialResolvedSedimentInventory2D inventory)
    {
        var sum = 0d;
        var compensation = 0d;
        var bed = inventory.BedInventory;
        for (var cell = 0; cell < bed.Width * bed.Height; cell++)
        {
            var materialId = bed.MaterialIds[cell];
            var material = bed.Materials[materialId];
            var density = RequireDensity(material, $"bed cell {cell}");
            Add(bed.BedSolidVolumeCubicMetres[cell] * density.Value, $"bed cell {cell}", ref sum, ref compensation);
        }

        foreach (var fraction in inventory.SuspendedInventory.Fractions)
        {
            var material = inventory.SuspendedInventory.Materials[fraction.MaterialId];
            _ = RequireDensity(material, $"suspended cell {fraction.CellIndex}");
            Add(fraction.MassKilograms, $"suspended cell {fraction.CellIndex}", ref sum, ref compensation);
        }

        var total = sum + compensation;
        if (!double.IsFinite(total) || total < 0d)
            throw new ArithmeticException("Material-resolved sediment total mass is invalid or overflowed.");
        return total;
    }

    private static MaterialPropertyEvidence RequireDensity(BedMaterialProperties2D material, string location)
    {
        var density = material.SolidDensity
            ?? throw new InvalidOperationException($"{location} material '{material.MaterialId}' has no evidence-backed solid density.");
        if (!string.Equals(density.Unit, "kg/m^3", StringComparison.Ordinal) || density.Value <= 0d)
            throw new InvalidOperationException($"{location} material '{material.MaterialId}' requires positive solid density in kg/m^3.");
        return density;
    }

    private static void Add(double value, string location, ref double sum, ref double compensation)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArithmeticException($"Sediment mass conversion is invalid or overflowed at {location}.");
        var next = sum + value;
        if (!double.IsFinite(next))
            throw new ArithmeticException("Material-resolved sediment mass accumulation overflowed.");
        var correction = Math.Abs(sum) >= Math.Abs(value)
            ? (sum - next) + value
            : (value - next) + sum;
        compensation += correction;
        if (!double.IsFinite(compensation))
            throw new ArithmeticException("Material-resolved sediment mass compensation overflowed.");
        sum = next;
    }

    private static void ValidateCompatibleGrid(
        MaterialResolvedSedimentInventory2D initial,
        MaterialResolvedSedimentInventory2D final)
    {
        var a = initial.TerrainRevision.Terrain;
        var b = final.TerrainRevision.Terrain;
        if (initial.BedInventory.Width != final.BedInventory.Width ||
            initial.BedInventory.Height != final.BedInventory.Height ||
            a.CellWidth != b.CellWidth || a.CellHeight != b.CellHeight ||
            a.OriginX != b.OriginX || a.OriginY != b.OriginY ||
            !string.Equals(a.CoordinateFrameId, b.CoordinateFrameId, StringComparison.Ordinal) ||
            !string.Equals(a.VerticalDatum, b.VerticalDatum, StringComparison.Ordinal) ||
            !string.Equals(a.LinearUnit, b.LinearUnit, StringComparison.Ordinal) ||
            !string.Equals(a.PositiveVerticalDirection, b.PositiveVerticalDirection, StringComparison.Ordinal))
            throw new ArgumentException("Initial and final inventories must use the same grid geometry and spatial conventions.");
        
        // A material identity is physical across both components and both states. Check every
        // definition pair sharing an ID, including bed-vs-suspension definitions within one state.
        ValidateInventoryMaterialDensities(initial);
        ValidateInventoryMaterialDensities(final);
        foreach (var pair in EnumerateMaterials(initial))
        {
            foreach (var other in EnumerateMaterials(final))
            {
                if (string.Equals(pair.Key, other.Key, StringComparison.Ordinal))
                    ValidateConsistentDensity(pair.Key, pair.Value, other.Value);
            }
        }
    }

    private static IEnumerable<KeyValuePair<string, BedMaterialProperties2D>> EnumerateMaterials(
        MaterialResolvedSedimentInventory2D inventory)
    {
        foreach (var pair in inventory.BedInventory.Materials)
            yield return pair;
        foreach (var pair in inventory.SuspendedInventory.Materials)
            yield return pair;
    }

    private static void ValidateInventoryMaterialDensities(MaterialResolvedSedimentInventory2D inventory)
    {
        var definitions = EnumerateMaterials(inventory).ToArray();
        for (var i = 0; i < definitions.Length; i++)
        {
            for (var j = i + 1; j < definitions.Length; j++)
            {
                if (string.Equals(definitions[i].Key, definitions[j].Key, StringComparison.Ordinal))
                    ValidateConsistentDensity(definitions[i].Key, definitions[i].Value, definitions[j].Value);
            }
        }
    }

    private static void ValidateConsistentDensity(
        string materialId,
        BedMaterialProperties2D first,
        BedMaterialProperties2D second)
    {
        if (first.SolidDensity is not { } a || second.SolidDensity is not { } b)
            return;
        if (!string.Equals(a.Unit, b.Unit, StringComparison.Ordinal) || a.Value != b.Value)
            throw new InvalidOperationException($"Material '{materialId}' has conflicting solid-density definitions.");
    }

    private static void ValidateNonNegativeFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(parameterName, "Boundary masses and tolerance must be finite and non-negative.");
    }
}
