using NUnit.Framework;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class BristleCantileverTests
{
    private static BristleCantilever.Definition Definition(
        double maximumRatio = 0.5d,
        double length = 0.1d,
        double flexuralRigidity = 0.02d) =>
        new("bristle:fixture", length, flexuralRigidity, maximumRatio,
            PropertyEvidenceStatus.Illustrative, "fixture:bristle-cantilever", "1",
            "Illustrative analytical fixture only; not a measured brush filament.");

    [Test]
    public void Solve_TransverseTipLoadMatchesEulerBernoulliCantileverSolution()
    {
        var response = BristleCantilever.Solve(
            Definition(),
            new Vector3d(1d, 0d, 0d),
            new Vector3d(0d, 2d, 0d));

        Assert.That(response.TransverseTipForceNewtons, Is.EqualTo(new Vector3d(0d, 2d, 0d)));
        Assert.That(response.TipDeflectionMeters.X, Is.EqualTo(0d));
        Assert.That(response.TipDeflectionMeters.Y, Is.EqualTo(1d / 30d).Within(1e-14));
        Assert.That(response.RootBendingMomentNewtonMeters, Is.EqualTo(new Vector3d(0d, 0d, 0.2d)));
        Assert.That(response.StrainEnergyJoules, Is.EqualTo(1d / 30d).Within(1e-14));
        Assert.That(response.DeflectionToLengthRatio, Is.EqualTo(1d / 3d).Within(1e-14));
    }

    [Test]
    public void Solve_AxialForceComponentDoesNotCreateBending()
    {
        var response = BristleCantilever.Solve(
            Definition(),
            new Vector3d(1d, 0d, 0d),
            new Vector3d(8d, 0d, 0d));

        Assert.That(response.TransverseTipForceNewtons, Is.EqualTo(Vector3d.Zero));
        Assert.That(response.TipDeflectionMeters, Is.EqualTo(Vector3d.Zero));
        Assert.That(response.RootBendingMomentNewtonMeters, Is.EqualTo(Vector3d.Zero));
        Assert.That(response.StrainEnergyJoules, Is.EqualTo(0d));
    }

    [Test]
    public void Solve_RemovesAxialComponentAndPreservesTransverseResponse()
    {
        var response = BristleCantilever.Solve(
            Definition(),
            new Vector3d(1d, 0d, 0d),
            new Vector3d(8d, 2d, 0d));

        Assert.That(response.TransverseTipForceNewtons, Is.EqualTo(new Vector3d(0d, 2d, 0d)));
        Assert.That(response.TipDeflectionMeters.Y, Is.EqualTo(1d / 30d).Within(1e-14));
    }

    [Test]
    public void Solve_RejectsResponseOutsideDeclaredLinearDeflectionRange()
    {
        Assert.Throws<InvalidOperationException>(() =>
            BristleCantilever.Solve(Definition(maximumRatio: 0.1d),
                new Vector3d(1d, 0d, 0d), new Vector3d(0d, 2d, 0d)));
    }

    [Test]
    public void Solve_RejectsNonUnitAxis()
    {
        Assert.Throws<ArgumentException>(() =>
            BristleCantilever.Solve(Definition(),
                new Vector3d(2d, 0d, 0d), new Vector3d(0d, 1d, 0d)));
    }

    [Test]
    public void Definition_RejectsInvalidPhysicalPropertiesAndMissingProvenance()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Definition(length: 0d).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => Definition(flexuralRigidity: double.NaN).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => Definition(maximumRatio: 0d).Validate());

        var missingSource = Definition() with { SourceId = " " };
        Assert.Throws<ArgumentException>(() => missingSource.Validate());

        var undefinedEvidence = Definition() with { EvidenceStatus = (PropertyEvidenceStatus)999 };
        Assert.Throws<ArgumentOutOfRangeException>(() => undefinedEvidence.Validate());
    }
}
