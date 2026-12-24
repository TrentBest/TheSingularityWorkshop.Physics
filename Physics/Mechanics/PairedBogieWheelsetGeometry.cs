using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Longitudinal location of a wheelset within a rigid two-axle bogie.</summary>
public enum BogieAxlePosition
{
    /// <summary>Wheelset at positive track-local tangent offset.</summary>
    Leading,
    /// <summary>Wheelset at negative track-local tangent offset.</summary>
    Trailing
}

/// <summary>Side of a wheelset when viewed in the declared track-local frame.</summary>
public enum WheelSide
{
    /// <summary>Negative track-local binormal side.</summary>
    Left,
    /// <summary>Positive track-local binormal side.</summary>
    Right
}

/// <summary>One nominal wheel/rail geometry candidate, expressed in local and world coordinates.</summary>
/// <remarks>
/// The rail point is a geometric reference candidate, not a detected or solved contact.
/// No force, normal load, tread profile, flange, suspension, or constraint response is implied.
/// </remarks>
public sealed record WheelRailContactCandidate(
    BogieAxlePosition AxlePosition,
    WheelSide Side,
    Vector3d WheelCenterTrackLocalMetres,
    Vector3d RailReferenceTrackLocalMetres,
    Vector3d WheelCenterWorldMetres,
    Vector3d RailReferenceWorldMetres);

/// <summary>
/// Defines the four nominal wheel positions of a rigid, two-axle bogie relative to a sampled track frame.
/// </summary>
/// <remarks>
/// Track-local X is tangent/longitudinal, Y is normal/up, and Z is binormal/lateral.
/// Rail gauge is measured between the two rail reference lines. Wheel contact offset is
/// the outward lateral distance from each rail reference line to its wheel-centre plane.
/// Wheel centres are placed one wheel radius above the rail reference plane.
/// This is geometry only: it does not calculate actual contact, load distribution, bogie
/// yaw/roll/pitch, suspension, wheel profile, flange guidance, or derailment.
/// </remarks>
public sealed record PairedBogieWheelsetGeometry
{
    /// <summary>Distance between left and right rail reference lines, in metres.</summary>
    public double RailGaugeMetres { get; }

    /// <summary>Outward lateral offset from each rail reference line to its wheel-centre plane, in metres.</summary>
    public double WheelContactOffsetMetres { get; }

    /// <summary>Nominal wheel rolling radius, in metres.</summary>
    public double WheelRadiusMetres { get; }

    /// <summary>Longitudinal distance between leading and trailing wheelset axes, in metres.</summary>
    public double AxleSpacingMetres { get; }

    /// <summary>Creates a validated two-axle, four-wheel geometry definition.</summary>
    public PairedBogieWheelsetGeometry(
        double railGaugeMetres,
        double wheelContactOffsetMetres,
        double wheelRadiusMetres,
        double axleSpacingMetres)
    {
        PositiveFinite(railGaugeMetres, nameof(railGaugeMetres));
        NonNegativeFinite(wheelContactOffsetMetres, nameof(wheelContactOffsetMetres));
        PositiveFinite(wheelRadiusMetres, nameof(wheelRadiusMetres));
        PositiveFinite(axleSpacingMetres, nameof(axleSpacingMetres));

        RailGaugeMetres = railGaugeMetres;
        WheelContactOffsetMetres = wheelContactOffsetMetres;
        WheelRadiusMetres = wheelRadiusMetres;
        AxleSpacingMetres = axleSpacingMetres;
    }

    /// <summary>
    /// Creates four deterministic nominal wheel/rail geometry candidates for one supplied track sample.
    /// </summary>
    /// <param name="trackFrame">Validated right-handed track-local frame.</param>
    /// <returns>Leading-left, leading-right, trailing-left, trailing-right candidates.</returns>
    public IReadOnlyList<WheelRailContactCandidate> CreateContactCandidates(TrackLocalFrame trackFrame)
    {
        ArgumentNullException.ThrowIfNull(trackFrame);

        var halfAxleSpacing = AxleSpacingMetres / 2d;
        var halfGauge = RailGaugeMetres / 2d;
        var candidates = new[]
        {
            CreateCandidate(trackFrame, BogieAxlePosition.Leading, WheelSide.Left, halfAxleSpacing, -1d, halfGauge),
            CreateCandidate(trackFrame, BogieAxlePosition.Leading, WheelSide.Right, halfAxleSpacing, 1d, halfGauge),
            CreateCandidate(trackFrame, BogieAxlePosition.Trailing, WheelSide.Left, -halfAxleSpacing, -1d, halfGauge),
            CreateCandidate(trackFrame, BogieAxlePosition.Trailing, WheelSide.Right, -halfAxleSpacing, 1d, halfGauge)
        };

        return Array.AsReadOnly(candidates);
    }

    private WheelRailContactCandidate CreateCandidate(
        TrackLocalFrame trackFrame,
        BogieAxlePosition axlePosition,
        WheelSide side,
        double tangentOffset,
        double sideSign,
        double halfGauge)
    {
        var railReference = new Vector3d(tangentOffset, 0d, sideSign * halfGauge);
        var wheelCenter = new Vector3d(
            tangentOffset,
            WheelRadiusMetres,
            sideSign * (halfGauge + WheelContactOffsetMetres));

        return new WheelRailContactCandidate(
            axlePosition,
            side,
            wheelCenter,
            railReference,
            trackFrame.ToWorldPoint(wheelCenter),
            trackFrame.ToWorldPoint(railReference));
    }

    private static void PositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }

    private static void NonNegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }
}
