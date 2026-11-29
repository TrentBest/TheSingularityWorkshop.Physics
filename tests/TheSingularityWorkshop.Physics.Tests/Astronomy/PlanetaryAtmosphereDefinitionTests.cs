using NUnit.Framework;
using TheSingularityWorkshop.Physics.Astronomy;

namespace TheSingularityWorkshop.Physics.Tests.Astronomy;

[TestFixture]
public sealed class PlanetaryAtmosphereDefinitionTests
{
    private static PlanetaryAtmosphereDefinition EarthLike() => new(
        planetMassKilograms: 5.9722e24d,
        planetRadiusMeters: 6.371e6d,
        surfacePressurePascals: 101325d,
        surfaceTemperatureKelvin: 288.15d,
        composition:
        [
            new AtmosphericConstituent("nitrogen", 0.0280134d, 0.78084d),
            new AtmosphericConstituent("oxygen", 0.0319988d, 0.20946d),
            new AtmosphericConstituent("argon", 0.039948d, 0.00934d),
            new AtmosphericConstituent("carbon-dioxide", 0.0440095d, 0.00036d)
        ]);

    [Test]
    public void Sample_Surface_UsesPlanetMassAndRadiusForGravity()
    {
        var sample = EarthLike().Sample(0d);

        Assert.That(sample.GravityMetersPerSecondSquared, Is.EqualTo(9.82d).Within(0.03d));
        Assert.That(sample.PressurePascals, Is.EqualTo(101325d).Within(1e-9d));
        Assert.That(sample.TemperatureKelvin, Is.EqualTo(288.15d));
        Assert.That(sample.MassDensityKilogramsPerCubicMeter, Is.GreaterThan(1.1d).And.LessThan(1.3d));
        Assert.That(sample.MolecularNumberDensityPerCubicMeter, Is.GreaterThan(2.4e25d));
    }

    [Test]
    public void Sample_Altitude_ReducesGravityPressureAndDensity()
    {
        var atmosphere = EarthLike();
        var surface = atmosphere.Sample(0d);
        var highAltitude = atmosphere.Sample(10_000d);

        Assert.That(highAltitude.GravityMetersPerSecondSquared, Is.LessThan(surface.GravityMetersPerSecondSquared));
        Assert.That(highAltitude.PressurePascals, Is.LessThan(surface.PressurePascals));
        Assert.That(highAltitude.MassDensityKilogramsPerCubicMeter,
            Is.LessThan(surface.MassDensityKilogramsPerCubicMeter));
        Assert.That(highAltitude.AltitudeMeters, Is.EqualTo(10_000d));
    }

    [Test]
    public void Sample_IsDeterministicAcrossIntegrationStepChoicesWithinTolerance()
    {
        var atmosphere = EarthLike();
        var coarse = atmosphere.Sample(20_000d, 500d);
        var fine = atmosphere.Sample(20_000d, 100d);

        Assert.That(coarse.PressurePascals,
            Is.EqualTo(fine.PressurePascals).Within(0.02d));
        Assert.That(coarse.MassDensityKilogramsPerCubicMeter,
            Is.EqualTo(fine.MassDensityKilogramsPerCubicMeter).Within(1e-6d));
    }

    [Test]
    public void Constructor_RejectsInvalidCompositionAndPlanetaryInputs()
    {
        Assert.Throws<ArgumentException>(() => new PlanetaryAtmosphereDefinition(
            1d, 1d, 1d, 1d, [new AtmosphericConstituent("bad", 0.02d, 0.8d)]));
        Assert.Throws<ArgumentOutOfRangeException>(() => EarthLike().Sample(-1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => EarthLike().Sample(100d, 0d));
    }
}
