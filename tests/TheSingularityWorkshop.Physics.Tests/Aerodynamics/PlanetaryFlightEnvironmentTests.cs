using NUnit.Framework;
using TheSingularityWorkshop.Physics.Aerodynamics;
using TheSingularityWorkshop.Physics.Astronomy;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Aerodynamics;

[TestFixture]
public sealed class PlanetaryFlightEnvironmentTests
{
    private static PlanetaryAtmosphereDefinition EarthLike() => new(
        5.9722e24d, 6.371e6d, 101325d, 288.15d,
        [
            new AtmosphericConstituent("nitrogen", 0.0280134d, 0.78084d),
            new AtmosphericConstituent("oxygen", 0.0319988d, 0.20946d),
            new AtmosphericConstituent("argon", 0.039948d, 0.00934d),
            new AtmosphericConstituent("carbon-dioxide", 0.0440095d, 0.00036d)
        ]);

    [Test]
    public void Sample_MapsRadialPositionToAltitudeAndInwardGravity()
    {
        var atmosphere = EarthLike();
        var center = new Vector3d(100d, -50d, 25d);
        var position = center + new Vector3d(0d, 0d, atmosphere.PlanetRadiusMeters + 10_000d);
        var wind = new Vector3d(12d, 0d, -3d);

        var sample = PlanetaryFlightEnvironment.Sample(atmosphere, position, center, wind);
        var input = sample.ToFlightDynamicsInput(0.65d);

        Assert.Multiple(() =>
        {
            Assert.That(sample.Atmosphere.AltitudeMeters, Is.EqualTo(10_000d).Within(1e-8d));
            Assert.That(sample.GravityAccelerationMetersPerSecondSquared.X, Is.EqualTo(0d).Within(1e-12d));
            Assert.That(sample.GravityAccelerationMetersPerSecondSquared.Y, Is.EqualTo(0d).Within(1e-12d));
            Assert.That(sample.GravityAccelerationMetersPerSecondSquared.Z,
                Is.EqualTo(-sample.Atmosphere.GravityMetersPerSecondSquared).Within(1e-12d));
            Assert.That(input.WindVelocityMetersPerSecond, Is.EqualTo(wind));
            Assert.That(input.AirDensityKilogramsPerCubicMeter,
                Is.EqualTo(sample.Atmosphere.MassDensityKilogramsPerCubicMeter));
            Assert.That(input.Throttle, Is.EqualTo(0.65d));
            Assert.That(input.IsValid, Is.True);
        });
    }

    [Test]
    public void Sample_RejectsVehicleBelowSurfaceOrAtPlanetCenter()
    {
        var atmosphere = EarthLike();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanetaryFlightEnvironment.Sample(
                atmosphere, Vector3d.Zero, Vector3d.Zero, Vector3d.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanetaryFlightEnvironment.Sample(
                atmosphere, new Vector3d(1d, 0d, 0d), Vector3d.Zero, Vector3d.Zero));
        });
    }

    [Test]
    public void ToFlightDynamicsInput_RejectsInvalidThrottle()
    {
        var atmosphere = EarthLike();
        var position = new Vector3d(0d, 0d, atmosphere.PlanetRadiusMeters);
        var sample = PlanetaryFlightEnvironment.Sample(
            atmosphere, position, Vector3d.Zero, Vector3d.Zero);

        Assert.Throws<ArgumentOutOfRangeException>(() => sample.ToFlightDynamicsInput(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => sample.ToFlightDynamicsInput(1.1d));
    }
}
