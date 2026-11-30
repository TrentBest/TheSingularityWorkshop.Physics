using TheSingularityWorkshop.Physics.Astronomy;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Aerodynamics;

/// <summary>Samples a radial planetary atmosphere and converts it into flight-step boundary conditions.</summary>
/// <remarks>
/// The planet is spherical and centered at a caller-supplied world-frame position. The vehicle
/// position and planet center must both be expressed in the same world frame and in metres.
/// Atmospheric wind is supplied by the caller in that same frame; this adapter does not invent
/// winds or infer rotation. Gravity points toward the planet center. The atmosphere remains the
/// well-mixed ideal-gas radial profile described by <see cref="PlanetaryAtmosphereDefinition"/>.
/// </remarks>
public static class PlanetaryFlightEnvironment
{
    /// <summary>Samples local atmospheric state and radial gravity at a world-space vehicle position.</summary>
    public static PlanetaryFlightEnvironmentSample Sample(
        PlanetaryAtmosphereDefinition atmosphere,
        Vector3d vehiclePositionMeters,
        Vector3d planetCenterPositionMeters,
        Vector3d localWindVelocityMetersPerSecond,
        double integrationStepMeters = 250d)
    {
        ArgumentNullException.ThrowIfNull(atmosphere);

        var planetRelativePosition = vehiclePositionMeters - planetCenterPositionMeters;
        var radiusFromCenter = planetRelativePosition.Magnitude;
        if (!double.IsFinite(radiusFromCenter) || radiusFromCenter <= 0d)
            throw new ArgumentOutOfRangeException(nameof(vehiclePositionMeters),
                "Vehicle position must be outside the exact planetary center.");

        var altitude = radiusFromCenter - atmosphere.PlanetRadiusMeters;
        if (altitude < 0d)
            throw new ArgumentOutOfRangeException(nameof(vehiclePositionMeters),
                "Vehicle position is below the spherical reference surface.");

        var atmosphericState = atmosphere.Sample(altitude, integrationStepMeters);
        var gravityDirection = -planetRelativePosition.Normalized();
        var gravityAcceleration = gravityDirection * atmosphericState.GravityMetersPerSecondSquared;

        return new PlanetaryFlightEnvironmentSample(
            atmosphericState,
            gravityAcceleration,
            localWindVelocityMetersPerSecond);
    }
}

/// <summary>Environmental boundary conditions sampled for one planetary flight state.</summary>
public sealed record PlanetaryFlightEnvironmentSample(
    PlanetaryAtmosphereSample Atmosphere,
    Vector3d GravityAccelerationMetersPerSecondSquared,
    Vector3d WindVelocityMetersPerSecond)
{
    /// <summary>Creates the explicit environmental input consumed by one flight dynamics step.</summary>
    public FlightDynamicsInput ToFlightDynamicsInput(double throttle)
    {
        var input = new FlightDynamicsInput(
            throttle,
            GravityAccelerationMetersPerSecondSquared,
            WindVelocityMetersPerSecond,
            Atmosphere.MassDensityKilogramsPerCubicMeter);
        if (!input.IsValid)
            throw new ArgumentOutOfRangeException(nameof(throttle),
                "Throttle must be finite and within [0, 1].");
        return input;
    }
}
