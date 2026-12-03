using NUnit.Framework;
using TheSingularityWorkshop.Physics.Materials;

namespace TheSingularityWorkshop.Physics.Tests.Materials;

[TestFixture]
public sealed class MaterialMixtureDefinitionTests
{
    [Test]
    public void Constructor_AcceptsExplicitMassCompositionAndCanonicalizesConstituents()
    {
        var mixture = Create(
        [
            new MaterialMixtureConstituent("material:vehicle", MaterialConstituentRole.Vehicle, 0.35d),
            new MaterialMixtureConstituent("material:pigment", MaterialConstituentRole.Pigment, 0.65d)
        ]);

        Assert.That(mixture.MaterialId, Is.EqualTo("paint:example-red"));
        Assert.That(mixture.FractionBasis, Is.EqualTo(MaterialCompositionFractionBasis.Mass));
        Assert.That(mixture.EvidenceStatus, Is.EqualTo(PropertyEvidenceStatus.Illustrative));
        Assert.That(mixture.Constituents.Select(item => item.MaterialId),
            Is.EqualTo(new[] { "material:pigment", "material:vehicle" }));
        Assert.That(mixture.Constituents.Sum(item => item.Fraction), Is.EqualTo(1d).Within(1e-12));
    }

    [TestCase(MaterialCompositionFractionBasis.Mass)]
    [TestCase(MaterialCompositionFractionBasis.Mole)]
    [TestCase(MaterialCompositionFractionBasis.Volume)]
    public void Constructor_RequiresOneExplicitFractionBasis(MaterialCompositionFractionBasis basis)
    {
        var mixture = Create(
        [
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Component, 0.25d),
            new MaterialMixtureConstituent("material:b", MaterialConstituentRole.Component, 0.75d)
        ], basis);

        Assert.That(mixture.FractionBasis, Is.EqualTo(basis));
    }

    [TestCase(0.4d, 0.5d)]
    [TestCase(0.6d, 0.5d)]
    public void Constructor_RejectsFractionsThatDoNotSumToOne(double first, double second)
    {
        Assert.Throws<ArgumentException>(() => Create(
        [
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Component, first),
            new MaterialMixtureConstituent("material:b", MaterialConstituentRole.Component, second)
        ]));
    }

    [Test]
    public void Constructor_AcceptsFractionSumWithinDeclaredTolerance()
    {
        var mixture = Create(
        [
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Component, 0.5d),
            new MaterialMixtureConstituent("material:b", MaterialConstituentRole.Component,
                0.5d + MaterialMixtureDefinition.FractionSumTolerance / 2d)
        ]);

        Assert.That(mixture.Constituents, Has.Count.EqualTo(2));
    }

    [Test]
    public void Constructor_RejectsDuplicateConstituentIdentities()
    {
        Assert.Throws<ArgumentException>(() => Create(
        [
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Pigment, 0.4d),
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Filler, 0.6d)
        ]));
    }

    [TestCase(0d)]
    [TestCase(-0.1d)]
    [TestCase(1.1d)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void Constructor_RejectsInvalidFractions(double fraction)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Create(
        [
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Component, fraction),
            new MaterialMixtureConstituent("material:b", MaterialConstituentRole.Component, 1d - fraction)
        ]));
    }

    [Test]
    public void Constructor_RejectsSingleConstituentAndUnknownEnums()
    {
        Assert.Throws<ArgumentException>(() => Create(
        [
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Component, 1d)
        ]));

        Assert.Throws<ArgumentOutOfRangeException>(() => Create(
        [
            new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Component, 0.5d),
            new MaterialMixtureConstituent("material:b", MaterialConstituentRole.Component, 0.5d)
        ], (MaterialCompositionFractionBasis)999));
    }

    [Test]
    public void Constituents_AreDefensivelyCopiedAndExposedReadOnly()
    {
        var input = new List<MaterialMixtureConstituent>
        {
            new("material:a", MaterialConstituentRole.Pigment, 0.25d),
            new("material:b", MaterialConstituentRole.Binder, 0.75d)
        };

        var mixture = Create(input);
        input.Clear();

        Assert.That(mixture.Constituents, Has.Count.EqualTo(2));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<MaterialMixtureConstituent>)mixture.Constituents).Add(
                new MaterialMixtureConstituent("material:c", MaterialConstituentRole.Additive, 0.1d)));
    }

    [Test]
    public void Constructor_RequiresCompositionProvenanceAndValidityConditions()
    {
        Assert.Throws<ArgumentException>(() => new MaterialMixtureDefinition(
            "paint:example", "1", MaterialCompositionFractionBasis.Mass,
            [
                new MaterialMixtureConstituent("material:a", MaterialConstituentRole.Component, 0.5d),
                new MaterialMixtureConstituent("material:b", MaterialConstituentRole.Component, 0.5d)
            ],
            (PropertyEvidenceStatus)999, "fixture", "1", "test conditions"));
    }

    private static MaterialMixtureDefinition Create(
        IReadOnlyList<MaterialMixtureConstituent> constituents,
        MaterialCompositionFractionBasis basis = MaterialCompositionFractionBasis.Mass) =>
        new(
            "paint:example-red",
            "1",
            basis,
            constituents,
            PropertyEvidenceStatus.Illustrative,
            "physics.painting-fixture",
            "1",
            "Illustrative test composition only; not an empirical paint formulation.");
}
