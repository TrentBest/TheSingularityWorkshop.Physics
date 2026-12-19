using NUnit.Framework;
using TheSingularityWorkshop.Physics.Thermodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Thermodynamics;

[TestFixture]
public sealed class FixedTemperatureThermalBoundaryExchangeTests
{
    [Test]
    public void Transfer_HeatsBodyWithAnalyticalLumpedCapacitanceResponse()
    {
        var result = FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(400d, 10d), durationSeconds: 100d);

        var expectedFraction = 1d - Math.Exp(-1d);
        Assert.That(result.FinalBody.TemperatureKelvin,
            Is.EqualTo(300d + (100d * expectedFraction)).Within(1e-10));
        Assert.That(result.EnergyTransferredIntoBodyJoules,
            Is.EqualTo(100_000d * expectedFraction).Within(1e-8));
        Assert.That(result.BodySensibleEnergyChangeJoules,
            Is.EqualTo(result.EnergyTransferredIntoBodyJoules).Within(1e-8));
        Assert.That(result.BoundaryEnergyChangeJoules,
            Is.EqualTo(-result.EnergyTransferredIntoBodyJoules).Within(1e-8));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Transfer_CoolsBodyTowardColderReservoirWithoutCrossingIt()
    {
        var result = FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(350d), CreateBoundary(250d, 10d), durationSeconds: 100d);

        Assert.That(result.FinalBody.TemperatureKelvin, Is.GreaterThan(250d));
        Assert.That(result.FinalBody.TemperatureKelvin, Is.LessThan(350d));
        Assert.That(result.EnergyTransferredIntoBodyJoules, Is.LessThan(0d));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Transfer_ZeroConductanceLeavesBodyUnchanged()
    {
        var body = CreateBody(300d);
        var result = FixedTemperatureThermalBoundaryExchange.Transfer(
            body, CreateBoundary(400d, 0d), durationSeconds: 1_000d);

        Assert.That(result.FinalBody, Is.EqualTo(body));
        Assert.That(result.EnergyTransferredIntoBodyJoules, Is.Zero);
        Assert.That(result.ResidualJoules, Is.Zero);
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Transfer_EqualTemperaturesProduceNoExchange()
    {
        var body = CreateBody(300d);
        var result = FixedTemperatureThermalBoundaryExchange.Transfer(
            body, CreateBoundary(300d, 10d), durationSeconds: 100d);

        Assert.That(result.FinalBody, Is.EqualTo(body));
        Assert.That(result.EnergyTransferredIntoBodyJoules, Is.Zero);
    }

    [Test]
    public void Transfer_SmallExposureRemainsFiniteAndAccurate()
    {
        var result = FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(400d, 1e-5d), durationSeconds: 1d);

        Assert.That(result.EnergyTransferredIntoBodyJoules, Is.EqualTo(0.001d).Within(1e-10));
        Assert.That(result.FinalBody.TemperatureKelvin, Is.EqualTo(300.000001d).Within(1e-10));
        Assert.That(double.IsFinite(result.ResidualJoules), Is.True);
    }

    [Test]
    public void Transfer_LargeExposureApproachesReservoirAsymptotically()
    {
        var result = FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(400d, 1e6d), durationSeconds: 1_000d);

        Assert.That(result.FinalBody.TemperatureKelvin, Is.EqualTo(400d).Within(1e-12));
        Assert.That(result.EnergyTransferredIntoBodyJoules, Is.EqualTo(100_000d).Within(1e-8));
    }

    [Test]
    public void Transfer_LargeCoolingIntervalCanReachAbsoluteZeroWithoutReferenceEnergyCancellation()
    {
        var body = new LumpedThermalState(2d, 1d, 500d, 273.15d);
        var result = FixedTemperatureThermalBoundaryExchange.Transfer(
            body, CreateBoundary(0d, 1e6d), durationSeconds: 1_000d);

        Assert.That(result.FinalBody.TemperatureKelvin, Is.Zero);
        Assert.That(result.EnergyTransferredIntoBodyJoules, Is.EqualTo(-1_000d).Within(1e-9));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Transfer_IsDeterministicAndPreservesBoundaryProvenance()
    {
        var body = CreateBody(300d);
        var boundary = CreateBoundary(400d, 10d);
        var first = FixedTemperatureThermalBoundaryExchange.Transfer(body, boundary, 100d);
        var second = FixedTemperatureThermalBoundaryExchange.Transfer(body, boundary, 100d);

        Assert.That(second, Is.EqualTo(first));
        Assert.That(first.Boundary.ModelId, Is.EqualTo("physics.thermal.fixed-temperature-boundary"));
        Assert.That(first.Boundary.ModelVersion, Is.EqualTo("1"));
        Assert.That(first.Boundary.EvidenceId, Is.EqualTo("tests.fixed-temperature-boundary.analytical"));
    }

    [Test]
    public void Transfer_RejectsInvalidBodyBoundaryDurationAndTolerance()
    {
        var validBoundary = CreateBoundary(400d, 10d);
        Assert.Throws<ArgumentException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            default, validBoundary, 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(-1d, 10d), 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(double.NaN, 10d), 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(double.PositiveInfinity, 10d), 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(400d, -1d), 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(400d, double.NaN), 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), CreateBoundary(400d, double.PositiveInfinity), 1d));
        Assert.Throws<ArgumentException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), validBoundary with { ModelId = " " }, 1d));
        Assert.Throws<ArgumentException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), validBoundary with { EvidenceId = "" }, 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), validBoundary, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), validBoundary, double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), validBoundary, 1d, double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            CreateBody(300d), validBoundary, 1d, -1d));
    }

    [Test]
    public void Transfer_RejectsUnrepresentableEnergyExchange()
    {
        var body = new LumpedThermalState(1e150d, 300d, 1e150d, 0d);
        var boundary = CreateBoundary(1e308d, 1e300d);

        Assert.That(body.IsValid, Is.True);
        Assert.Throws<OverflowException>(() => FixedTemperatureThermalBoundaryExchange.Transfer(
            body, boundary, 1d));
    }

    private static LumpedThermalState CreateBody(double temperatureKelvin) =>
        new(2d, temperatureKelvin, 500d, 273.15d);

    private static FixedTemperatureThermalBoundary CreateBoundary(
        double temperatureKelvin, double conductance) =>
        new(
            temperatureKelvin,
            conductance,
            "physics.thermal.fixed-temperature-boundary",
            "1",
            "tests.fixed-temperature-boundary.analytical");
}
