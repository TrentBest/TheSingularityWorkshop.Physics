namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Static vertical reaction distribution for a symmetric, rigid two-axle bogie.</summary>
/// <remarks>
/// This reduced-order support calculation assumes a level track frame, two vertical axle
/// support lines separated by the declared spacing, no external pitch moment, and a
/// centre-of-gravity load acting between those support lines. Each axle reaction is
/// split equally between its left and right wheels, which assumes zero roll moment and
/// symmetric left/right support. It is not a suspension, dynamic load-transfer, or
/// contact solver. The supplied vertical load is an explicit input, not inferred from
/// vehicle mass or gravity.
/// </remarks>
public sealed record BogieStaticWheelLoadDistribution
{
    /// <summary>Vertical load carried by this bogie, in newtons.</summary>
    public double TotalVerticalLoadNewtons { get; }

    /// <summary>Distance between leading and trailing axle support lines, in metres.</summary>
    public double AxleSpacingMetres { get; }

    /// <summary>Positive toward the leading axle from the bogie midpoint, in metres.</summary>
    public double CentreOfGravityOffsetMetres { get; }

    /// <summary>Calculated leading axle vertical reaction, in newtons.</summary>
    public double LeadingAxleLoadNewtons { get; }

    /// <summary>Calculated trailing axle vertical reaction, in newtons.</summary>
    public double TrailingAxleLoadNewtons { get; }

    /// <summary>Equal vertical reaction assigned to each leading wheel, in newtons.</summary>
    public double LeadingWheelLoadNewtons { get; }

    /// <summary>Equal vertical reaction assigned to each trailing wheel, in newtons.</summary>
    public double TrailingWheelLoadNewtons { get; }

    /// <summary>True only when both axle reactions are strictly positive.</summary>
    public bool BothAxlesLoaded => LeadingAxleLoadNewtons > 0d && TrailingAxleLoadNewtons > 0d;

    /// <summary>
    /// Creates the static two-axle reaction distribution from an explicit supported load and CG offset.
    /// </summary>
    /// <param name="totalVerticalLoadNewtons">Positive downward load carried by the bogie.</param>
    /// <param name="axleSpacingMetres">Positive distance between axle support lines.</param>
    /// <param name="centreOfGravityOffsetMetres">Signed CG offset from the axle midpoint; positive is leading.</param>
    public BogieStaticWheelLoadDistribution(
        double totalVerticalLoadNewtons,
        double axleSpacingMetres,
        double centreOfGravityOffsetMetres)
    {
        PositiveFinite(totalVerticalLoadNewtons, nameof(totalVerticalLoadNewtons));
        PositiveFinite(axleSpacingMetres, nameof(axleSpacingMetres));
        if (!double.IsFinite(centreOfGravityOffsetMetres))
            throw new ArgumentOutOfRangeException(nameof(centreOfGravityOffsetMetres), "The centre-of-gravity offset must be finite.");
        if (Math.Abs(centreOfGravityOffsetMetres) > axleSpacingMetres / 2d)
            throw new ArgumentOutOfRangeException(
                nameof(centreOfGravityOffsetMetres),
                "The centre of gravity must lie between the two axle support lines for a non-negative two-axle static reaction.");

        var leading = totalVerticalLoadNewtons *
            (0.5d + (centreOfGravityOffsetMetres / axleSpacingMetres));
        var trailing = totalVerticalLoadNewtons - leading;
        if (!double.IsFinite(leading) || !double.IsFinite(trailing) ||
            leading < 0d || trailing < 0d)
            throw new ArithmeticException("Static axle reaction calculation produced an invalid result.");

        TotalVerticalLoadNewtons = totalVerticalLoadNewtons;
        AxleSpacingMetres = axleSpacingMetres;
        CentreOfGravityOffsetMetres = centreOfGravityOffsetMetres;
        LeadingAxleLoadNewtons = leading;
        TrailingAxleLoadNewtons = trailing;
        LeadingWheelLoadNewtons = leading / 2d;
        TrailingWheelLoadNewtons = trailing / 2d;
    }

    private static void PositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }
}
