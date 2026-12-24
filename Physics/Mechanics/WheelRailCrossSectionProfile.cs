namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Identifies which physical cross-section a profile describes.</summary>
public enum WheelRailProfileKind
{
    /// <summary>Wheel tread/flange-side section in the wheel's local cross-section plane.</summary>
    Wheel,
    /// <summary>Rail head section in the rail's local cross-section plane.</summary>
    Rail
}

/// <summary>A point in a wheel/rail cross-section, in metres.</summary>
/// <remarks>
/// Lateral is positive toward the declared positive profile side; vertical is positive upward.
/// Coordinates are relative to the profile's own datum and are not world positions.
/// </remarks>
public readonly record struct WheelRailProfilePoint
{
    /// <summary>Lateral coordinate in metres.</summary>
    public double LateralMetres { get; }

    /// <summary>Vertical coordinate in metres.</summary>
    public double VerticalMetres { get; }

    /// <summary>Creates a finite cross-section point.</summary>
    public WheelRailProfilePoint(double lateralMetres, double verticalMetres)
    {
        if (!double.IsFinite(lateralMetres))
            throw new ArgumentOutOfRangeException(nameof(lateralMetres), "Profile coordinates must be finite.");
        if (!double.IsFinite(verticalMetres))
            throw new ArgumentOutOfRangeException(nameof(verticalMetres), "Profile coordinates must be finite.");

        LateralMetres = lateralMetres;
        VerticalMetres = verticalMetres;
    }
}

/// <summary>
/// Immutable, ordered open polyline describing one wheel or rail cross-section.
/// </summary>
/// <remarks>
/// Points are stored in caller-supplied order. The profile is an open boundary polyline:
/// it does not imply a filled solid, material, manufactured standard, contact patch, or
/// contact solution. Repeated adjacent points are rejected; vertical segments and
/// non-monotonic lateral coordinates remain representable. No sorting or smoothing occurs.
/// </remarks>
public sealed class WheelRailCrossSectionProfile
{
    private readonly IReadOnlyList<WheelRailProfilePoint> _points;

    /// <summary>Physical component represented by this profile.</summary>
    public WheelRailProfileKind Kind { get; }

    /// <summary>Ordered immutable cross-section points in metres.</summary>
    public IReadOnlyList<WheelRailProfilePoint> Points => _points;

    /// <summary>Creates an immutable profile from at least two ordered points.</summary>
    public WheelRailCrossSectionProfile(
        WheelRailProfileKind kind,
        IEnumerable<WheelRailProfilePoint> points)
    {
        if (!Enum.IsDefined(kind))
            throw new ArgumentOutOfRangeException(nameof(kind), "Profile kind must identify a wheel or rail.");

        ArgumentNullException.ThrowIfNull(points);
        var copy = points.ToArray();
        if (copy.Length < 2)
            throw new ArgumentException("A cross-section polyline requires at least two points.", nameof(points));

        for (var index = 1; index < copy.Length; index++)
        {
            if (copy[index] == copy[index - 1])
                throw new ArgumentException(
                    $"Adjacent profile points at indices {index - 1} and {index} must be distinct.",
                    nameof(points));
        }

        Kind = kind;
        _points = Array.AsReadOnly(copy);
    }
}
