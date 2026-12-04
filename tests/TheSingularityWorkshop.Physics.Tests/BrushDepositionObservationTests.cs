using NUnit.Framework;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class BrushDepositionObservationTests
{
    private static MaterialMixtureDefinition MassMixture(
        MaterialCompositionFractionBasis basis = MaterialCompositionFractionBasis.Mass) =>
        new(
            "paint.blue.test",
            "fixture-1",
            basis,
            [
                new MaterialMixtureConstituent("pigment.blue", MaterialConstituentRole.Pigment, 0.2d),
                new MaterialMixtureConstituent("vehicle.water", MaterialConstituentRole.Vehicle, 0.8d)
            ],
            PropertyEvidenceStatus.Illustrative,
            "brush-deposition-test-fixture",
            "1",
            "Illustrative test composition only; not a real paint formulation.");

    private static BrushDepositionObservation Observation(
        double before = 0.010d,
        double after = 0.009d,
        MaterialMixtureDefinition? material = null) =>
        new(
            "deposit-0001",
            "brush-01",
            "contact-0042",
            "canvas-01",
            material ?? MassMixture(),
            new CoordinateFrame2d("canvas-01.local-metre"),
            new Vector2d(0.125d, 0.250d),
            before,
            after,
            12,
            0.2d,
            "brush-transfer.fixture",
            "1",
            PropertyEvidenceStatus.Illustrative,
            "brush-deposition-test-fixture",
            "1",
            "Accounting contract only; no empirical transfer law.");

    [Test]
    public void Constructor_DerivesDepositedMassFromBrushInventoryDifference()
    {
        var observation = Observation();

        Assert.That(observation.DepositedMassKilograms, Is.EqualTo(0.001d).Within(1e-15d));
        Assert.That(observation.BrushMassBeforeKilograms -
            observation.BrushMassAfterKilograms,
            Is.EqualTo(observation.DepositedMassKilograms));
    }

    [Test]
    public void GetConstituentMasses_UsesMassFractionsAndConservesDepositedMass()
    {
        var observation = Observation();

        var constituents = observation.GetConstituentMasses();

        Assert.That(constituents.Select(item => item.MaterialId),
            Is.EqualTo(new[] { "pigment.blue", "vehicle.water" }));
        Assert.That(constituents[0].MassKilograms, Is.EqualTo(0.0002d).Within(1e-15d));
        Assert.That(constituents[1].MassKilograms, Is.EqualTo(0.0008d).Within(1e-15d));
        Assert.That(constituents.Sum(item => item.MassKilograms),
            Is.EqualTo(observation.DepositedMassKilograms).Within(1e-15d));
    }

    [Test]
    public void Constructor_RejectsMoleOrVolumeBasisBecauseMassCannotBeDerived()
    {
        var mixture = MassMixture(MaterialCompositionFractionBasis.Mole);

        Assert.Throws<ArgumentException>(() => Observation(material: mixture));
    }

    [Test]
    public void Constructor_RejectsInvalidBrushInventory()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Observation(before: 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Observation(before: 0.01d, after: -0.001d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Observation(before: 0.01d, after: 0.01d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Observation(before: 0.01d, after: 0.011d));
    }

    [Test]
    public void Constructor_RejectsMissingIdentityAndInvalidTimeOrEvidence()
    {
        Assert.Throws<ArgumentException>(() => new BrushDepositionObservation(
            "", "brush", "contact", "canvas", MassMixture(),
            new CoordinateFrame2d("canvas.local"), new Vector2d(0d, 0d),
            1d, 0.5d, 0, 0d, "model", "1", PropertyEvidenceStatus.Illustrative,
            "source", "1", "fixture"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BrushDepositionObservation(
            "deposit", "brush", "contact", "canvas", MassMixture(),
            new CoordinateFrame2d("canvas.local"), new Vector2d(0d, 0d),
            1d, 0.5d, -1, 0d, "model", "1", PropertyEvidenceStatus.Illustrative,
            "source", "1", "fixture"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BrushDepositionObservation(
            "deposit", "brush", "contact", "canvas", MassMixture(),
            new CoordinateFrame2d("canvas.local"), new Vector2d(0d, 0d),
            1d, 0.5d, 0, double.NaN, "model", "1", PropertyEvidenceStatus.Illustrative,
            "source", "1", "fixture"));
    }

    [Test]
    public void Constructor_RejectsEmptySubstrateFrame()
    {
        Assert.Throws<ArgumentException>(() => new BrushDepositionObservation(
            "deposit", "brush", "contact", "canvas", MassMixture(),
            default, new Vector2d(0d, 0d),
            1d, 0.5d, 0, 0d, "model", "1", PropertyEvidenceStatus.Illustrative,
            "source", "1", "fixture"));
    }
}
