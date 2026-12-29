using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>A closed material region transformed into one track-local cross-section station.</summary>
/// <remarks>
/// X is track-local lateral (the profile placement's Z axis), Y is track-local vertical.
/// The longitudinal station is retained separately: a 2D cross-section comparison is valid
/// only when both placed regions have the same longitudinal offset. This is geometry only.
/// </remarks>
public sealed class WheelRailPlacedMaterialRegion2D
{
    /// <summary>Gets the transformed cross-section material boundary and interior witness.</summary>
    public WheelRailClosedMaterialRegion2D Region { get; }

    /// <summary>Gets the track-local longitudinal station in metres.</summary>
    public double LongitudinalOffsetMetres { get; }

    internal WheelRailPlacedMaterialRegion2D(
        WheelRailClosedMaterialRegion2D region,
        double longitudinalOffsetMetres)
    {
        ArgumentNullException.ThrowIfNull(region);
        if (!double.IsFinite(longitudinalOffsetMetres))
            throw new ArgumentOutOfRangeException(nameof(longitudinalOffsetMetres));

        Region = region;
        LongitudinalOffsetMetres = longitudinalOffsetMetres;
    }
}
