using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Astronomy;

/// <summary>Configured isotropic stellar radiation source using bolometric luminosity.</summary>
/// <remarks>
/// This is a macroscopic radiation source, not a stellar interior or spectral solver.
/// Luminosity is an explicit input. The source is treated as isotropic and point-like;
/// finite-disc effects, spectral bands, variability, occultation, and radiative transfer
/// are separate models.
/// </remarks>
public sealed record StellarRadiationSource
{
    /// <summary>Stable source identity.</summary>
    public string StarId { get; }
    /// <summary>Bolometric luminosity in watts.</summary>
    public double LuminosityWatts { get; }

    /// <summary>Creates a point-source star with a stable identity and bolometric luminosity.</summary>
    /// <param name="starId">Stable identifier for the radiation source.</param>
    /// <param name="luminosityWatts">Bolometric luminosity in watts; must be finite and positive.</param>
    public StellarRadiationSource(string starId, double luminosityWatts)
    {
        if (string.IsNullOrWhiteSpace(starId))
            throw new ArgumentException("A stable star ID is required.", nameof(starId));
        if (!double.IsFinite(luminosityWatts) || luminosityWatts <= 0d)
            throw new ArgumentOutOfRangeException(nameof(luminosityWatts));
        StarId = starId;
        LuminosityWatts = luminosityWatts;
    }

    /// <summary>Returns bolometric irradiance at a distance from the source, in W/m².</summary>
    public double IrradianceAtDistance(double distanceMeters)
    {
        if (!double.IsFinite(distanceMeters) || distanceMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(distanceMeters));
        var irradiance = LuminosityWatts / (4d * Math.PI * distanceMeters * distanceMeters);
        if (!double.IsFinite(irradiance))
            throw new ArithmeticException("Stellar irradiance exceeded the finite numeric range.");
        return irradiance;
    }
}

/// <summary>Direct-beam stellar irradiance incident on a planetary surface element.</summary>
/// <param name="DistanceFromStarMeters">Distance from the point-source star.</param>
/// <param name="TopOfAtmosphereIrradianceWattsPerSquareMeter">Unattenuated irradiance normal to the beam.</param>
/// <param name="SurfaceIncidenceCosine">Clamped cosine of the angle between outward normal and direction to star.</param>
/// <param name="IncidentSurfaceIrradianceWattsPerSquareMeter">Direct-beam power per unit surface area before atmospheric effects.</param>
public readonly record struct SurfaceStellarIrradianceSample(
    double DistanceFromStarMeters,
    double TopOfAtmosphereIrradianceWattsPerSquareMeter,
    double SurfaceIncidenceCosine,
    double IncidentSurfaceIrradianceWattsPerSquareMeter);

/// <summary>Computes point-source stellar irradiance on a planetary surface element.</summary>
public static class PlanetaryStellarIrradiance
{
    /// <summary>
    /// Evaluates direct-beam irradiance using world-space positions in metres and an outward surface normal.
    /// The result is before atmospheric transmission, shadows, reflection, and absorption.
    /// </summary>
    public static SurfaceStellarIrradianceSample Sample(
        StellarRadiationSource star,
        Vector3d starPositionMeters,
        Vector3d surfacePositionMeters,
        Vector3d outwardSurfaceNormal)
    {
        ArgumentNullException.ThrowIfNull(star);
        var starToSurface = surfacePositionMeters - starPositionMeters;
        var distance = starToSurface.Magnitude;
        if (!double.IsFinite(distance) || distance <= 0d)
            throw new ArgumentOutOfRangeException(nameof(surfacePositionMeters),
                "The surface sample must not coincide with the star.");
        var normalMagnitude = outwardSurfaceNormal.Magnitude;
        if (normalMagnitude <= 0d)
            throw new ArgumentException("A non-zero outward surface normal is required.", nameof(outwardSurfaceNormal));

        var directionToStar = (-starToSurface).Normalized();
        var incidenceCosine = Math.Max(0d, outwardSurfaceNormal.Normalized().Dot(directionToStar));
        var topOfAtmosphere = star.IrradianceAtDistance(distance);
        return new SurfaceStellarIrradianceSample(
            distance, topOfAtmosphere, incidenceCosine, topOfAtmosphere * incidenceCosine);
    }
}
