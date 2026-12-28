using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// Positions and rolls a wheel or rail cross-section in a sampled track-local frame.
/// </summary>
/// <remarks>
/// Track-local X is longitudinal/tangent, Y is vertical/normal, and Z is lateral/binormal.
/// A positive roll angle follows the right-hand rule about +X: the profile's upward axis
/// rotates toward +Z. The transform is rigid and applies the same pose to every profile point.
/// It does not infer vehicle suspension, track cant, or a physical contact solution.
/// </remarks>
public sealed record WheelRailProfilePlacement
{
    /// <summary>Longitudinal profile datum position in track-local metres.</summary>
    public double LongitudinalOffsetMetres { get; }

    /// <summary>Lateral profile datum position in track-local metres.</summary>
    public double LateralOffsetMetres { get; }

    /// <summary>Vertical profile datum position in track-local metres.</summary>
    public double VerticalOffsetMetres { get; }

    /// <summary>Right-handed roll about the positive track tangent, in radians.</summary>
    public double RollRadians { get; }

    /// <summary>Creates a validated rigid placement for a cross-section profile.</summary>
    public WheelRailProfilePlacement(
        double longitudinalOffsetMetres,
        double lateralOffsetMetres,
        double verticalOffsetMetres,
        double rollRadians)
    {
        Finite(longitudinalOffsetMetres, nameof(longitudinalOffsetMetres));
        Finite(lateralOffsetMetres, nameof(lateralOffsetMetres));
        Finite(verticalOffsetMetres, nameof(verticalOffsetMetres));
        Finite(rollRadians, nameof(rollRadians));

        LongitudinalOffsetMetres = longitudinalOffsetMetres;
        LateralOffsetMetres = lateralOffsetMetres;
        VerticalOffsetMetres = verticalOffsetMetres;
        RollRadians = rollRadians;
    }

    /// <summary>Transforms one profile point into track-local coordinates, in metres.</summary>
    public Vector3d ToTrackLocalPoint(WheelRailProfilePoint point)
    {
        var cosine = Math.Cos(RollRadians);
        var sine = Math.Sin(RollRadians);
        var vertical = (point.VerticalMetres * cosine) - (point.LateralMetres * sine);
        var lateral = (point.VerticalMetres * sine) + (point.LateralMetres * cosine);

        var transformedX = LongitudinalOffsetMetres;
        var transformedY = VerticalOffsetMetres + vertical;
        var transformedZ = LateralOffsetMetres + lateral;
        if (!double.IsFinite(transformedX) ||
            !double.IsFinite(transformedY) ||
            !double.IsFinite(transformedZ))
            throw new InvalidOperationException(
                "The placed profile point cannot be represented by finite track-local coordinates.");

        return new Vector3d(transformedX, transformedY, transformedZ);
    }

    /// <summary>Transforms one profile point through the placement and sampled track frame into world metres.</summary>
    public Vector3d ToWorldPoint(WheelRailProfilePoint point, TrackLocalFrame trackFrame)
    {
        ArgumentNullException.ThrowIfNull(trackFrame);
        return trackFrame.ToWorldPoint(ToTrackLocalPoint(point));
    }

    /// <summary>Transforms every profile point into track-local coordinates, preserving order.</summary>
    public IReadOnlyList<Vector3d> ToTrackLocalPoints(WheelRailCrossSectionProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        return Array.AsReadOnly(profile.Points.Select(ToTrackLocalPoint).ToArray());
    }

    /// <summary>Transforms every profile point into world coordinates, preserving order.</summary>
    public IReadOnlyList<Vector3d> ToWorldPoints(
        WheelRailCrossSectionProfile profile,
        TrackLocalFrame trackFrame)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(trackFrame);
        return Array.AsReadOnly(profile.Points.Select(point => ToWorldPoint(point, trackFrame)).ToArray());
    }

    private static void Finite(double value, string name)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(name, "Placement values must be finite.");
    }
}
