namespace TheSingularityWorkshop.Physics.Aerodynamics;

/// <summary>Discrete gates in a planetary shuttle arrival profile.</summary>
public enum PlanetaryApproachPhase
{
    /// <summary>Descent from the initial orbital approach.</summary>
    OrbitalDescent,
    /// <summary>Passage into the atmosphere and its increasing aerodynamic loads.</summary>
    AtmosphericEntry,
    /// <summary>Transition through the cloud layer toward visual terrain references.</summary>
    CloudBreak,
    /// <summary>Acquisition of terrain-relative approach references.</summary>
    TerrainAcquisition,
    /// <summary>Controlled approach toward the landing area.</summary>
    FinalApproach,
    /// <summary>Touchdown gate; contact dynamics are handled separately.</summary>
    Touchdown
}

/// <summary>Authority permitted to issue flight guidance for the current step.</summary>
public enum FlightGuidanceAuthority
{
    /// <summary>Human pilot retains actuator authority.</summary>
    Manual,
    /// <summary>Guidance policy may issue bounded normalized commands.</summary>
    Autopilot
}

/// <summary>Non-actuating guidance disposition for the observed approach state.</summary>
public enum PlanetaryApproachDisposition
{
    /// <summary>Continue the current approach profile.</summary>
    Continue,
    /// <summary>Abort the approach and enter a separately implemented recovery procedure.</summary>
    AbortAndRecover,
    /// <summary>Profile reached its touchdown gate; this does not resolve physical contact.</summary>
    TouchdownReady
}

/// <summary>
/// One immutable observation for a planetary approach guidance evaluation.
/// Distances are metres, speeds metres/second, dynamic pressure pascals, and heat flux watts/square metre.
/// Errors are signed in the caller's declared local approach frame: positive lateral is starboard;
/// positive vertical is above the target glide-path reference.
/// </summary>
public sealed record PlanetaryApproachObservation(
    double ProgressPercent,
    double LateralErrorMeters,
    double VerticalErrorMeters,
    double CorridorHalfWidthMeters,
    double CorridorHalfHeightMeters,
    double SpeedMetersPerSecond,
    double DesiredSpeedMetersPerSecond,
    double MaximumSpeedMetersPerSecond,
    double DynamicPressurePascals,
    double MaximumDynamicPressurePascals,
    double HeatFluxWattsPerSquareMeter,
    double MaximumHeatFluxWattsPerSquareMeter);

/// <summary>Bounded normalized commands and evidence for one guidance evaluation.</summary>
public sealed record PlanetaryApproachGuidanceResult(
    PlanetaryApproachPhase Phase,
    PlanetaryApproachDisposition Disposition,
    bool GuidanceCommandsActive,
    double Throttle,
    double Yaw,
    double Pitch,
    double Roll,
    double LateralCorridorUtilization,
    double VerticalCorridorUtilization,
    string Reason);

/// <summary>
/// Deterministic guidance policy for a staged planetary approach. This policy does not integrate
/// motion or mutate a vehicle. Feed its normalized commands to a separately validated actuator /
/// dynamics layer. Coordinates and units are defined by <see cref="PlanetaryApproachObservation"/>.
/// </summary>
/// <remarks>
/// A corridor or speed / load envelope breach requests abort and recovery. Manual authority returns
/// zero commands and never claims that the physical vehicle has stopped responding to forces.
/// The phase thresholds are a simple configurable-by-caller profile convention, not navigation truth.
/// </remarks>
public static class PlanetaryApproachGuidance
{
    /// <summary>Evaluates one observation without retaining state between calls.</summary>
    public static PlanetaryApproachGuidanceResult Evaluate(
        PlanetaryApproachObservation observation,
        FlightGuidanceAuthority authority)
    {
        ArgumentNullException.ThrowIfNull(observation);
        Validate(observation);
        if (!Enum.IsDefined(authority))
            throw new ArgumentOutOfRangeException(nameof(authority));

        var phase = observation.ProgressPercent switch
        {
            >= 100d => PlanetaryApproachPhase.Touchdown,
            >= 82d => PlanetaryApproachPhase.FinalApproach,
            >= 65d => PlanetaryApproachPhase.TerrainAcquisition,
            >= 40d => PlanetaryApproachPhase.CloudBreak,
            >= 18d => PlanetaryApproachPhase.AtmosphericEntry,
            _ => PlanetaryApproachPhase.OrbitalDescent
        };

        var lateral = Math.Abs(observation.LateralErrorMeters) / observation.CorridorHalfWidthMeters;
        var vertical = Math.Abs(observation.VerticalErrorMeters) / observation.CorridorHalfHeightMeters;
        var breached = lateral > 1d || vertical > 1d ||
            observation.SpeedMetersPerSecond > observation.MaximumSpeedMetersPerSecond ||
            observation.DynamicPressurePascals > observation.MaximumDynamicPressurePascals ||
            observation.HeatFluxWattsPerSquareMeter > observation.MaximumHeatFluxWattsPerSquareMeter;

        if (breached)
            return Result(phase, PlanetaryApproachDisposition.AbortAndRecover, false, 0d, 0d, 0d, 0d,
                lateral, vertical, "An approach corridor or speed / atmospheric-load limit was exceeded.");

        if (phase == PlanetaryApproachPhase.Touchdown)
            return Result(phase, PlanetaryApproachDisposition.TouchdownReady, false, 0d, 0d, 0d, 0d,
                lateral, vertical, "The profile reached its touchdown gate; contact must be resolved by a separate model.");

        if (authority == FlightGuidanceAuthority.Manual)
            return Result(phase, PlanetaryApproachDisposition.Continue, false, 0d, 0d, 0d, 0d,
                lateral, vertical, "Manual authority: guidance issues no actuator commands.");

        var speedError = (observation.DesiredSpeedMetersPerSecond - observation.SpeedMetersPerSecond)
            / Math.Max(observation.DesiredSpeedMetersPerSecond, 1d);
        var throttle = Clamp(0.5d + speedError * 0.5d, 0d, 1d);
        var yaw = Clamp(-observation.LateralErrorMeters / observation.CorridorHalfWidthMeters, -1d, 1d);
        var pitch = Clamp(-observation.VerticalErrorMeters / observation.CorridorHalfHeightMeters, -1d, 1d);
        var roll = Clamp(yaw * 0.5d, -1d, 1d);

        return Result(phase, PlanetaryApproachDisposition.Continue, true, throttle, yaw, pitch, roll,
            lateral, vertical, "Autopilot guidance is active within the observed corridor and envelopes.");
    }

    private static PlanetaryApproachGuidanceResult Result(
        PlanetaryApproachPhase phase, PlanetaryApproachDisposition disposition, bool active,
        double throttle, double yaw, double pitch, double roll, double lateral, double vertical, string reason) =>
        new(phase, disposition, active, throttle, yaw, pitch, roll, lateral, vertical, reason);

    private static double Clamp(double value, double minimum, double maximum) =>
        Math.Max(minimum, Math.Min(maximum, value));

    private static void Validate(PlanetaryApproachObservation value)
    {
        ValidateRange(value.ProgressPercent, 0d, 100d, nameof(value.ProgressPercent));
        ValidatePositive(value.CorridorHalfWidthMeters, nameof(value.CorridorHalfWidthMeters));
        ValidatePositive(value.CorridorHalfHeightMeters, nameof(value.CorridorHalfHeightMeters));
        ValidateNonNegative(value.SpeedMetersPerSecond, nameof(value.SpeedMetersPerSecond));
        ValidateNonNegative(value.DesiredSpeedMetersPerSecond, nameof(value.DesiredSpeedMetersPerSecond));
        ValidatePositive(value.MaximumSpeedMetersPerSecond, nameof(value.MaximumSpeedMetersPerSecond));
        ValidateNonNegative(value.DynamicPressurePascals, nameof(value.DynamicPressurePascals));
        ValidatePositive(value.MaximumDynamicPressurePascals, nameof(value.MaximumDynamicPressurePascals));
        ValidateNonNegative(value.HeatFluxWattsPerSquareMeter, nameof(value.HeatFluxWattsPerSquareMeter));
        ValidatePositive(value.MaximumHeatFluxWattsPerSquareMeter, nameof(value.MaximumHeatFluxWattsPerSquareMeter));
        if (!double.IsFinite(value.LateralErrorMeters) || !double.IsFinite(value.VerticalErrorMeters))
            throw new ArgumentOutOfRangeException(nameof(value), "Approach errors must be finite.");
    }

    private static void ValidatePositive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }

    private static void ValidateNonNegative(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }

    private static void ValidateRange(double value, double minimum, double maximum, string name)
    {
        if (!double.IsFinite(value) || value < minimum || value > maximum)
            throw new ArgumentOutOfRangeException(name, $"Value must be finite and within [{minimum}, {maximum}].");
    }
}
