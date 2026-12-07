using NUnit.Framework;
using TheSingularityWorkshop.Physics.Chemistry;
using TheSingularityWorkshop.Physics.Materials;

namespace TheSingularityWorkshop.Physics.Tests.Materials;

[TestFixture]
public sealed class MaterialDefinitionTests
{
    private static MaterialDefinition Create(MaterialIdentityKind kind = MaterialIdentityKind.Alloy) =>
        new(
            "material:workshop/test-alloy",
            "Test alloy",
            "1",
            kind,
            "workshop-test-fixture",
            "1",
            "fixture:material/test-alloy",
            "test-only",
            kind == MaterialIdentityKind.Fictional
                ? PropertyEvidenceStatus.Illustrative
                : PropertyEvidenceStatus.Sourced,
            kind == MaterialIdentityKind.ElementalSubstance
                ? new ChemicalElementDefinition(6, "C", "Carbon", "test-periodic-table", "1",
                    "fixture:element/6", "test-only")
                : null,
            "Test identity only; no physical properties are implied.");

    [Test]
    public void ValidMaterialIdentityDoesNotClaimPhysicalProperties()
    {
        var material = Create();

        Assert.That(material.IsValid, Is.True);
        Assert.DoesNotThrow(material.EnsureValid);
        Assert.That(material.ChemicalElement, Is.Null);
    }

    [Test]
    public void ElementalSubstanceRequiresAValidChemicalElementIdentity()
    {
        var material = Create(MaterialIdentityKind.ElementalSubstance);

        Assert.That(material.IsValid, Is.True);
        Assert.That(material.ChemicalElement!.Symbol, Is.EqualTo("C"));
    }

    [Test]
    public void NonElementMaterialCannotCarryChemicalElementIdentity()
    {
        var material = Create() with
        {
            ChemicalElement = new ChemicalElementDefinition(6, "C", "Carbon", "source", "1",
                "fixture:element/6", "test-only")
        };

        Assert.That(material.IsValid, Is.False);
        Assert.Throws<ArgumentException>(material.EnsureValid);
    }

    [Test]
    public void FictionalMaterialRequiresIllustrativeEvidence()
    {
        var material = Create(MaterialIdentityKind.Fictional);

        Assert.That(material.IsValid, Is.True);
        Assert.That((material with { EvidenceStatus = PropertyEvidenceStatus.Sourced }).IsValid, Is.False);
    }

    [Test]
    public void ElementalSubstanceRejectsMissingOrInvalidElementIdentity()
    {
        var missing = Create(MaterialIdentityKind.ElementalSubstance) with { ChemicalElement = null };
        var invalid = Create(MaterialIdentityKind.ElementalSubstance) with
        {
            ChemicalElement = new ChemicalElementDefinition(0, "C", "Carbon", "source", "1",
                "fixture:element/0", "test-only")
        };

        Assert.That(missing.IsValid, Is.False);
        Assert.That(invalid.IsValid, Is.False);
    }

    [Test]
    public void MissingSourceAttributionIsRejected()
    {
        var material = Create() with { SourceReference = "" };

        Assert.That(material.IsValid, Is.False);
    }

    [Test]
    public void UndefinedIdentityKindIsRejected()
    {
        var material = Create() with { Kind = (MaterialIdentityKind)999 };

        Assert.That(material.IsValid, Is.False);
    }
}
