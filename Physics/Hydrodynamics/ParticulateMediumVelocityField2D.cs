namespace TheSingularityWorkshop.Physics.Hydrodynamics;

/// <summary>
/// Immutable cell-centred observation of the local medium velocity associated with a
/// particulate field's declared grid and simulation tick.
/// </summary>
/// <remarks>
/// Velocity components are expressed in metres per second in the coordinate frame named by
/// the supplied field definition. This is a separate environmental observation: source emission
/// rates and source locations do not imply or determine medium velocity. This type records
/// velocity only; it does not transport particulate concentration.
/// </remarks>
public sealed class ParticulateMediumVelocityField2D
{
    /// <summary>Stable identity of the cell-centred medium-velocity observation contract.</summary>
    public const string ModelId = "physics.particulate-medium-velocity.cell-centred-2d";

    /// <summary>Version of the observation contract.</summary>
    public const int ModelRevision = 1;

    private readonly double[] _xVelocityMetresPerSecond;
    private readonly double[] _yVelocityMetresPerSecond;

    private ParticulateMediumVelocityField2D(
        ParticulateFieldDefinition2D fieldDefinition,
        string velocitySourceRevision,
        long tick,
        double elapsedTimeSeconds,
        double[] xVelocityMetresPerSecond,
        double[] yVelocityMetresPerSecond)
    {
        FieldDefinition = fieldDefinition;
        VelocitySourceRevision = velocitySourceRevision;
        Tick = tick;
        ElapsedTimeSeconds = elapsedTimeSeconds;
        _xVelocityMetresPerSecond = xVelocityMetresPerSecond;
        _yVelocityMetresPerSecond = yVelocityMetresPerSecond;
    }

    /// <summary>Gets the grid geometry and coordinate frame shared with the particulate field.</summary>
    public ParticulateFieldDefinition2D FieldDefinition { get; }

    /// <summary>Gets the independent revision of the medium-velocity input.</summary>
    public string VelocitySourceRevision { get; }

    /// <summary>Gets the stable observation model identity.</summary>
    public string ModelIdentifier => ModelId;

    /// <summary>Gets the observation contract revision.</summary>
    public int ModelVersion => ModelRevision;

    /// <summary>Gets the simulation tick represented by this velocity observation.</summary>
    public long Tick { get; }

    /// <summary>Gets elapsed physical time represented by this observation, in seconds.</summary>
    public double ElapsedTimeSeconds { get; }

    /// <summary>Gets the number of cell-centred velocity samples.</summary>
    public int CellCount => _xVelocityMetresPerSecond.Length;

    /// <summary>
    /// Creates a velocity observation on the particulate field grid.
    /// Both component lists must contain one finite value per cell in row-major order.
    /// </summary>
    public static ParticulateMediumVelocityField2D Create(
        ParticulateFieldDefinition2D fieldDefinition,
        string velocitySourceRevision,
        long tick,
        IReadOnlyList<double> xVelocityMetresPerSecond,
        IReadOnlyList<double> yVelocityMetresPerSecond)
    {
        ArgumentNullException.ThrowIfNull(fieldDefinition);
        ArgumentNullException.ThrowIfNull(xVelocityMetresPerSecond);
        ArgumentNullException.ThrowIfNull(yVelocityMetresPerSecond);
        fieldDefinition.EnsureValid();

        if (string.IsNullOrWhiteSpace(velocitySourceRevision))
            throw new ArgumentException("A velocity source revision is required.", nameof(velocitySourceRevision));
        if (tick < 0)
            throw new ArgumentOutOfRangeException(nameof(tick));

        var cellCount = checked(fieldDefinition.Width * fieldDefinition.Height);
        if (xVelocityMetresPerSecond.Count != cellCount)
            throw new ArgumentException("X velocity must contain exactly one value per field cell.", nameof(xVelocityMetresPerSecond));
        if (yVelocityMetresPerSecond.Count != cellCount)
            throw new ArgumentException("Y velocity must contain exactly one value per field cell.", nameof(yVelocityMetresPerSecond));

        var xValues = new double[cellCount];
        var yValues = new double[cellCount];
        for (var i = 0; i < cellCount; i++)
        {
            var x = xVelocityMetresPerSecond[i];
            var y = yVelocityMetresPerSecond[i];
            if (!double.IsFinite(x))
                throw new ArgumentOutOfRangeException(nameof(xVelocityMetresPerSecond), $"X velocity at cell index {i} must be finite.");
            if (!double.IsFinite(y))
                throw new ArgumentOutOfRangeException(nameof(yVelocityMetresPerSecond), $"Y velocity at cell index {i} must be finite.");
            xValues[i] = x;
            yValues[i] = y;
        }

        var elapsedTimeSeconds = tick * fieldDefinition.DeltaTimeSeconds;
        if (!double.IsFinite(elapsedTimeSeconds))
            throw new ArgumentOutOfRangeException(nameof(tick), "Velocity observation time must be finite.");

        return new ParticulateMediumVelocityField2D(
            fieldDefinition,
            velocitySourceRevision,
            tick,
            elapsedTimeSeconds,
            xValues,
            yValues);
    }

    /// <summary>Gets the X component of the medium velocity at a cell, in metres per second.</summary>
    public double GetXVelocityMetresPerSecond(int cellX, int cellY) =>
        _xVelocityMetresPerSecond[GetCellIndex(cellX, cellY)];

    /// <summary>Gets the Y component of the medium velocity at a cell, in metres per second.</summary>
    public double GetYVelocityMetresPerSecond(int cellX, int cellY) =>
        _yVelocityMetresPerSecond[GetCellIndex(cellX, cellY)];

    /// <summary>Returns a defensive copy of row-major X velocity components in m/s.</summary>
    public double[] SnapshotXVelocityMetresPerSecond() =>
        (double[])_xVelocityMetresPerSecond.Clone();

    /// <summary>Returns a defensive copy of row-major Y velocity components in m/s.</summary>
    public double[] SnapshotYVelocityMetresPerSecond() =>
        (double[])_yVelocityMetresPerSecond.Clone();

    private int GetCellIndex(int cellX, int cellY)
    {
        if (cellX < 0 || cellX >= FieldDefinition.Width)
            throw new ArgumentOutOfRangeException(nameof(cellX));
        if (cellY < 0 || cellY >= FieldDefinition.Height)
            throw new ArgumentOutOfRangeException(nameof(cellY));
        return (cellY * FieldDefinition.Width) + cellX;
    }
}
