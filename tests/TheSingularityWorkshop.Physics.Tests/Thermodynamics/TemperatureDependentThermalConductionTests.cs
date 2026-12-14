using NUnit.Framework;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Thermodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Thermodynamics;

[TestFixture]
public sealed class TemperatureDependentThermalConductionTests
{
    [Test]
    public void Transfer_UsesIntegratedHeatCapacityAndConservesPairEnthalpy()
    {
        var firstCurve = CreateCurve("first-material");
        var secondCurve = CreateCurve("second-material");

        var result = TemperatureDependentThermalConduction.Transfer(
            firstCurve, 2d, 350d,
            secondCurve, 2d, 300d,
            CreateConductivity(),
            contactAreaSquareMeters: 1d,
            separationMeters: 1d,
            durationSeconds: 1d);

        Assert.That(result.ThermalConductanceWattsPerKelvin, Is.EqualTo(10d).Within(1e-12));
        Assert.That(result.EnergyTransferredFromFirstToSecondJoules, Is.EqualTo(500d).Within(1e-12));
        Assert.That(result.FirstBody.MaterialId, Is.EqualTo("first-material"));
        Assert.That(result.SecondBody.MaterialId, Is.EqualTo("second-material"));
        Assert.That(result.FirstBody.EvidenceSource, Is.EqualTo("unit-test-heat-capacity"));
        Assert.That(result.FirstBody.FinalTemperatureKelvin, Is.LessThan(350d));
        Assert.That(result.SecondBody.FinalTemperatureKelvin, Is.GreaterThan(300d));
        Assert.That(result.FirstBody.StoredEnthalpyChangeJoules, Is.EqualTo(-500d).Within(1e-6));
        Assert.That(result.SecondBody.StoredEnthalpyChangeJoules, Is.EqualTo(500d).Within(1e-6));
        Assert.That(result.EnergyBalanceResidualJoules, Is.EqualTo(0d).Within(1e-6));
    }

    [Test]
    public void Transfer_UsesSignedEnergyWhenSecondBodyIsHotter()
    {
        var result = TemperatureDependentThermalConduction.Transfer(
            CreateCurve("first"), 2d, 300d,
            CreateCurve("second"), 2d, 350d,
            CreateConductivity(),
            contactAreaSquareMeters: 1d,
            separationMeters: 1d,
            durationSeconds: 1d);

        Assert.That(result.EnergyTransferredFromFirstToSecondJoules, Is.EqualTo(-500d).Within(1e-12));
        Assert.That(result.FirstBody.FinalTemperatureKelvin, Is.GreaterThan(300d));
        Assert.That(result.SecondBody.FinalTemperatureKelvin, Is.LessThan(350d));
        Assert.That(result.EnergyBalanceResidualJoules, Is.EqualTo(0d).Within(1e-6));
    }

    [Test]
    public void Transfer_EqualInitialTemperaturesProducesZeroTransfer()
    {
        var result = TemperatureDependentThermalConduction.Transfer(
            CreateCurve("first"), 2d, 320d,
            CreateCurve("second"), 3d, 320d,
            CreateConductivity(),
            contactAreaSquareMeters: 1d,
            separationMeters: 1d,
            durationSeconds: 10d);

        Assert.That(result.EnergyTransferredFromFirstToSecondJoules, Is.EqualTo(0d));
        Assert.That(result.FirstBody.FinalTemperatureKelvin, Is.EqualTo(320d));
        Assert.That(result.SecondBody.FinalTemperatureKelvin, Is.EqualTo(320d));
        Assert.That(result.EnergyBalanceResidualJoules, Is.EqualTo(0d));
    }

    [Test]
    public void Transfer_RejectsIntervalThatWouldReverseThermalOrdering()
    {
        Assert.Throws<InvalidOperationException>(() =>
            TemperatureDependentThermalConduction.Transfer(
                CreateCurve("first"), 2d, 350d,
                CreateCurve("second"), 2d, 300d,
                CreateConductivity(),
                contactAreaSquareMeters: 1d,
                separationMeters: 1d,
                durationSeconds: 200d));
    }

    [Test]
    public void Transfer_RejectsTemperaturesOutsideHeatCapacityCurveRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TemperatureDependentThermalConduction.Transfer(
                CreateCurve("first"), 2d, 199d,
                CreateCurve("second"), 2d, 300d,
                CreateConductivity(),
                contactAreaSquareMeters: 1d,
                separationMeters: 1d,
                durationSeconds: 1d));
    }

    [Test]
    public void Transfer_RejectsConductivityOutsideItsValidityRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TemperatureDependentThermalConduction.Transfer(
                CreateCurve("first"), 2d, 350d,
                CreateCurve("second"), 2d, 300d,
                CreateConductivity() with { ValidMaximum = 340d },
                contactAreaSquareMeters: 1d,
                separationMeters: 1d,
                durationSeconds: 1d));
    }

    [Test]
    public void Transfer_RejectsInvalidMassGeometryAndConductivity()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TemperatureDependentThermalConduction.Transfer(
                CreateCurve("first"), 0d, 350d,
                CreateCurve("second"), 2d, 300d,
                CreateConductivity(),
                contactAreaSquareMeters: 1d,
                separationMeters: 1d,
                durationSeconds: 1d));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TemperatureDependentThermalConduction.Transfer(
                CreateCurve("first"), 2d, 350d,
                CreateCurve("second"), 2d, 300d,
                CreateConductivity(),
                contactAreaSquareMeters: 1d,
                separationMeters: 0d,
                durationSeconds: 1d));

        Assert.Throws<ArgumentException>(() =>
            TemperatureDependentThermalConduction.Transfer(
                CreateCurve("first"), 2d, 350d,
                CreateCurve("second"), 2d, 300d,
                CreateConductivity() with { Unit = "W/m" },
                contactAreaSquareMeters: 1d,
                separationMeters: 1d,
                durationSeconds: 1d));
    }

    private static TemperatureDependentHeatCapacity CreateCurve(string materialId) =>
        new(
            materialId,
            [
                new HeatCapacitySample(200d, 1_000d),
                new HeatCapacitySample(400d, 2_000d)
            ],
            PropertyEvidenceStatus.Illustrative,
            "unit-test-heat-capacity",
            "1",
            "Synthetic linear curve; not empirical material data.");

    private static MaterialPropertyDefinition CreateConductivity() =>
        new(
            MaterialId: "illustrative-solid",
            PropertyId: "thermal-conductivity",
            Value: 10d,
            Unit: "W/(m*K)",
            EvidenceStatus: PropertyEvidenceStatus.Illustrative,
            SourceId: "unit-test-conductivity",
            SourceVersion: "1",
            ValidityQuantity: "temperature",
            ValidityUnit: "K",
            ValidMinimum: 200d,
            ValidMaximum: 400d,
            ValidConditions: "Synthetic constant conductivity for the test interval.");
}
