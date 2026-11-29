using TheSingularityWorkshop.Physics.Astronomy;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Aerodynamics;

/// <summary>First-order aerodynamic and convective-heating loads from a planetary atmosphere sample.</summary>
/// <remarks>
/// Dynamic pressure and drag use the sampled local mass density and vehicle velocity relative to
/// the local wind. Convective heat flux uses a caller-calibrated Sutton-Graves-style coefficient:
/// qDot = k * sqrt(rho / Rn) * v³. The coefficient carries the units and gas/geometry calibration
/// required by the chosen unit system. This is a bounded engineering approximation, not a
/// reacting-flow, shock-layer, radiation, ablation, or plasma-chemistry solver.
/// </remarks>
public static class AtmosphericEntryLoads
{
    /// <summary>Evaluates local dynamic pressure, drag force, and a stagnation-region convective heat-flux estimate.</summary>
    /// <param name="atmosphere">Local planetary atmosphere state.</param>
    /// <param name="vehicleVelocityMetersPerSecond">Vehicle velocity in the world frame.</param>
    /// <param name="windVelocityMetersPerSecond">Local atmospheric velocity in the same frame.</param>
    /// <param name="dragCoefficient">Dimensionless drag coefficient.</param>
    /// <param name="referenceAreaSquareMeters">Reference area in square metres.</param>
    /// <param name="noseRadiusMeters">Effective stagnation nose radius in metres.</param>
    /// <param name="heatingCoefficient">Calibrated coefficient for the selected gas, geometry, and unit convention.</param>
    public static AtmosphericEntryLoadSample Calculate(
        PlanetaryAtmosphereSample atmosphere,
        Vector3d vehicleVelocityMetersPerSecond,
        Vector3d windVelocityMetersPerSecond,
        double dragCoefficient,
        double referenceAreaSquareMeters,
        double noseRadiusMeters,
        double heatingCoefficient)
    {
        ArgumentNullException.ThrowIfNull(atmosphere);
        ValidateNonNegativeFinite(dragCoefficient, nameof(dragCoefficient));
        ValidateNonNegativeFinite(referenceAreaSquareMeters, nameof(referenceAreaSquareMeters));
        ValidatePositiveFinite(noseRadiusMeters, nameof(noseRadiusMeters));
        ValidateNonNegativeFinite(heatingCoefficient, nameof(heatingCoefficient));

        var relativeVelocity = vehicleVelocityMetersPerSecond - windVelocityMetersPerSecond;
        var speed = relativeVelocity.Magnitude;
        var density = atmosphere.MassDensityKilogramsPerCubicMeter;
        var dynamicPressure = 0.5d * density * speed * speed;
        var drag = AerodynamicDrag.CalculateForce(
            vehicleVelocityMetersPerSecond,
            windVelocityMetersPerSecond,
            density,
            dragCoefficient,
            referenceAreaSquareMeters);
        var heatFlux = heatingCoefficient * Math.Sqrt(density / noseRadiusMeters)
            * speed * speed * speed;

        if (!double.IsFinite(dynamicPressure) || !double.IsFinite(heatFlux))
            throw new ArithmeticException("Atmospheric entry load calculation exceeded the finite numeric range.");

        return new AtmosphericEntryLoadSample(
            speed, dynamicPressure, drag, heatFlux, atmosphere.TemperatureKelvin,
            atmosphere.PressurePascals, density);
    }

    private static void ValidatePositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }

    private static void ValidateNonNegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }
}

/// <summary>Atmospheric entry loads sampled at one vehicle state.</summary>
public sealed record AtmosphericEntryLoadSample(
    double RelativeAirSpeedMetersPerSecond,
    double DynamicPressurePascals,
    Vector3d DragForceNewtons,
    double EstimatedConvectiveHeatFluxWattsPerSquareMeter,
    double AtmosphericTemperatureKelvin,
    double AtmosphericPressurePascals,
    double AtmosphericDensityKilogramsPerCubicMeter);
