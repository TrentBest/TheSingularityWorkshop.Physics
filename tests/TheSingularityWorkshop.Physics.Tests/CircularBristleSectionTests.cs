using NUnit.Framework;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class CircularBristleSectionTests
{
    private const double PsiToPascals = 6894.757293168d;

    private static CircularBristleSection.Definition Definition(
        double diameterMeters = 0.000254d,
        double diameterTolerance = 0.07d,
        double modulusPascals = 450000d * PsiToPascals) =>
        new(
            "WYTEX-6.12",
            diameterMeters,
            diameterTolerance,
            new MaterialPropertyDefinition(
                "WYTEX-6.12",
                "tensile-modulus",
                modulusPascals,
                "Pa",
                PropertyEvidenceStatus.Sourced,
                "monahan-filaments.technical-bulletin",
                "WYTEX 6.12; 450 kpsi; 50% RH humidity-conditioning series",
                "relative-humidity",
                "%RH",
                50d,
                50d,
                "Two-week conditioning at 70°F and 50% RH; manufacturer-reported tensile modulus."),
            "monahan-filaments.nylon-product-page",
            "WYTEX 6.12 nominal diameter and average diameter tolerance",
            "Round Nylon 6.12 filament; circular-section approximation; selected diameter within published product range.");

    [Test]
    public void Evaluate_UsesCircularSectionAndConvertsSourcedModulusToFlexuralRigidity()
    {
        var result = CircularBristleSection.Evaluate(Definition());

        var diameter = 0.000254d;
        var diameterSquared = diameter * diameter;
        var expectedI = (Math.PI * diameterSquared * diameterSquared) / 64d;
        var expectedModulus = 450000d * PsiToPascals;

        Assert.That(result.CrossSectionAreaSquareMeters,
            Is.EqualTo(Math.PI * diameter * diameter / 4d).Within(1e-24d));
        Assert.That(result.SecondMomentOfAreaMetersToFourth,
            Is.EqualTo(expectedI).Within(1e-28d));
        Assert.That(result.TensileModulusPascals, Is.EqualTo(expectedModulus));
        Assert.That(result.FlexuralRigidityNewtonMetersSquared,
            Is.EqualTo(expectedModulus * expectedI).Within(1e-25d));
        Assert.That(result.ModulusEvidenceStatus, Is.EqualTo(PropertyEvidenceStatus.Sourced));
        Assert.That(result.DerivedFlexuralRigidityEvidenceStatus, Is.EqualTo(PropertyEvidenceStatus.Estimated));
        Assert.That(result.CalculationId, Is.EqualTo(CircularBristleSection.CalculationId));
    }

    [Test]
    public void Evaluate_PropagatesDiameterToleranceThroughFourthPower()
    {
        var result = CircularBristleSection.Evaluate(Definition());

        Assert.That(result.MinimumDiameterMeters, Is.EqualTo(0.000254d * 0.93d).Within(1e-18d));
        Assert.That(result.MaximumDiameterMeters, Is.EqualTo(0.000254d * 1.07d).Within(1e-18d));
        Assert.That(result.MinimumSecondMomentOfAreaMetersToFourth,
            Is.EqualTo(result.SecondMomentOfAreaMetersToFourth * Math.Pow(0.93d, 4d)).Within(1e-27d));
        Assert.That(result.MaximumSecondMomentOfAreaMetersToFourth,
            Is.EqualTo(result.SecondMomentOfAreaMetersToFourth * Math.Pow(1.07d, 4d)).Within(1e-27d));
        Assert.That(result.MinimumFlexuralRigidityNewtonMetersSquared,
            Is.LessThan(result.FlexuralRigidityNewtonMetersSquared));
        Assert.That(result.MaximumFlexuralRigidityNewtonMetersSquared,
            Is.GreaterThan(result.FlexuralRigidityNewtonMetersSquared));
    }

    [Test]
    public void Evaluate_PreservesDistinctModulusObservationProvenance()
    {
        var sourceProperty = Definition().TensileModulus with
        {
            Value = 480000d * PsiToPascals,
            SourceVersion = "WYTEX 6.12; 480 kpsi; initial-modulus method at 50% RH and 72°F",
            ValidConditions = "Initial-modulus method calculated from the first few percent of strain; 50% RH and 72°F. This is a separate test method from the two-week humidity-conditioning series."
        };
        var definition = Definition() with { TensileModulus = sourceProperty };

        var result = CircularBristleSection.Evaluate(definition);

        Assert.That(result.TensileModulusPascals, Is.EqualTo(480000d * PsiToPascals));
        Assert.That(result.ModulusSourceVersion, Is.EqualTo(sourceProperty.SourceVersion));
    }

    [Test]
    public void Definition_RejectsInvalidGeometryAndMismatchedEvidence()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CircularBristleSection.Evaluate(Definition(diameterMeters: 0d)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CircularBristleSection.Evaluate(Definition(diameterTolerance: 1d)));
        Assert.Throws<OverflowException>(() =>
            CircularBristleSection.Evaluate(Definition(diameterMeters: 1e-100d)));
        Assert.Throws<ArgumentException>(() =>
            CircularBristleSection.Evaluate(Definition() with
            {
                MaterialId = "OTHER-MATERIAL"
            }));
        Assert.Throws<ArgumentException>(() =>
            CircularBristleSection.Evaluate(Definition() with
            {
                TensileModulus = Definition().TensileModulus with { Unit = "kpsi" }
            }));
    }
}
