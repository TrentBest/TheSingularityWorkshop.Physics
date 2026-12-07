using TheSingularityWorkshop.Physics.Chemistry;

namespace TheSingularityWorkshop.Physics.Materials;

/// <summary>Declared identity class for a material, independent of its physical behavior.</summary>
public enum MaterialIdentityKind
{
    /// <summary>A material consisting of one chemical element in a declared form.</summary>
    ElementalSubstance,
    /// <summary>A substance with a declared chemical identity; composition data is separate.</summary>
    Compound,
    /// <summary>A metallic material whose composition/grade must be declared separately.</summary>
    Alloy,
    /// <summary>A ceramic material identity; composition and properties remain separate.</summary>
    Ceramic,
    /// <summary>A polymer material identity; composition and properties remain separate.</summary>
    Polymer,
    /// <summary>A material formed from multiple distinct phases or constituents.</summary>
    Composite,
    /// <summary>A declared material mixture; its composition is represented separately.</summary>
    Mixture,
    /// <summary>An explicitly fictional material with illustrative, not empirical, identity evidence.</summary>
    Fictional,
    /// <summary>A material whose more specific identity class has not been assigned.</summary>
    Other
}

/// <summary>
/// Stable, provenance-bearing identity for a physical or explicitly fictional material.
/// This is an identity record only: it does not supply composition, properties, or a constitutive law.
/// </summary>
/// <remarks>
/// Chemical-element identity is linked only for elemental substances. Mixture composition is represented
/// by <see cref="MaterialMixtureDefinition"/>; property facts are represented separately by
/// <see cref="MaterialPropertyDefinition"/> or <see cref="global::TheSingularityWorkshop.Physics.Chemistry.PropertyValueRecord"/>.
/// Fictional materials must be marked illustrative and cannot masquerade as chemical elements.
/// </remarks>
public sealed record MaterialDefinition(
    string MaterialId,
    string DisplayName,
    string Version,
    MaterialIdentityKind Kind,
    string SourceId,
    string SourceVersion,
    string SourceReference,
    string LicenseId,
    PropertyEvidenceStatus EvidenceStatus,
    ChemicalElementDefinition? ChemicalElement = null,
    string? Description = null)
{
    /// <summary>Whether identity, classification, source attribution, and optional element linkage are valid.</summary>
    public bool IsValid
    {
        get
        {
            var identityIsValid =
                !string.IsNullOrWhiteSpace(MaterialId) &&
                !string.IsNullOrWhiteSpace(DisplayName) &&
                !string.IsNullOrWhiteSpace(Version) &&
                Enum.IsDefined(Kind) &&
                !string.IsNullOrWhiteSpace(SourceId) &&
                !string.IsNullOrWhiteSpace(SourceVersion) &&
                !string.IsNullOrWhiteSpace(SourceReference) &&
                !string.IsNullOrWhiteSpace(LicenseId) &&
                Enum.IsDefined(EvidenceStatus);

            var elementLinkIsValid = Kind switch
            {
                MaterialIdentityKind.ElementalSubstance =>
                    ChemicalElement is not null && ChemicalElement.IsValid,
                _ => ChemicalElement is null
            };

            var fictionalEvidenceIsValid =
                Kind != MaterialIdentityKind.Fictional ||
                EvidenceStatus == PropertyEvidenceStatus.Illustrative;

            return identityIsValid && elementLinkIsValid && fictionalEvidenceIsValid;
        }
    }

    /// <summary>Throws when the material identity or its evidence classification is inconsistent.</summary>
    public void EnsureValid()
    {
        if (!IsValid)
            throw new ArgumentException(
                "Material identity, kind, provenance, or chemical-element linkage is invalid.",
                nameof(MaterialDefinition));
    }
}
