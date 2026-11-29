using NUnit.Framework;
using TheSingularityWorkshop.Physics.Astronomy;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Astronomy;

[TestFixture]
public sealed class PlanetaryStellarIrradianceTests
{
    [Test]
    public void Irradiance_FollowsInverseSquareDistance()
    {
        var star = new StellarRadiationSource("reference-star", 3.828e26d);
        var near = star.IrradianceAtDistance(1.5e11d);
        var far = star.IrradianceAtDistance(3.0e11d);

        Assert.That(near / far, Is.EqualTo(4d).Within(1e-12d));
    }

    [Test]
    public void SurfaceSample_AppliesCosineAndDarkSideCutoff()
    {
        var star = new StellarRadiationSource("reference-star", 3.828e26d);
        var starPosition = Vector3d.Zero;
        var surfacePosition = new Vector3d(1.5e11d, 0d, 0d);

        var facing = PlanetaryStellarIrradiance.Sample(
            star, starPosition, surfacePosition, new Vector3d(-1d, 0d, 0d));
        var grazing = PlanetaryStellarIrradiance.Sample(
            star, starPosition, surfacePosition, new Vector3d(0d, 1d, 0d));
        var dark = PlanetaryStellarIrradiance.Sample(
            star, starPosition, surfacePosition, new Vector3d(1d, 0d, 0d));

        Assert.That(facing.IncidentSurfaceIrradianceWattsPerSquareMeter,
            Is.EqualTo(facing.TopOfAtmosphereIrradianceWattsPerSquareMeter).Within(1e-12d));
        Assert.That(grazing.IncidentSurfaceIrradianceWattsPerSquareMeter, Is.EqualTo(0d).Within(1e-12d));
        Assert.That(dark.IncidentSurfaceIrradianceWattsPerSquareMeter, Is.Zero);
    }

    [Test]
    public void Source_RejectsInvalidLuminosityAndDistance()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StellarRadiationSource("star", 0d));
        var star = new StellarRadiationSource("star", 1d);
        Assert.Throws<ArgumentOutOfRangeException>(() => star.IrradianceAtDistance(0d));
    }
}
