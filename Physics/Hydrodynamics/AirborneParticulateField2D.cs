namespace TheSingularityWorkshop.Physics.Hydrodynamics;

/// <summary>
/// Declares a bounded, cell-centred 2D airborne particulate control volume.
/// </summary>
/// <remarks>
/// Spatial coordinates and cell dimensions are in metres; physical time is in seconds.
/// The coordinate-frame identifier is caller-defined and must be stable for the field revision.
/// This definition declares the bounded grid and source revision. The field state supports source
/// accumulation and closed-boundary donor-cell advection; it does not model diffusion, settling,
/// deposition, reaction, or removal.
/// </remarks>
public sealed record ParticulateFieldDefinition2D(
    string FieldId,
    string CoordinateFrameId,
    string SourceRevision,
    double OriginXMetres,
    double OriginYMetres,
    int Width,
    int Height,
    double CellWidthMetres,
    double CellHeightMetres,
    double CellDepthMetres,
    double DeltaTimeSeconds)
{
    /// <summary>Validates the field identity, geometry, and fixed logical step.</summary>
    public ParticulateFieldDefinition2D EnsureValid()
    {
        if (string.IsNullOrWhiteSpace(FieldId))
            throw new ArgumentException("A stable field ID is required.", nameof(FieldId));
        if (string.IsNullOrWhiteSpace(CoordinateFrameId))
            throw new ArgumentException("A coordinate-frame ID is required.", nameof(CoordinateFrameId));
        if (string.IsNullOrWhiteSpace(SourceRevision))
            throw new ArgumentException("A source revision is required.", nameof(SourceRevision));
        if (!double.IsFinite(OriginXMetres))
            throw new ArgumentOutOfRangeException(nameof(OriginXMetres));
        if (!double.IsFinite(OriginYMetres))
            throw new ArgumentOutOfRangeException(nameof(OriginYMetres));
        if (Width < 1)
            throw new ArgumentOutOfRangeException(nameof(Width));
        if (Height < 1)
            throw new ArgumentOutOfRangeException(nameof(Height));
        _ = checked(Width * Height);
        ValidatePositiveFinite(CellWidthMetres, nameof(CellWidthMetres));
        ValidatePositiveFinite(CellHeightMetres, nameof(CellHeightMetres));
        ValidatePositiveFinite(CellDepthMetres, nameof(CellDepthMetres));
        ValidatePositiveFinite(DeltaTimeSeconds, nameof(DeltaTimeSeconds));

        var volume = CellWidthMetres * CellHeightMetres * CellDepthMetres;
        if (!double.IsFinite(volume) || volume <= 0d)
            throw new ArgumentOutOfRangeException(nameof(CellDepthMetres), "Cell volume must be finite and positive.");

        var gridWidthMetres = Width * CellWidthMetres;
        var gridHeightMetres = Height * CellHeightMetres;
        if (!double.IsFinite(gridWidthMetres) || !double.IsFinite(OriginXMetres + gridWidthMetres))
            throw new ArgumentOutOfRangeException(nameof(Width), "The full grid X extent must be finite.");
        if (!double.IsFinite(gridHeightMetres) || !double.IsFinite(OriginYMetres + gridHeightMetres))
            throw new ArgumentOutOfRangeException(nameof(Height), "The full grid Y extent must be finite.");

        return this;
    }

    /// <summary>Gets the exclusive upper X boundary of the grid in metres.</summary>
    public double UpperBoundXMetres => OriginXMetres + (Width * CellWidthMetres);

    /// <summary>Gets the exclusive upper Y boundary of the grid in metres.</summary>
    public double UpperBoundYMetres => OriginYMetres + (Height * CellHeightMetres);

    /// <summary>Gets the volume of one cell in cubic metres.</summary>
    public double CellVolumeCubicMetres =>
        CellWidthMetres * CellHeightMetres * CellDepthMetres;

    private static void ValidatePositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }
}

/// <summary>A mass-emission source injecting emitted mass into one field cell for this step.</summary>
/// <param name="SourceId">Stable source identity.</param>
/// <param name="CellX">Zero-based destination cell X index.</param>
/// <param name="CellY">Zero-based destination cell Y index.</param>
/// <param name="MassEmissionRateKilogramsPerSecond">Non-negative particulate mass rate in kg/s.</param>
/// <remarks>
/// Cell assignment is an explicit source-to-grid coupling input, not a spatial plume model.
/// Species/material identity and evidence-qualified source parameters remain caller-owned inputs
/// and must be represented by the source revision referenced by the field definition.
/// </remarks>
public sealed record ParticulateEmissionSource2D(
    string SourceId,
    int CellX,
    int CellY,
    double MassEmissionRateKilogramsPerSecond)
{
    /// <summary>Validates source identity, cell address, and mass rate.</summary>
    public ParticulateEmissionSource2D EnsureValid(int width, int height)
    {
        if (string.IsNullOrWhiteSpace(SourceId))
            throw new ArgumentException("A stable source ID is required.", nameof(SourceId));
        if (CellX < 0 || CellX >= width)
            throw new ArgumentOutOfRangeException(nameof(CellX));
        if (CellY < 0 || CellY >= height)
            throw new ArgumentOutOfRangeException(nameof(CellY));
        if (!double.IsFinite(MassEmissionRateKilogramsPerSecond) ||
            MassEmissionRateKilogramsPerSecond < 0d)
            throw new ArgumentOutOfRangeException(nameof(MassEmissionRateKilogramsPerSecond),
                "Mass emission rate must be finite and non-negative.");

        return this;
    }
}

/// <summary>
/// Immutable, deterministic reference state for a bounded airborne particulate mass field with source accumulation and closed-boundary advection.
/// </summary>
/// <remarks>
/// Concentration is particulate mass per cell volume (kg/m³), not particle count or number density.
/// Advance adds source mass to explicit cells; Transport redistributes existing mass through
/// conservative internal donor-cell fluxes with impermeable outer boundaries. No removal mechanism
/// is modeled, so closed-boundary transport preserves airborne mass. This is not a general plume solver.
/// </remarks>
public sealed class AirborneParticulateField2D
{
    /// <summary>Stable identity of the bounded source-accumulation and closed-advection model.</summary>
    public const string ModelId = "physics.airborne-particulate.source-accumulation-and-closed-advection-2d";

    /// <summary>Version of the model contract and deterministic stepping semantics.</summary>
    public const int ModelRevision = 1;

    private readonly double[] _concentrationsKilogramsPerCubicMetre;
    private readonly string[] _lastStepSourceIds;

    private AirborneParticulateField2D(
        ParticulateFieldDefinition2D definition,
        long tick,
        double[] concentrationsKilogramsPerCubicMetre,
        double stepEmittedMassKilograms,
        double totalEmittedMassKilograms,
        string[] lastStepSourceIds)
    {
        Definition = definition;
        Tick = tick;
        _concentrationsKilogramsPerCubicMetre = concentrationsKilogramsPerCubicMetre;
        StepEmittedMassKilograms = stepEmittedMassKilograms;
        TotalEmittedMassKilograms = totalEmittedMassKilograms;
        _lastStepSourceIds = lastStepSourceIds;
    }

    /// <summary>Gets the immutable field definition and source revision.</summary>
    public ParticulateFieldDefinition2D Definition { get; }

    /// <summary>Gets the stable model identity.</summary>
    public string ModelIdentifier => ModelId;

    /// <summary>Gets the model contract revision.</summary>
    public int ModelVersion => ModelRevision;

    /// <summary>Gets the completed fixed-step index, starting at zero.</summary>
    public long Tick { get; }

    /// <summary>Gets elapsed physical time in seconds.</summary>
    public double ElapsedTimeSeconds => Tick * Definition.DeltaTimeSeconds;

    /// <summary>Gets the particulate mass added during the most recent step, in kilograms.</summary>
    public double StepEmittedMassKilograms { get; }

    /// <summary>Gets cumulative particulate mass added since field creation, in kilograms.</summary>
    public double TotalEmittedMassKilograms { get; }

    /// <summary>Creates an empty field at logical tick zero.</summary>
    public static AirborneParticulateField2D Create(ParticulateFieldDefinition2D definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        definition.EnsureValid();
        return new AirborneParticulateField2D(
            definition,
            0,
            new double[checked(definition.Width * definition.Height)],
            0d,
            0d,
            Array.Empty<string>());
    }

    /// <summary>Returns a defensive copy of the stable source IDs applied during the most recent step, in deterministic order.</summary>
    public string[] SnapshotLastStepSourceIds() => (string[])_lastStepSourceIds.Clone();

    /// <summary>Returns a defensive copy of row-major mass concentrations in kg/m³.</summary>
    public double[] SnapshotConcentrationsKilogramsPerCubicMetre() =>
        (double[])_concentrationsKilogramsPerCubicMetre.Clone();

    /// <summary>Returns the mass concentration at one zero-based cell address, in kg/m³.</summary>
    public double GetConcentrationKilogramsPerCubicMetre(int cellX, int cellY)
    {
        if (cellX < 0 || cellX >= Definition.Width)
            throw new ArgumentOutOfRangeException(nameof(cellX));
        if (cellY < 0 || cellY >= Definition.Height)
            throw new ArgumentOutOfRangeException(nameof(cellY));
        return _concentrationsKilogramsPerCubicMetre[(cellY * Definition.Width) + cellX];
    }

    /// <summary>
    /// Advances one declared fixed step by conservatively transporting airborne mass using
    /// the supplied cell-centred medium-velocity observation.
    /// </summary>
    /// <remarks>
    /// Internal face-normal velocities are arithmetic means of adjacent cell-centred components.
    /// Positive X/Y face velocity points toward increasing cell index. The outer boundary is
    /// impermeable (zero normal flux). Donor-cell upwinding is used, and a per-cell outgoing
    /// Courant sum greater than one is rejected. This operation emits no mass.
    /// </remarks>
    public AirborneParticulateField2D Transport(ParticulateMediumVelocityField2D velocity)
    {
        ArgumentNullException.ThrowIfNull(velocity);
        if (velocity.FieldDefinition != Definition)
            throw new ArgumentException("Velocity grid, coordinate frame, source revision, and timestep must match the particulate field definition.", nameof(velocity));
        if (velocity.Tick != Tick)
            throw new ArgumentException("Velocity observation tick must match the particulate field's current tick.", nameof(velocity));

        var width = Definition.Width;
        var height = Definition.Height;
        var count = checked(width * height);
        var dt = Definition.DeltaTimeSeconds;
        var dx = Definition.CellWidthMetres;
        var dy = Definition.CellHeightMetres;
        var xVelocity = velocity.SnapshotXVelocityMetresPerSecond();
        var yVelocity = velocity.SnapshotYVelocityMetresPerSecond();
        var outgoing = new double[count];

        // Determine reconstructed internal-face velocities and each cell's outgoing Courant sum.
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width - 1; x++)
        {
            var left = (y * width) + x;
            var right = left + 1;
            var faceVelocity = AverageFinite(xVelocity[left], xVelocity[right]);
            if (!double.IsFinite(faceVelocity))
                throw new ArithmeticException("X face-velocity reconstruction overflowed.");
            if (faceVelocity > 0d)
                outgoing[left] += faceVelocity * dt / dx;
            else
                outgoing[right] += -faceVelocity * dt / dx;
        }

        for (var y = 0; y < height - 1; y++)
        for (var x = 0; x < width; x++)
        {
            var lower = (y * width) + x;
            var upper = lower + width;
            var faceVelocity = AverageFinite(yVelocity[lower], yVelocity[upper]);
            if (!double.IsFinite(faceVelocity))
                throw new ArithmeticException("Y face-velocity reconstruction overflowed.");
            if (faceVelocity > 0d)
                outgoing[lower] += faceVelocity * dt / dy;
            else
                outgoing[upper] += -faceVelocity * dt / dy;
        }

        for (var i = 0; i < count; i++)
        {
            if (!double.IsFinite(outgoing[i]) || outgoing[i] > 1d)
                throw new ArgumentOutOfRangeException(nameof(velocity),
                    $"Velocity observation violates the donor-cell positivity CFL bound at cell index {i}.");
        }

        var nextConcentrations = (double[])_concentrationsKilogramsPerCubicMetre.Clone();
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width - 1; x++)
        {
            var left = (y * width) + x;
            var right = left + 1;
            var faceVelocity = AverageFinite(xVelocity[left], xVelocity[right]);
            var donor = faceVelocity >= 0d ? left : right;
            var transfer = Math.Abs(faceVelocity) * dt / dx *
                _concentrationsKilogramsPerCubicMetre[donor];
            if (!double.IsFinite(transfer))
                throw new ArithmeticException("X-face particulate transfer overflowed.");
            nextConcentrations[left] -= faceVelocity >= 0d ? transfer : -transfer;
            nextConcentrations[right] += faceVelocity >= 0d ? transfer : -transfer;
        }

        for (var y = 0; y < height - 1; y++)
        for (var x = 0; x < width; x++)
        {
            var lower = (y * width) + x;
            var upper = lower + width;
            var faceVelocity = AverageFinite(yVelocity[lower], yVelocity[upper]);
            var donor = faceVelocity >= 0d ? lower : upper;
            var transfer = Math.Abs(faceVelocity) * dt / dy *
                _concentrationsKilogramsPerCubicMetre[donor];
            if (!double.IsFinite(transfer))
                throw new ArithmeticException("Y-face particulate transfer overflowed.");
            nextConcentrations[lower] -= faceVelocity >= 0d ? transfer : -transfer;
            nextConcentrations[upper] += faceVelocity >= 0d ? transfer : -transfer;
        }

        for (var i = 0; i < count; i++)
        {
            if (!double.IsFinite(nextConcentrations[i]) || nextConcentrations[i] < 0d)
                throw new ArithmeticException("Transport produced a non-finite or negative concentration; no field state was advanced.");
        }

        var nextTick = checked(Tick + 1);
        if (!double.IsFinite(nextTick * dt))
            throw new ArithmeticException("Elapsed time overflowed; no field state was advanced.");

        return new AirborneParticulateField2D(
            Definition,
            nextTick,
            nextConcentrations,
            0d,
            TotalEmittedMassKilograms,
            Array.Empty<string>());
    }

    private static double AverageFinite(double first, double second) =>
        (first * 0.5d) + (second * 0.5d);

    /// <summary>
    /// Advances one declared fixed step by adding each source's emitted mass to its assigned cell.
    /// </summary>
    /// <param name="sources">Sources for this step; order does not affect the result.</param>
    public AirborneParticulateField2D Advance(IReadOnlyList<ParticulateEmissionSource2D> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var orderedSources = new ParticulateEmissionSource2D[sources.Count];
        var sourceIds = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < sources.Count; i++)
        {
            var source = sources[i] ?? throw new ArgumentException("Source collection cannot contain null entries.", nameof(sources));
            source.EnsureValid(Definition.Width, Definition.Height);
            if (!sourceIds.Add(source.SourceId))
                throw new ArgumentException($"Duplicate source ID '{source.SourceId}'.", nameof(sources));
            orderedSources[i] = source;
        }

        Array.Sort(orderedSources, static (left, right) =>
            StringComparer.Ordinal.Compare(left.SourceId, right.SourceId));

        var nextConcentrations = (double[])_concentrationsKilogramsPerCubicMetre.Clone();
        var cellMassIncrements = new double[nextConcentrations.Length];
        var stepMass = 0d;
        foreach (var source in orderedSources)
        {
            var emittedMass = source.MassEmissionRateKilogramsPerSecond * Definition.DeltaTimeSeconds;
            if (!double.IsFinite(emittedMass))
                throw new ArithmeticException("Source emission overflowed; no field state was advanced.");

            stepMass += emittedMass;
            if (!double.IsFinite(stepMass))
                throw new ArithmeticException("Step mass accounting overflowed; no field state was advanced.");

            var cellIndex = (source.CellY * Definition.Width) + source.CellX;
            cellMassIncrements[cellIndex] += emittedMass;
            if (!double.IsFinite(cellMassIncrements[cellIndex]))
                throw new ArithmeticException("Cell mass accounting overflowed; no field state was advanced.");
        }

        var cellVolume = Definition.CellVolumeCubicMetres;
        for (var i = 0; i < nextConcentrations.Length; i++)
        {
            var concentrationIncrement = cellMassIncrements[i] / cellVolume;
            nextConcentrations[i] += concentrationIncrement;
            if (!double.IsFinite(nextConcentrations[i]))
                throw new ArithmeticException("Particulate concentration overflowed; no field state was advanced.");
        }

        var totalMass = TotalEmittedMassKilograms + stepMass;
        if (!double.IsFinite(totalMass))
            throw new ArithmeticException("Cumulative mass accounting overflowed; no field state was advanced.");
        var nextTick = checked(Tick + 1);
        var elapsedTime = nextTick * Definition.DeltaTimeSeconds;
        if (!double.IsFinite(elapsedTime))
            throw new ArithmeticException("Elapsed time overflowed; no field state was advanced.");

        return new AirborneParticulateField2D(
            Definition,
            nextTick,
            nextConcentrations,
            stepMass,
            totalMass,
            Array.ConvertAll(orderedSources, static source => source.SourceId));
    }
}
