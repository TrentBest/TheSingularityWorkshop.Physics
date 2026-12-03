namespace TheSingularityWorkshop.Physics.Materials;

/// <summary>The basis used by every fraction in one declared material mixture.</summary>
public enum MaterialCompositionFractionBasis
{
    /// <summary>Each constituent fraction is a fraction of total mixture mass.</summary>
    Mass,
    /// <summary>Each constituent fraction is a fraction of total mixture amount in moles.</summary>
    Mole,
    /// <summary>Each constituent fraction is a declared fraction of total mixture volume.</summary>
    Volume
}

/// <summary>The declared functional role of one constituent within a material mixture.</summary>
public enum MaterialConstituentRole
{
    /// <summary>A constituent with no more specific declared role.</summary>
    Component,
    /// <summary>A color-bearing or otherwise functional particulate constituent.</summary>
    Pigment,
    /// <summary>A film-forming or binding constituent.</summary>
    Binder,
    /// <summary>The continuous carrier or vehicle phase.</summary>
    Vehicle,
    /// <summary>A volatile or otherwise removable solvent constituent.</summary>
    Solvent,
    /// <summary>A constituent added to modify a declared material behavior.</summary>
    Additive,
    /// <summary>A particulate or bulk filler constituent.</summary>
    Filler,
    /// <summary>A constituent included to reinforce mechanical behavior.</summary>
    Reinforcement,
    /// <summary>A constituent whose functional role is not classified by this vocabulary.</summary>
    Other
}

/// <summary>
/// One explicitly identified constituent and its fraction in a declared mixture.
/// Fraction is dimensionless and uses the single basis declared by the containing mixture.
/// </summary>
/// <param name="MaterialId">Stable identity of the constituent material or substance.</param>
/// <param name="Role">Its declared functional role in this mixture.</param>
/// <param name="Fraction">Positive fraction of the whole mixture, from greater than zero through one.</param>
public sealed record MaterialMixtureConstituent(
    string MaterialId,
    MaterialConstituentRole Role,
    double Fraction);

/// <summary>
/// An immutable, provenance-bearing declaration of a material mixture's composition.
/// It records constituent identities and fractions; it does not derive bulk properties,
/// infer chemistry, select constitutive laws, or simulate material behavior.
/// </summary>
/// <remarks>
/// All fractions use one explicit basis (mass, mole, or volume) and must sum to one
/// within the declared numerical tolerance. Volume fractions are declarations at the
/// profile's stated conditions; this type does not assume additive component volumes.
/// Constituent ordering is canonicalized by material identity and role.
/// </remarks>
public sealed class MaterialMixtureDefinition
{
    /// <summary>Maximum absolute deviation permitted when constituent fractions are summed.</summary>
    public const double FractionSumTolerance = 1e-9d;

    private readonly IReadOnlyList<MaterialMixtureConstituent> _constituents;

    /// <summary>Stable identity of the resulting mixture material.</summary>
    public string MaterialId { get; }

    /// <summary>Version of this composition declaration, independent of package versions.</summary>
    public string Version { get; }

    /// <summary>The common basis used by every constituent fraction.</summary>
    public MaterialCompositionFractionBasis FractionBasis { get; }

    /// <summary>Constituents in canonical ordinal identity order.</summary>
    public IReadOnlyList<MaterialMixtureConstituent> Constituents => _constituents;

    /// <summary>Evidence classification for this composition declaration.</summary>
    public PropertyEvidenceStatus EvidenceStatus { get; }

    /// <summary>Source or stable fixture identity for the composition declaration.</summary>
    public string SourceId { get; }

    /// <summary>Source revision or fixture version.</summary>
    public string SourceVersion { get; }

    /// <summary>Conditions and scope under which this composition declaration applies.</summary>
    public string ValidConditions { get; }

    /// <summary>
    /// Creates a validated immutable mixture declaration.
    /// No unit conversion, constituent-property mixing rule, or physical response is inferred.
    /// </summary>
    public MaterialMixtureDefinition(
        string materialId,
        string version,
        MaterialCompositionFractionBasis fractionBasis,
        IReadOnlyList<MaterialMixtureConstituent> constituents,
        PropertyEvidenceStatus evidenceStatus,
        string sourceId,
        string sourceVersion,
        string validConditions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(materialId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentNullException.ThrowIfNull(constituents);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceVersion);
        ArgumentException.ThrowIfNullOrWhiteSpace(validConditions);

        if (!Enum.IsDefined(fractionBasis))
            throw new ArgumentOutOfRangeException(nameof(fractionBasis));
        if (!Enum.IsDefined(evidenceStatus))
            throw new ArgumentOutOfRangeException(nameof(evidenceStatus));
        if (constituents.Count < 2)
            throw new ArgumentException("A mixture requires at least two distinct constituents.", nameof(constituents));

        var canonical = constituents
            .Select(constituent => constituent ?? throw new ArgumentException(
                "Mixture constituents cannot contain null entries.", nameof(constituents)))
            .OrderBy(constituent => constituent.MaterialId, StringComparer.Ordinal)
            .ThenBy(constituent => constituent.Role)
            .ToArray();

        var identities = new HashSet<string>(StringComparer.Ordinal);
        var fractionTotal = 0d;
        foreach (var constituent in canonical)
        {
            if (string.IsNullOrWhiteSpace(constituent.MaterialId))
                throw new ArgumentException("Every constituent requires a stable material identity.", nameof(constituents));
            if (!Enum.IsDefined(constituent.Role))
                throw new ArgumentException("Every constituent requires a defined functional role.", nameof(constituents));
            if (!double.IsFinite(constituent.Fraction) ||
                constituent.Fraction <= 0d ||
                constituent.Fraction > 1d)
                throw new ArgumentOutOfRangeException(nameof(constituents),
                    "Every constituent fraction must be finite, greater than zero, and no greater than one.");
            if (!identities.Add(constituent.MaterialId))
                throw new ArgumentException(
                    $"Duplicate constituent material identity '{constituent.MaterialId}'. Combine its fractions into one entry.",
                    nameof(constituents));

            fractionTotal += constituent.Fraction;
        }

        if (!double.IsFinite(fractionTotal) ||
            Math.Abs(fractionTotal - 1d) > FractionSumTolerance)
            throw new ArgumentException(
                $"Constituent fractions must sum to one within {FractionSumTolerance:G} for the declared {fractionBasis} basis; observed {fractionTotal:G17}.",
                nameof(constituents));

        MaterialId = materialId;
        Version = version;
        FractionBasis = fractionBasis;
        _constituents = Array.AsReadOnly(canonical);
        EvidenceStatus = evidenceStatus;
        SourceId = sourceId;
        SourceVersion = sourceVersion;
        ValidConditions = validConditions;
    }
}
