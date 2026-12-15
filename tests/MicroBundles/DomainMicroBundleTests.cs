using TheSingularityWorkshop.Physics.MicroBundles.Combustion;
using TheSingularityWorkshop.Physics.MicroBundles.Hydrodynamics;
using TheSingularityWorkshop.Physics.Combustion;
using TheSingularityWorkshop.Physics.Hydrodynamics;
using Xunit;

namespace TheSingularityWorkshop.Physics.MicroBundles.Tests;

public sealed class DomainMicroBundleTests
{
    [Fact]
    public void BathymetricWaterProviderCreatesAndAdvancesConservativeBasin()
    {
        var provider = new BathymetricShallowWater2DMicroBundle();
        var basin = provider.CreateBasin(
            3, 3, 1d, 1d, 0.001d,
            [1d, 1d, 1d, 1d, 1.1d, 1d, 1d, 1d, 1d],
            new double[9]);
        var initialVolume = basin.WaterVolume;

        provider.Advance(basin);

        Assert.Equal(1, basin.StepCount);
        Assert.Equal(initialVolume, basin.WaterVolume, 10);
        Assert.NotEqual(1.1d, basin.SampleDepth(1, 1));
        Assert.Equal("physics.hydrodynamics.bathymetric-shallow-water-2d.v1",
            provider.Descriptor.Providers.Single().Id);
    }

    [Fact]
    public void BathymetricWaterProviderAppliesRainfallWithoutAdvancingPhysicalTime()
    {
        var provider = new BathymetricShallowWater2DMicroBundle();
        var basin = provider.CreateBasin(
            2, 2, 2d, 3d, 0.005d,
            [0.2d, 0d, 0.1d, 0d],
            [0d, 0.2d, 0d, 0.2d]);
        var initialVolume = basin.WaterVolume;
        var rainfall = new RainfallRateField2D(2, 2, [0.001d, 0.002d, 0d, 0.004d]);

        provider.ApplyRainfall(basin, rainfall, 10d);

        Assert.Equal(0.21d, basin.SampleDepth(0, 0), 12);
        Assert.Equal(0.02d, basin.SampleDepth(1, 0), 12);
        Assert.Equal(initialVolume + 0.42d, basin.WaterVolume, 12);
        Assert.Equal(0, basin.StepCount);
        Assert.Equal(0d, basin.SimulationTime);
    }

    [Fact]
    public void SurfaceCombustionProviderDelegatesFuelOxygenAndHeatAccounting()
    {
        var provider = new SurfaceCombustionSimulationMicroBundle();
        var cell = new SurfaceCombustionCellState(
            "torch-cell", "material:illustrative-fuel", 0.01d,
            0.1d, 0.1d, 100d, 0d, 0d, 1d);
        var parameters = new SurfaceCombustionCellParameters(
            0.01d, 1d, 1000d, 305d, 10d, 300d);
        var result = provider.Step(
            [cell],
            new Dictionary<string, SurfaceCombustionCellParameters> { ["torch-cell"] = parameters },
            [], [], [], 1d);

        var final = Assert.Single(result.FinalCells);
        Assert.Equal(0.09d, final.FuelMassKilograms, 12);
        Assert.Equal(0.09d, final.OxygenMassKilograms, 12);
        Assert.Equal(110d, final.ThermalEnergyJoules, 12);
        Assert.Equal(0.01d, result.Combustion.TotalFuelConsumedKilograms, 12);
        Assert.Equal(10d, result.Combustion.TotalHeatReleasedJoules, 12);
        Assert.Equal("physics.combustion.surface-simulation-step.v1",
            provider.Descriptor.Providers.Single().Id);
    }

    [Fact]
    public void DomainBundlesHaveDistinctStableIdentitiesAndNoHostDependencies()
    {
        var water = new BathymetricShallowWater2DMicroBundle();
        var fire = new SurfaceCombustionSimulationMicroBundle();

        Assert.Equal(5209UL, water.Id);
        Assert.Equal(5210UL, fire.Id);
        Assert.Empty(water.Dependencies);
        Assert.Empty(fire.Dependencies);
        Assert.Equal("0.1.0-alpha.1", water.Descriptor.Version);
        Assert.Equal("0.1.0-alpha.1", fire.Descriptor.Version);
    }
}
