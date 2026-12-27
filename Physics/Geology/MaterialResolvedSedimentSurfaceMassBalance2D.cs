namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Whole-state conservation audit including substrate, suspension, and settled surface deposits.</summary>
/// <remarks>
/// This additive audit composes the existing bed-plus-suspension mass balance with the separate
/// material-resolved settled-sediment store. Settled mass is already integrated in kilograms and
/// is added without converting it to volume. The audit never repairs state or mutates inventories.
/// </remarks>
public sealed class MaterialResolvedSedimentSurfaceMassBalance2D
{
    /// <summary>Stable schema identity for the whole sediment surface-state audit.</summary>
    public const string SchemaId = "physics.geology.material-resolved-sediment-surface-mass-balance-2d.v1";

    private MaterialResolvedSedimentSurfaceMassBalance2D(
        MaterialResolvedSedimentInventory2D initialInventory,
        SettledSedimentInventory2D initialSettledInventory,
        MaterialResolvedSedimentInventory2D finalInventory,
        SettledSedimentInventory2D finalSettledInventory,
        double boundaryInputKilograms,
        double boundaryOutputKilograms,
        double absoluteToleranceKilograms,
        double initialMassKilograms,
        double finalMassKilograms,
        double residualKilograms)
    {
        InitialInventory = initialInventory;
        InitialSettledInventory = initialSettledInventory;
        FinalInventory = finalInventory;
        FinalSettledInventory = finalSettledInventory;
        BoundaryInputKilograms = boundaryInputKilograms;
        BoundaryOutputKilograms = boundaryOutputKilograms;
        AbsoluteToleranceKilograms = absoluteToleranceKilograms;
        InitialSedimentMassKilograms = initialMassKilograms;
        FinalSedimentMassKilograms = finalMassKilograms;
        ResidualKilograms = residualKilograms;
        IsBalanced = Math.Abs(residualKilograms) <= absoluteToleranceKilograms;
    }

    /// <summary>Audits bed-solid, suspended, and settled-surface mass between two compatible states.</summary>
    public static MaterialResolvedSedimentSurfaceMassBalance2D Evaluate(
        MaterialResolvedSedimentInventory2D initialInventory,
        SettledSedimentInventory2D initialSettledInventory,
        MaterialResolvedSedimentInventory2D finalInventory,
        SettledSedimentInventory2D finalSettledInventory,
        double boundaryInputKilograms,
        double boundaryOutputKilograms,
        double absoluteToleranceKilograms)
    {
        ArgumentNullException.ThrowIfNull(initialInventory);
        ArgumentNullException.ThrowIfNull(initialSettledInventory);
        ArgumentNullException.ThrowIfNull(finalInventory);
        ArgumentNullException.ThrowIfNull(finalSettledInventory);
        ValidateNonNegativeFinite(boundaryInputKilograms, nameof(boundaryInputKilograms));
        ValidateNonNegativeFinite(boundaryOutputKilograms, nameof(boundaryOutputKilograms));
        ValidateNonNegativeFinite(absoluteToleranceKilograms, nameof(absoluteToleranceKilograms));

        if (!ReferenceEquals(initialInventory.TerrainRevision, initialSettledInventory.TerrainRevision))
            throw new ArgumentException("Initial settled inventory must reference the exact initial terrain revision.", nameof(initialSettledInventory));
        if (!ReferenceEquals(finalInventory.TerrainRevision, finalSettledInventory.TerrainRevision))
            throw new ArgumentException("Final settled inventory must reference the exact final terrain revision.", nameof(finalSettledInventory));

        var baseBalance = MaterialResolvedSedimentMassBalance2D.Evaluate(
            initialInventory, finalInventory, boundaryInputKilograms, boundaryOutputKilograms, absoluteToleranceKilograms);

        ValidateSettledMaterialDensities(initialInventory, initialSettledInventory);
        ValidateSettledMaterialDensities(finalInventory, finalSettledInventory);
        ValidateConsistentSettledDensities(initialSettledInventory, finalSettledInventory);

        var initialMass = AddSettledMass(baseBalance.InitialSedimentMassKilograms, initialSettledInventory);
        var finalMass = AddSettledMass(baseBalance.FinalSedimentMassKilograms, finalSettledInventory);
        var residual = ((finalMass - initialMass) - boundaryInputKilograms) + boundaryOutputKilograms;
        if (!double.IsFinite(residual))
            throw new ArithmeticException("Whole-state sediment surface mass-balance residual overflowed.");

        return new MaterialResolvedSedimentSurfaceMassBalance2D(
            initialInventory, initialSettledInventory, finalInventory, finalSettledInventory,
            boundaryInputKilograms, boundaryOutputKilograms, absoluteToleranceKilograms,
            initialMass, finalMass, residual);
    }

    /// <summary>Gets the stable audit schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact initial bed-plus-suspended inventory audited.</summary>
    public MaterialResolvedSedimentInventory2D InitialInventory { get; }
    /// <summary>Gets the exact initial settled surface inventory audited.</summary>
    public SettledSedimentInventory2D InitialSettledInventory { get; }
    /// <summary>Gets the exact final bed-plus-suspended inventory audited.</summary>
    public MaterialResolvedSedimentInventory2D FinalInventory { get; }
    /// <summary>Gets the exact final settled surface inventory audited.</summary>
    public SettledSedimentInventory2D FinalSettledInventory { get; }
    /// <summary>Gets integrated sediment mass entering the domain, kg.</summary>
    public double BoundaryInputKilograms { get; }
    /// <summary>Gets integrated sediment mass leaving the domain, kg.</summary>
    public double BoundaryOutputKilograms { get; }
    /// <summary>Gets the caller-declared absolute residual tolerance, kg.</summary>
    public double AbsoluteToleranceKilograms { get; }
    /// <summary>Gets initial bed-solid, suspended, and settled mass, kg.</summary>
    public double InitialSedimentMassKilograms { get; }
    /// <summary>Gets final bed-solid, suspended, and settled mass, kg.</summary>
    public double FinalSedimentMassKilograms { get; }
    /// <summary>Gets final − initial − boundary input + boundary output, kg.</summary>
    public double ResidualKilograms { get; }
    /// <summary>Gets whether the absolute residual is within the explicit tolerance.</summary>
    public bool IsBalanced { get; }

    private static double AddSettledMass(double baseMass, SettledSedimentInventory2D settled)
    {
        var sum = baseMass;
        var compensation = 0d;
        foreach (var fraction in settled.Fractions)
        {
            var next = sum + fraction.MassKilograms;
            if (!double.IsFinite(next))
                throw new ArithmeticException("Settled surface mass accumulation overflowed.");
            var correction = Math.Abs(sum) >= Math.Abs(fraction.MassKilograms)
                ? (sum - next) + fraction.MassKilograms
                : (fraction.MassKilograms - next) + sum;
            compensation += correction;
            if (!double.IsFinite(compensation))
                throw new ArithmeticException("Settled surface mass compensation overflowed.");
            sum = next;
        }

        var total = sum + compensation;
        if (!double.IsFinite(total) || total < 0d)
            throw new ArithmeticException("Whole-state sediment surface mass is invalid or overflowed.");
        return total;
    }

    private static void ValidateSettledMaterialDensities(
        MaterialResolvedSedimentInventory2D inventory,
        SettledSedimentInventory2D settled)
    {
        foreach (var fraction in settled.Fractions)
        {
            var material = settled.Materials[fraction.MaterialId];
            var density = RequireDensity(material, fraction.MaterialId);
            foreach (var definition in EnumerateMaterials(inventory))
            {
                if (string.Equals(definition.Key, fraction.MaterialId, StringComparison.Ordinal))
                    ValidateConsistentDensity(fraction.MaterialId, density, definition.Value.SolidDensity);
            }
        }
    }

    private static void ValidateConsistentSettledDensities(
        SettledSedimentInventory2D initial,
        SettledSedimentInventory2D final)
    {
        var usedMaterialIds = initial.Fractions.Select(fraction => fraction.MaterialId)
            .Concat(final.Fractions.Select(fraction => fraction.MaterialId))
            .Distinct(StringComparer.Ordinal);
        foreach (var materialId in usedMaterialIds)
        {
            if (!initial.Materials.TryGetValue(materialId, out var initialMaterial) ||
                !final.Materials.TryGetValue(materialId, out var finalMaterial))
                continue;
            var initialDensity = RequireDensity(initialMaterial, materialId);
            ValidateConsistentDensity(materialId, initialDensity, finalMaterial.SolidDensity);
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

    private static MaterialPropertyEvidence RequireDensity(BedMaterialProperties2D material, string materialId)
    {
        var density = material.SolidDensity
            ?? throw new InvalidOperationException($"Settled material '{materialId}' has no evidence-backed solid density.");
        if (!string.Equals(density.Unit, "kg/m^3", StringComparison.Ordinal) || density.Value <= 0d)
            throw new InvalidOperationException($"Settled material '{materialId}' requires positive solid density in kg/m^3.");
        return density;
    }

    private static void ValidateConsistentDensity(
        string materialId,
        MaterialPropertyEvidence first,
        MaterialPropertyEvidence? otherEvidence)
    {
        if (otherEvidence is not { } second)
            return;
        if (!string.Equals(first.Unit, second.Unit, StringComparison.Ordinal) || first.Value != second.Value)
            throw new InvalidOperationException($"Material '{materialId}' has conflicting solid-density definitions between settled and bulk inventories.");
    }

    private static void ValidateNonNegativeFinite(double value, string parameterName)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(parameterName, "Boundary masses and tolerance must be finite and non-negative.");
    }
}
