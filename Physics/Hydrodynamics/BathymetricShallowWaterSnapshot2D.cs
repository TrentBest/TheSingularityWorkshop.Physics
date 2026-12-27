namespace TheSingularityWorkshop.Physics.Hydrodynamics;

/// <summary>
/// Immutable, cell-aligned observation of one bathymetric shallow-water basin state.
/// </summary>
/// <remarks>
/// Arrays are copied and exposed through read-only collections. Grid values are row-major
/// (index = y * Width + x) at basin-local cell centres. This contract does not invent a
/// world-space origin, map projection, or vertical datum.
/// </remarks>
public sealed class BathymetricShallowWaterSnapshot2D
{
    /// <summary>Stable schema identity for this observation contract.</summary>
    public const string SchemaId = "physics.hydrodynamics.bathymetric-shallow-water-snapshot-2d.v1";

    private readonly double[] _depth;
    private readonly double[] _bed;
    private readonly double[] _freeSurface;
    private readonly double[] _velocityX;
    private readonly double[] _velocityY;

    internal BathymetricShallowWaterSnapshot2D(
        int width, int height, double cellWidthMeters, double cellHeightMeters,
        double timeStepSeconds, long stepCount, double simulationTimeSeconds,
        double waterVolumeCubicMeters, IReadOnlyList<double> depthMeters,
        IReadOnlyList<double> bedElevationMeters, IReadOnlyList<double> freeSurfaceElevationMeters,
        IReadOnlyList<double> velocityXMetersPerSecond, IReadOnlyList<double> velocityYMetersPerSecond)
        : this(width, height, cellWidthMeters, cellHeightMeters, timeStepSeconds,
            9.80665d, stepCount, simulationTimeSeconds, waterVolumeCubicMeters,
            depthMeters, bedElevationMeters, freeSurfaceElevationMeters,
            velocityXMetersPerSecond, velocityYMetersPerSecond)
    {
    }

    internal BathymetricShallowWaterSnapshot2D(
        int width, int height, double cellWidthMeters, double cellHeightMeters,
        double timeStepSeconds, double gravityMetersPerSecondSquared, long stepCount, double simulationTimeSeconds,
        double waterVolumeCubicMeters, IReadOnlyList<double> depthMeters,
        IReadOnlyList<double> bedElevationMeters, IReadOnlyList<double> freeSurfaceElevationMeters,
        IReadOnlyList<double> velocityXMetersPerSecond, IReadOnlyList<double> velocityYMetersPerSecond)
    {
        Width = width;
        Height = height;
        CellWidthMeters = cellWidthMeters;
        CellHeightMeters = cellHeightMeters;
        TimeStepSeconds = timeStepSeconds;
        GravityMetersPerSecondSquared = gravityMetersPerSecondSquared;
        StepCount = stepCount;
        SimulationTimeSeconds = simulationTimeSeconds;
        WaterVolumeCubicMeters = waterVolumeCubicMeters;

        var count = checked(width * height);
        _depth = CopyAndValidate(depthMeters, count, nameof(depthMeters));
        _bed = CopyAndValidate(bedElevationMeters, count, nameof(bedElevationMeters));
        _freeSurface = CopyAndValidate(freeSurfaceElevationMeters, count, nameof(freeSurfaceElevationMeters));
        _velocityX = CopyAndValidate(velocityXMetersPerSecond, count, nameof(velocityXMetersPerSecond));
        _velocityY = CopyAndValidate(velocityYMetersPerSecond, count, nameof(velocityYMetersPerSecond));

        DepthMeters = Array.AsReadOnly(_depth);
        BedElevationMeters = Array.AsReadOnly(_bed);
        FreeSurfaceElevationMeters = Array.AsReadOnly(_freeSurface);
        VelocityXMetersPerSecond = Array.AsReadOnly(_velocityX);
        VelocityYMetersPerSecond = Array.AsReadOnly(_velocityY);
    }

    /// <summary>Gets the stable observation schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the authoritative model identity.</summary>
    public string ModelIdentity => BathymetricShallowWaterBasin2D.ModelIdentity;
    /// <summary>Gets the authoritative model version.</summary>
    public string ModelVersion => BathymetricShallowWaterBasin2D.ModelVersion;
    /// <summary>Gets the grid's row-major storage convention.</summary>
    public string GridOrder => "row-major-y-then-x";
    /// <summary>Gets the coordinate convention; cells are indexed in basin-local grid coordinates.</summary>
    public string CoordinateFrame => "basin-local-cell-centres";
    /// <summary>Gets the number of cells along X.</summary>
    public int Width { get; }
    /// <summary>Gets the number of cells along Y.</summary>
    public int Height { get; }
    /// <summary>Gets cell width in metres.</summary>
    public double CellWidthMeters { get; }
    /// <summary>Gets cell height in metres.</summary>
    public double CellHeightMeters { get; }
    /// <summary>Gets the configured fixed timestep in seconds.</summary>
    public double TimeStepSeconds { get; }
    /// <summary>Gets the solver's gravitational acceleration in metres per second squared.</summary>
    public double GravityMetersPerSecondSquared { get; }
    /// <summary>Gets the number of committed solver steps at capture time.</summary>
    public long StepCount { get; }
    /// <summary>Gets elapsed solver time in seconds at capture time.</summary>
    public double SimulationTimeSeconds { get; }
    /// <summary>Gets total water volume in cubic metres at capture time.</summary>
    public double WaterVolumeCubicMeters { get; }
    /// <summary>Gets defensive row-major water-depth values in metres.</summary>
    public IReadOnlyList<double> DepthMeters { get; }
    /// <summary>Gets defensive row-major fixed bed-elevation values in metres.</summary>
    public IReadOnlyList<double> BedElevationMeters { get; }
    /// <summary>Gets defensive row-major free-surface elevations in metres.</summary>
    public IReadOnlyList<double> FreeSurfaceElevationMeters { get; }
    /// <summary>Gets defensive row-major depth-averaged X velocities in metres per second.</summary>
    public IReadOnlyList<double> VelocityXMetersPerSecond { get; }
    /// <summary>Gets defensive row-major depth-averaged Y velocities in metres per second.</summary>
    public IReadOnlyList<double> VelocityYMetersPerSecond { get; }

    private static double[] CopyAndValidate(IReadOnlyList<double> source, int expectedCount, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(source, parameterName);
        if (source.Count != expectedCount)
            throw new ArgumentException("Every snapshot field must match width × height.", parameterName);
        var copy = new double[expectedCount];
        for (var i = 0; i < copy.Length; i++)
        {
            var value = source[i];
            if (!double.IsFinite(value))
                throw new ArgumentException("Snapshot fields must contain only finite values.", parameterName);
            copy[i] = value;
        }
        return copy;
    }
}
