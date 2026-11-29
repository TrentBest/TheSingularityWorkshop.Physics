using NUnit.Framework;
using TheSingularityWorkshop.Physics.Aerodynamics;
using TheSingularityWorkshop.Physics.Astronomy;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Aerodynamics;

[TestFixture]
public sealed class AtmosphericEntryLoadsTests
{
    private static PlanetaryAtmosphereSample Atmosphere(double density) => new(
        20_000d, 9d, 220d, 5_000d, density, 1e24d, 0.029d, 7_000d, []);

    [Test]
    public void Calculate_UsesLocalDensityAndRelativeVelocityForLoads()
    {
        var result = AtmosphericEntryLoads.Calculate(
            Atmosphere(0.1d),
            new Vector3d(1_000d, 0d, 0d),
            new Vector3d(100d, 0d, 0d),
            dragCoefficient: 1.2d,
            referenceAreaSquareMeters: 10d,
            noseRadiusMeters: 2d,
            heatingCoefficient: 1e-4d);

        Assert.That(result.RelativeAirSpeedMetersPerSecond, Is.EqualTo(900d));
        Assert.That(result.DynamicPressurePascals, Is.EqualTo(40_500d));
        Assert.That(result.DragForceNewtons.X, Is.LessThan(0d));
        Assert.That(result.EstimatedConvectiveHeatFluxWattsPerSquareMeter, Is.GreaterThan(0d));
    }

    [Test]
    public void Calculate_ZeroRelativeAirSpeedProducesNoAerodynamicLoads()
    {
        var velocity = new Vector3d(500d, 0d, 0d);
        var result = AtmosphericEntryLoads.Calculate(
            Atmosphere(1d), velocity, velocity, 1d, 10d, 1d, 1e-4d);

        Assert.That(result.DynamicPressurePascals, Is.Zero);
        Assert.That(result.DragForceNewtons, Is.EqualTo(Vector3d.Zero));
        Assert.That(result.EstimatedConvectiveHeatFluxWattsPerSquareMeter, Is.Zero);
    }

    [Test]
    public void Calculate_RejectsInvalidGeometryAndHeatingInputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AtmosphericEntryLoads.Calculate(
            Atmosphere(1d), Vector3d.Zero, Vector3d.Zero, 1d, 1d, 0d, 1d));
    }
}
