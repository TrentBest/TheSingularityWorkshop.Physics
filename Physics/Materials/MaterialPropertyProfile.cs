using TheSingularityWorkshop.Physics.Chemistry;

namespace TheSingularityWorkshop.Physics.Materials;

/// <summary>
/// Immutable, versioned collection of condition-qualified property facts for one material identity.
/// </summary>
/// <remarks>
/// A profile groups facts; it does not interpolate between conditions, fill missing values,
/// reconcile conflicting sources, mix constituent properties, or select a constitutive model.
/// Every fact retains its own units, conditions, evidence classification, uncertainty, and provenance.
/// </remarks>
public sealed class MaterialPropertyProfile
{
    private readonly IReadOnlyList<PropertyValueRecord> _properties;

    /// <summary>Stable identity of the material described by this profile.</summary>
    public string MaterialId { get; }

    /// <summary>Exact material-definition version to which this profile is attached.</summary>
    public string MaterialVersion { get; }

    /// <summary>Stable identity of this independently versioned property profile.</summary>
    public string ProfileId { get; }

    /// <summary>Version of this property profile, independent of package version.</summary>
    public string Version { get; }

    /// <summary>Validated property facts in deterministic canonical order.</summary>
    public IReadOnlyList<PropertyValueRecord> Properties => _properties;

    /// <summary>
    /// Creates a profile containing one or more facts for the supplied material definition.
    /// Multiple facts may describe the same property at different conditions, but the same
    /// property/condition pair may appear only once in a profile.
    /// </summary>
    public MaterialPropertyProfile(
        MaterialDefinition material,
        string profileId,
        string version,
        IEnumerable<PropertyValueRecord> properties)
    {
        ArgumentNullException.ThrowIfNull(material);
        material.EnsureValid();
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        ArgumentNullException.ThrowIfNull(properties);

        var facts = properties
            .Select(property => property ?? throw new ArgumentException(
                "A material property profile cannot contain null facts.", nameof(properties)))
            .ToArray();

        if (facts.Length == 0)
            throw new ArgumentException(
                "A material property profile requires at least one explicit property fact or availability state.",
                nameof(properties));

        var identities = new HashSet<(string PropertyId, PropertyConditions Conditions)>();
        foreach (var fact in facts)
        {
            fact.EnsureValid();
            if (!string.Equals(fact.SubjectId, material.MaterialId, StringComparison.Ordinal))
                throw new ArgumentException(
                    $"Property fact subject '{fact.SubjectId}' does not match material '{material.MaterialId}'.",
                    nameof(properties));

            if (!identities.Add((fact.PropertyId, fact.Conditions)))
                throw new ArgumentException(
                    $"Property '{fact.PropertyId}' has more than one fact for the same declared conditions.",
                    nameof(properties));
        }

        var canonical = facts
            .OrderBy(fact => fact.PropertyId, StringComparer.Ordinal)
            .ThenBy(fact => fact.Conditions.TemperatureKelvin)
            .ThenBy(fact => fact.Conditions.PressurePascals)
            .ThenBy(fact => fact.Conditions.RelativeHumidityFraction)
            .ThenBy(fact => fact.Conditions.Phase ?? string.Empty, StringComparer.Ordinal)
            .ThenBy(fact => fact.Conditions.Composition ?? string.Empty, StringComparer.Ordinal)
            .ThenBy(fact => fact.Conditions.Method ?? string.Empty, StringComparer.Ordinal)
            .ThenBy(fact => fact.Conditions.Notes ?? string.Empty, StringComparer.Ordinal)
            .ToArray();

        MaterialId = material.MaterialId;
        MaterialVersion = material.Version;
        ProfileId = profileId;
        Version = version;
        _properties = Array.AsReadOnly(canonical);
    }
}
