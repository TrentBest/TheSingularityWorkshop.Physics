using NUnit.Framework;
using TheSingularityWorkshop.Physics.Chemistry;
using TheSingularityWorkshop.Physics.Radiation;

namespace TheSingularityWorkshop.Physics.Tests.Radiation;

[TestFixture]
public sealed class GraySurfaceAbsorptionTests
{
    private const string MaterialId = "material:fixture/aluminium-panel";

    private static PropertyProvenance CreateSourceProvenance() =>
        new("fixture-source", "1", "fixture:incident-irradiance/lamp", "test-only", PropertyEvidenceClass.Illustrative);

    private static PropertyValueRecord CreateAbsorptance(
        double minimum = 0.25d,
        double maximum = 0.25d,
        PropertyValueStatus status = PropertyValueStatus.Known,
        string propertyId = GraySurfaceAbsorption.GrayAbsorptancePropertyId,
        string unit = GraySurfaceAbsorption.FractionUnit) =>
        new(
            MaterialId,
            propertyId,
            status,
            status == PropertyValueStatus.Known ? minimum : null,
            status == PropertyValueStatus.Known ? maximum : null,
            unit,
            new PropertyConditions(
                TemperatureKelvin: 293.15d,
                Phase: "solid",
                Notes: "Illustrative gray-band fixture; not measured material data."),
            0.01d,
            new PropertyProvenance(
                "physics-test-fixture",
                "1",
                "fixture:gray-absorptance/aluminium-panel",
                "test-only",
                PropertyEvidenceClass.Illustrative));

    private static GraySurfaceAbsorptionObservation Calculate(
        double irradiance = 1000d,
        double area = 2d,
        PropertyValueRecord? absorptance = null) =>
        GraySurfaceAbsorption.Calculate(
            "observation:absorption/001",
            "source:fixture/lamp",
            "source-revision:7",
            "surface:fixture/panel",
            MaterialId,
            42,
            irradiance,
            area,
            CreateSourceProvenance(),
            absorptance ?? CreateAbsorptance());

    [Test]
    public void Calculate_ProducesAbsorbedPowerFromIncidentIrradianceAndAbsorptance()
    {
        var result = Calculate();

        Assert.Multiple(() =>
        {
            Assert.That(result.ModelId, Is.EqualTo(GraySurfaceAbsorption.ModelId));
            Assert.That(result.IncidentPowerWatts, Is.EqualTo(2000d));
            Assert.That(result.MinimumAbsorbedPowerWatts, Is.EqualTo(500d));
            Assert.That(result.MaximumAbsorbedPowerWatts, Is.EqualTo(500d));
            Assert.That(result.SourceRevision, Is.EqualTo("source-revision:7"));
            Assert.That(result.LogicalTick, Is.EqualTo(42));
            Assert.That(result.AbsorptanceUncertainty, Is.EqualTo(0.01d));
            Assert.That(result.SourceProvenance.SourceId, Is.EqualTo("fixture-source"));
            Assert.That(result.AbsorptanceProvenance.EvidenceClass, Is.EqualTo(PropertyEvidenceClass.Illustrative));
        });
    }

    [Test]
    public void Calculate_PreservesAbsorptanceRangeAsAbsorbedPowerBounds()
    {
        var result = Calculate(absorptance: CreateAbsorptance(0.2d, 0.3d));

        Assert.That(result.MinimumAbsorbedPowerWatts, Is.EqualTo(400d));
        Assert.That(result.MaximumAbsorbedPowerWatts, Is.EqualTo(600d));
    }

    [Test]
    public void Calculate_ZeroIrradianceProducesZeroAbsorbedPower()
    {
        var result = Calculate(irradiance: 0d);

        Assert.That(result.IncidentPowerWatts, Is.Zero);
        Assert.That(result.MinimumAbsorbedPowerWatts, Is.Zero);
        Assert.That(result.MaximumAbsorbedPowerWatts, Is.Zero);
    }

    [TestCase(PropertyValueStatus.Unknown)]
    [TestCase(PropertyValueStatus.NotApplicable)]
    [TestCase(PropertyValueStatus.NotReportedBySource)]
    [TestCase(PropertyValueStatus.OmittedFromProfile)]
    [TestCase(PropertyValueStatus.OutOfModelRange)]
    public void Calculate_RejectsUnavailableAbsorptanceInsteadOfTreatingItAsZero(PropertyValueStatus status)
    {
        Assert.Throws<ArgumentException>(() =>
            Calculate(absorptance: CreateAbsorptance(status: status)));
    }

    [Test]
    public void Calculate_RejectsInvalidIncidentIrradianceProvenance()
    {
        Assert.Throws<ArgumentException>(() =>
            GraySurfaceAbsorption.Calculate(
                "observation", "source", "rev", "surface", MaterialId,
                0, 100d, 1d,
                new PropertyProvenance("", "1", "fixture:source", "test-only", PropertyEvidenceClass.Illustrative),
                CreateAbsorptance()));
    }

    [Test]
    public void Calculate_RejectsWrongPropertyIdentifierAndUnit()
    {
        Assert.Throws<ArgumentException>(() =>
            Calculate(absorptance: CreateAbsorptance(propertyId: "thermal.emissivity")));
        Assert.Throws<ArgumentException>(() =>
            Calculate(absorptance: CreateAbsorptance(unit: "percent")));
    }

    [TestCase(-0.01d, 0.5d)]
    [TestCase(0.2d, 1.01d)]
    public void Calculate_RejectsAbsorptanceOutsideUnitInterval(double minimum, double maximum)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Calculate(absorptance: CreateAbsorptance(minimum, maximum)));
    }

    [Test]
    public void Calculate_RejectsMaterialIdentityMismatch()
    {
        var fact = CreateAbsorptance() with { SubjectId = "material:other" };

        Assert.Throws<ArgumentException>(() => Calculate(absorptance: fact));
    }

    [Test]
    public void Calculate_RejectsInvalidIrradianceAreaAndTick()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(irradiance: -1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(irradiance: double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(area: 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(area: double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            GraySurfaceAbsorption.Calculate(
                "observation", "source", "rev", "surface", MaterialId,
                -1, 100d, 1d, CreateSourceProvenance(), CreateAbsorptance()));
    }

    [Test]
    public void Calculate_RejectsOverflowedPower()
    {
        Assert.Throws<ArithmeticException>(() =>
            Calculate(irradiance: double.MaxValue, area: 2d));
    }

    [Test]
    public void Calculate_RejectsMissingIdentities()
    {
        Assert.Throws<ArgumentException>(() =>
            GraySurfaceAbsorption.Calculate(
                "", "source", "rev", "surface", MaterialId, 0, 1d, 1d, CreateSourceProvenance(), CreateAbsorptance()));
    }
}
