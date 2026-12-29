namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>
/// A finite, positive-length interval along the track-local longitudinal axis, in metres.
/// </summary>
/// <remarks>
/// This is an explicit caller-supplied bound, not an extent inferred from a cross-section
/// profile, mesh, wheel, rail, or vehicle. Endpoints are exact represented coordinates;
/// no geometric tolerance or measurement uncertainty is implied.
/// </remarks>
public sealed record WheelRailLongitudinalExtent
{
    /// <summary>Gets the inclusive start station in track-local metres.</summary>
    public double StartMetres { get; }

    /// <summary>Gets the inclusive end station in track-local metres.</summary>
    public double EndMetres { get; }

    /// <summary>Creates a finite positive-length longitudinal interval.</summary>
    public WheelRailLongitudinalExtent(double startMetres, double endMetres)
    {
        if (!double.IsFinite(startMetres))
            throw new ArgumentOutOfRangeException(nameof(startMetres), "The start station must be finite.");
        if (!double.IsFinite(endMetres))
            throw new ArgumentOutOfRangeException(nameof(endMetres), "The end station must be finite.");
        if (endMetres <= startMetres)
            throw new ArgumentOutOfRangeException(nameof(endMetres), "The end station must be greater than the start station.");

        StartMetres = startMetres;
        EndMetres = endMetres;
    }
}

/// <summary>Topological relationship between two explicit longitudinal extents.</summary>
public enum WheelRailLongitudinalExtentRelationship
{
    /// <summary>The intervals have a positive gap between them.</summary>
    Separated,
    /// <summary>The intervals meet at exactly one endpoint.</summary>
    BoundaryTouching,
    /// <summary>The intervals share a positive-length interior span.</summary>
    InteriorOverlap
}

/// <summary>Classifies overlap between explicit track-local longitudinal intervals.</summary>
/// <remarks>
/// This query establishes interval topology only. It does not establish material contact,
/// cross-section compatibility, 3D intersection, contact patch, load, force, friction, or support.
/// </remarks>
public static class WheelRailLongitudinalExtentRelationshipQuery
{
    /// <summary>Classifies the relationship between two positive-length longitudinal extents.</summary>
    public static WheelRailLongitudinalExtentRelationship Classify(
        WheelRailLongitudinalExtent first,
        WheelRailLongitudinalExtent second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        if (first.EndMetres < second.StartMetres ||
            second.EndMetres < first.StartMetres)
            return WheelRailLongitudinalExtentRelationship.Separated;

        if (first.EndMetres == second.StartMetres ||
            second.EndMetres == first.StartMetres)
            return WheelRailLongitudinalExtentRelationship.BoundaryTouching;

        return WheelRailLongitudinalExtentRelationship.InteriorOverlap;
    }
}
