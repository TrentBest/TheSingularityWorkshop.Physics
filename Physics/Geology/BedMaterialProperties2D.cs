namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Identifies how a material parameter's value was obtained.</summary>
public enum MaterialEvidenceKind
{
    /// <summary>Obtained from a direct measurement with a declared evidence reference.</summary>
    Measured = 0,
    /// <summary>Transcribed from a published reference with a declared citation.</summary>
    PublishedReference = 1,
    /// <summary>Estimated by calibration against a declared experiment or dataset.</summary>
    Calibrated = 2,
    /// <summary>Explicitly assumed for a controlled experiment; not measured or calibrated.</summary>
    Assumed = 3
}

/// <summary>One immutable, unit-bearing material parameter with explicit provenance.</summary>
/// <remarks>
/// The evidence reference identifies the measurement record, publication, calibration dataset,
/// or assumption record. This value object does not verify external evidence or scientific validity.
/// </remarks>
public readonly record struct MaterialPropertyEvidence
{
    /// <summary>Creates a finite parameter value with explicit units and provenance.</summary>
    public MaterialPropertyEvidence(double value, string unit, string evidenceReference, MaterialEvidenceKind evidenceKind)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), "Material parameter values must be finite.");
        if (string.IsNullOrWhiteSpace(unit))
            throw new ArgumentException("An explicit unit is required.", nameof(unit));
        if (string.IsNullOrWhiteSpace(evidenceReference))
            throw new ArgumentException("An evidence reference is required.", nameof(evidenceReference));
        if (!Enum.IsDefined(evidenceKind))
            throw new ArgumentOutOfRangeException(nameof(evidenceKind));

        Value = value;
        Unit = unit;
        EvidenceReference = evidenceReference;
        EvidenceKind = evidenceKind;
    }

    /// <summary>Gets the finite numeric value.</summary>
    public double Value { get; }
    /// <summary>Gets the explicit unit symbol or law-specific unit expression.</summary>
    public string Unit { get; }
    /// <summary>Gets the caller-owned evidence, citation, dataset, or assumption identity.</summary>
    public string EvidenceReference { get; }
    /// <summary>Gets how the value was obtained.</summary>
    public MaterialEvidenceKind EvidenceKind { get; }
}

/// <summary>Immutable evidence-backed physical properties for one bed-material definition.</summary>
/// <remarks>
/// Each property is optional because unknown values must remain unknown rather than being inferred
/// from a material name or visual appearance. Canonical units are required for density, porosity,
/// grain size, critical shear stress, and settling velocity. Erodibility coefficient units and
/// governing law identity are caller-declared. Grain-size statistic definition is explicit.
/// This is a property definition only: it does not represent per-cell inventory, soil moisture,
/// hydraulic forcing, erosion, sediment transport, or deposition.
/// </remarks>
public sealed class BedMaterialProperties2D
{
    /// <summary>Stable identity of this material-property contract.</summary>
    public const string SchemaId = "physics.geology.bed-material-properties-2d.v1";

    /// <summary>Creates an immutable bed-material definition without inventing missing parameters.</summary>
    public BedMaterialProperties2D(
        string materialId,
        MaterialPropertyEvidence? solidDensity = null,
        MaterialPropertyEvidence? porosity = null,
        MaterialPropertyEvidence? representativeGrainSize = null,
        MaterialPropertyEvidence? criticalErosionShearStress = null,
        MaterialPropertyEvidence? erodibilityCoefficient = null,
        MaterialPropertyEvidence? settlingVelocity = null,
        string? representativeGrainSizeDefinition = null,
        string? erodibilityLawId = null)
    {
        if (string.IsNullOrWhiteSpace(materialId))
            throw new ArgumentException("A stable material identity is required.", nameof(materialId));

        Validate(solidDensity, "kg/m^3", nameof(solidDensity), value => value > 0d);
        Validate(porosity, "1", nameof(porosity), value => value >= 0d && value < 1d);
        Validate(representativeGrainSize, "m", nameof(representativeGrainSize), value => value > 0d);
        Validate(criticalErosionShearStress, "Pa", nameof(criticalErosionShearStress), value => value >= 0d);
        Validate(erodibilityCoefficient, null, nameof(erodibilityCoefficient), value => value >= 0d);
        Validate(settlingVelocity, "m/s", nameof(settlingVelocity), value => value >= 0d);

        if (representativeGrainSize is not null && string.IsNullOrWhiteSpace(representativeGrainSizeDefinition))
            throw new ArgumentException("A grain-size statistic definition is required when a grain size is supplied.", nameof(representativeGrainSizeDefinition));
        if (representativeGrainSize is null && !string.IsNullOrWhiteSpace(representativeGrainSizeDefinition))
            throw new ArgumentException("A grain-size definition cannot be supplied without a grain-size value.", nameof(representativeGrainSizeDefinition));
        if (erodibilityCoefficient is not null && string.IsNullOrWhiteSpace(erodibilityLawId))
            throw new ArgumentException("An erodibility law identity is required when its coefficient is supplied.", nameof(erodibilityLawId));
        if (erodibilityCoefficient is null && !string.IsNullOrWhiteSpace(erodibilityLawId))
            throw new ArgumentException("An erodibility law identity cannot be supplied without its coefficient.", nameof(erodibilityLawId));

        MaterialId = materialId;
        SolidDensity = solidDensity;
        Porosity = porosity;
        RepresentativeGrainSize = representativeGrainSize;
        CriticalErosionShearStress = criticalErosionShearStress;
        ErodibilityCoefficient = erodibilityCoefficient;
        SettlingVelocity = settlingVelocity;
        RepresentativeGrainSizeDefinition = representativeGrainSizeDefinition;
        ErodibilityLawId = erodibilityLawId;
    }

    /// <summary>Gets the schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the stable caller-owned material identity.</summary>
    public string MaterialId { get; }
    /// <summary>Gets solid/mineral density in kg/m^3, or null when unknown.</summary>
    public MaterialPropertyEvidence? SolidDensity { get; }
    /// <summary>Gets bed void-volume fraction in [0,1), or null when unknown.</summary>
    public MaterialPropertyEvidence? Porosity { get; }
    /// <summary>Gets the representative grain-size value in metres, or null when unknown.</summary>
    public MaterialPropertyEvidence? RepresentativeGrainSize { get; }
    /// <summary>Gets the statistic definition, for example a documented D50 definition; null when unavailable.</summary>
    public string? RepresentativeGrainSizeDefinition { get; }
    /// <summary>Gets critical erosion shear stress in pascals, or null when unknown.</summary>
    public MaterialPropertyEvidence? CriticalErosionShearStress { get; }
    /// <summary>Gets a non-negative erodibility coefficient with caller-declared law-specific units, or null.</summary>
    public MaterialPropertyEvidence? ErodibilityCoefficient { get; }
    /// <summary>Gets the governing erosion-law identity for the coefficient, or null when unavailable.</summary>
    public string? ErodibilityLawId { get; }
    /// <summary>Gets settling velocity in metres per second, or null when unknown.</summary>
    public MaterialPropertyEvidence? SettlingVelocity { get; }

    private static void Validate(MaterialPropertyEvidence? evidence, string? requiredUnit, string parameterName, Func<double, bool> validValue)
    {
        if (evidence is not { } parameter)
            return;
        if (requiredUnit is not null && !string.Equals(parameter.Unit, requiredUnit, StringComparison.Ordinal))
            throw new ArgumentException($"The parameter unit must be '{requiredUnit}'.", parameterName);
        if (!validValue(parameter.Value))
            throw new ArgumentOutOfRangeException(parameterName, "The material parameter is outside its supported physical range.");
    }
}
