using NUnit.Framework;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class CircularBristleCantileverIntegrationTests
{
    private const double PsiToPascals = 6894.757293168d;
    private const double InchesToMeters = 0.0254d;

    [Test]
    public void WytEx612AnalyticalCandidate_ComposesSourcedModulusSectionEstimateAndCantileverAcrossCutLengthTolerance()
    {
        var materialId = "WYTEX-6.12";
        var section = CircularBristleSection.Evaluate(
            new CircularBristleSection.Definition(
                materialId,
                NominalDiameterMeters: 0.010d * InchesToMeters,
                DiameterToleranceFraction: 0.07d,
                TensileModulus: new MaterialPropertyDefinition(
                    materialId,
                    "tensile-modulus",
                    450000d * PsiToPascals,
                    "Pa",
                    PropertyEvidenceStatus.Sourced,
                    "monahan-filaments.technical-bulletin",
                    "WYTEX 6.12; 450 kpsi; humidity-conditioning series",
                    "relative-humidity",
                    "%RH",
                    50d,
                    50d,
                    "Two-week conditioning at 70°F and 50% RH; manufacturer-reported tensile modulus."),
                GeometrySourceId: "monahan-filaments.nylon-product-page",
                GeometrySourceVersion: "WYTEX 6.12 nominal diameter and average diameter tolerance",
                GeometryValidConditions:
                    "Round Nylon 6.12; selected nominal diameter 0.010 in; average diameter tolerance ±7%; " +
                    "manufacturer-reported ovality 1.01–1.10 is not represented by the circular-section approximation."));

        Assert.That(section.ModulusEvidenceStatus, Is.EqualTo(PropertyEvidenceStatus.Sourced));
        Assert.That(section.DerivedFlexuralRigidityEvidenceStatus, Is.EqualTo(PropertyEvidenceStatus.Estimated));
        Assert.That(section.MinimumFlexuralRigidityNewtonMetersSquared,
            Is.LessThan(section.FlexuralRigidityNewtonMetersSquared));
        Assert.That(section.MaximumFlexuralRigidityNewtonMetersSquared,
            Is.GreaterThan(section.FlexuralRigidityNewtonMetersSquared));

        // The selected nominal cut length is 1.125 in. The manufacturer's ±1/16 in
        // cut-length tolerance gives this fixture an interval of 1.0625–1.1875 in.
        // All three lengths remain at or above the published 1 in minimum.
        var nominalLength = 1.125d * InchesToMeters;
        var cutLengthTolerance = (1d / 16d) * InchesToMeters;
        var lengths = new[]
        {
            nominalLength - cutLengthTolerance,
            nominalLength,
            nominalLength + cutLengthTolerance
        };

        // This is an illustrative numerical load for checking model composition,
        // not a measured brush load or a pressure-to-force conversion.
        var illustrativeTipForce = new Vector3d(0d, 1e-5d, 0d);
        var responses = new BristleCantilever.Response[lengths.Length];

        for (var index = 0; index < lengths.Length; index++)
        {
            var definition = new BristleCantilever.Definition(
                $"{materialId}:single-filament-analytical-fixture",
                lengths[index],
                section.FlexuralRigidityNewtonMetersSquared,
                MaximumDeflectionToLengthRatio: 0.05d,
                EvidenceStatus: section.DerivedFlexuralRigidityEvidenceStatus,
                SourceId: $"derived:{section.CalculationId}",
                SourceVersion: section.CalculationId,
                ValidConditions:
                    $"{section.ValidConditions}; nominal cut length 1.125 in ±1/16 in; " +
                    "single-filament static linear cantilever; illustrative tip force only.");

            responses[index] = BristleCantilever.Solve(
                definition,
                new Vector3d(1d, 0d, 0d),
                illustrativeTipForce);
        }

        Assert.That(responses[0].TipDeflectionMeters.Magnitude,
            Is.LessThan(responses[1].TipDeflectionMeters.Magnitude));
        Assert.That(responses[1].TipDeflectionMeters.Magnitude,
            Is.LessThan(responses[2].TipDeflectionMeters.Magnitude));
        Assert.That(responses.All(response =>
                response.DeflectionToLengthRatio <= 0.05d &&
                double.IsFinite(response.StrainEnergyJoules)),
            Is.True);
    }
}
