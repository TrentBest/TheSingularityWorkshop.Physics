using NUnit.Framework;
using TheSingularityWorkshop.Physics.Thermodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Thermodynamics;

[TestFixture]
public sealed class ThermalRadiationTests
{
    [Test]
    public void CalculateParallelSurfaceExchange_TransfersEnergyFromHotterSurfaceToColderSurface()
    {
        var result = Calculate(firstTemperature: 400d, secondTemperature: 300d);

        Assert.That(result.NetPowerFromFirstToSecondWatts, Is.GreaterThan(0d));
        Assert.That(result.EffectiveEmissivityFraction, Is.EqualTo(1d / (2d / 0.8d - 1d)).Within(1e-15));
        Assert.That(result.FirstSurfaceId, Is.EqualTo("hull.outer"));
        Assert.That(result.SecondSurfaceId, Is.EqualTo("environment.inner"));
    }

    [Test]
    public void CalculateParallelSurfaceExchange_ReversesSignWhenSurfaceTemperaturesReverse()
    {
        var forward = Calculate(firstTemperature: 400d, secondTemperature: 300d);
        var reverse = Calculate(firstTemperature: 300d, secondTemperature: 400d);

        Assert.That(reverse.NetPowerFromFirstToSecondWatts,
            Is.EqualTo(-forward.NetPowerFromFirstToSecondWatts).Within(1e-12));
    }

    [Test]
    public void CalculateParallelSurfaceExchange_UsesBlackbodyStefanBoltzmannLimit()
    {
        var result = ThermalRadiation.CalculateParallelSurfaceExchange(
            "surface.a", "surface.b", 400d, 300d, 1d, 1d, 2d);
        var expected = ThermalRadiation.StefanBoltzmannConstantWattsPerSquareMeterKelvinFourth
            * 2d * (Math.Pow(400d, 4d) - Math.Pow(300d, 4d));

        Assert.That(result.EffectiveEmissivityFraction, Is.EqualTo(1d));
        Assert.That(result.NetPowerFromFirstToSecondWatts, Is.EqualTo(expected).Within(1e-10));
    }

    [Test]
    public void CalculateParallelSurfaceExchange_EqualTemperaturesProduceZeroNetPower()
    {
        var result = Calculate(firstTemperature: 250d, secondTemperature: 250d);

        Assert.That(result.NetPowerFromFirstToSecondWatts, Is.Zero);
    }

    [TestCase(0d, 0.8d)]
    [TestCase(0.8d, 0d)]
    public void CalculateParallelSurfaceExchange_PerfectlyReflectiveSurfaceBlocksNetAbsorptiveExchange(
        double firstEmissivity,
        double secondEmissivity)
    {
        var result = ThermalRadiation.CalculateParallelSurfaceExchange(
            "surface.a", "surface.b", 500d, 100d,
            firstEmissivity, secondEmissivity, 1d);

        Assert.That(result.EffectiveEmissivityFraction, Is.Zero);
        Assert.That(result.NetPowerFromFirstToSecondWatts, Is.Zero);
    }

    [Test]
    public void CalculateParallelSurfaceExchange_RejectsIdenticalSurfaceIdentities()
    {
        Assert.Throws<ArgumentException>(() => ThermalRadiation.CalculateParallelSurfaceExchange(
            "same", "same", 300d, 200d, 0.8d, 0.8d, 1d));
    }

    [Test]
    public void CalculateParallelSurfaceExchange_RejectsInvalidTemperaturesEmissivitiesAndArea()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(firstTemperature: -1d, secondTemperature: 300d));
        Assert.Throws<ArgumentOutOfRangeException>(() => Calculate(firstTemperature: double.NaN, secondTemperature: 300d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ThermalRadiation.CalculateParallelSurfaceExchange("a", "b", 300d, 200d, 1.01d, 0.8d, 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ThermalRadiation.CalculateParallelSurfaceExchange("a", "b", 300d, 200d, 0.8d, 0.8d, 0d));
    }

    [Test]
    public void CalculateParallelSurfaceExchange_RejectsOverflowedFourthPower()
    {
        Assert.Throws<ArithmeticException>(() =>
            ThermalRadiation.CalculateParallelSurfaceExchange(
                "a", "b", double.MaxValue, 1d, 0.8d, 0.8d, 1d));
    }

    private static ThermalRadiationExchangeSample Calculate(
        double firstTemperature,
        double secondTemperature) =>
        ThermalRadiation.CalculateParallelSurfaceExchange(
            "hull.outer", "environment.inner",
            firstTemperature, secondTemperature,
            0.8d, 0.8d, 1d);
}
