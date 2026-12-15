using System.Text.Json;
using TheSingularityWorkshop.Physics.Hydrodynamics;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--check"))
{
    Console.Error.WriteLine("Usage: AirborneParticulateRunRecordGenerator <output.json> [--check]");
    return 2;
}

const double deltaTimeSeconds = 0.25d;
const double cellWidthMeters = 2d;
const double cellHeightMeters = 1d;
const double cellDepthMeters = 1d;
const double sourceRateKilogramsPerSecond = 4d;
const double faceVelocityMetersPerSecond = 1d;

var definition = new ParticulateFieldDefinition2D(
    "particulate-reference-field",
    "world-local",
    "particulate-sources-r1",
    0d,
    0d,
    2,
    1,
    cellWidthMeters,
    cellHeightMeters,
    cellDepthMeters,
    deltaTimeSeconds).EnsureValid();

var empty = AirborneParticulateField2D.Create(definition);
var emitted = empty.Advance(new[]
{
    new ParticulateEmissionSource2D("source-dust-reference", 0, 0, sourceRateKilogramsPerSecond)
});
var velocity = ParticulateMediumVelocityField2D.Create(
    definition,
    "uniform-x-flow-r1",
    emitted.Tick,
    new[] { faceVelocityMetersPerSecond, faceVelocityMetersPerSecond },
    new[] { 0d, 0d });
var transported = emitted.Transport(velocity);

var cellVolumeCubicMeters = definition.CellVolumeCubicMetres;
var emittedMassKilograms = sourceRateKilogramsPerSecond * deltaTimeSeconds;
var expectedInitialConcentration = emittedMassKilograms / cellVolumeCubicMeters;
var courantFraction = faceVelocityMetersPerSecond * deltaTimeSeconds / cellWidthMeters;
var expectedTransferConcentration = courantFraction * expectedInitialConcentration;
var expectedConcentrations = new[]
{
    expectedInitialConcentration - expectedTransferConcentration,
    expectedTransferConcentration
};
var finalConcentrations = transported.SnapshotConcentrationsKilogramsPerCubicMetre();
var finalAirborneMassKilograms = finalConcentrations.Sum() * cellVolumeCubicMeters;
var sourceRevision = Environment.GetEnvironmentVariable("PHYSICS_SOURCE_REVISION") ?? "working-tree";

var record = new
{
    schemaVersion = 1,
    modelId = AirborneParticulateField2D.ModelId,
    modelVersion = AirborneParticulateField2D.ModelRevision,
    status = "computed-from-physics-model",
    units = new
    {
        mass = "kg",
        massEmissionRate = "kg/s",
        massConcentration = "kg/m^3",
        length = "m",
        time = "s",
        velocity = "m/s"
    },
    definition = new
    {
        fieldId = definition.FieldId,
        coordinateFrameId = definition.CoordinateFrameId,
        sourceRevision = definition.SourceRevision,
        grid = new
        {
            width = definition.Width,
            height = definition.Height,
            cellWidthMeters = definition.CellWidthMeters,
            cellHeightMeters = definition.CellHeightMeters,
            cellDepthMeters = definition.CellDepthMeters,
            cellVolumeCubicMeters,
            layout = "row-major",
            originXMeters = definition.OriginXMetres,
            originYMeters = definition.OriginYMetres,
            upperBoundXExclusiveMeters = definition.UpperBoundXMetres,
            upperBoundYExclusiveMeters = definition.UpperBoundYMetres
        },
        deltaTimeSeconds,
        source = new
        {
            sourceId = "source-dust-reference",
            cellX = 0,
            cellY = 0,
            massEmissionRateKilogramsPerSecond = sourceRateKilogramsPerSecond
        },
        mediumVelocity = new
        {
            modelId = ParticulateMediumVelocityField2D.ModelId,
            modelVersion = ParticulateMediumVelocityField2D.ModelRevision,
            sourceRevision = velocity.VelocitySourceRevision,
            tick = velocity.Tick,
            xVelocityMetersPerSecond = velocity.SnapshotXVelocityMetresPerSecond(),
            yVelocityMetersPerSecond = velocity.SnapshotYVelocityMetresPerSecond()
        },
        transport = new
        {
            method = "donor-cell upwind finite-volume internal-face advection",
            faceVelocityReconstruction = "arithmetic mean of adjacent cell-centred normal velocities",
            boundaryCondition = "impermeable outer boundaries; zero normal mass flux",
            stabilityCondition = "per-cell sum of outgoing face Courant fractions <= 1"
        }
    },
    samples = new object[]
    {
        new
        {
            stage = "initial",
            tick = empty.Tick,
            elapsedTimeSeconds = empty.ElapsedTimeSeconds,
            concentrationsKilogramsPerCubicMeter = empty.SnapshotConcentrationsKilogramsPerCubicMetre(),
            totalAirborneMassKilograms = 0d
        },
        new
        {
            stage = "after-source-emission",
            tick = emitted.Tick,
            elapsedTimeSeconds = emitted.ElapsedTimeSeconds,
            concentrationsKilogramsPerCubicMeter = emitted.SnapshotConcentrationsKilogramsPerCubicMetre(),
            totalAirborneMassKilograms = emitted.SnapshotConcentrationsKilogramsPerCubicMetre().Sum() * cellVolumeCubicMeters,
            emittedMassKilograms = emitted.StepEmittedMassKilograms,
            sourceIds = emitted.SnapshotLastStepSourceIds()
        },
        new
        {
            stage = "after-closed-boundary-advection",
            tick = transported.Tick,
            elapsedTimeSeconds = transported.ElapsedTimeSeconds,
            concentrationsKilogramsPerCubicMeter = finalConcentrations,
            totalAirborneMassKilograms = finalAirborneMassKilograms,
            emittedMassKilograms = transported.StepEmittedMassKilograms,
            cumulativeEmittedMassKilograms = transported.TotalEmittedMassKilograms,
            sourceIds = transported.SnapshotLastStepSourceIds()
        }
    },
    result = new
    {
        completedTick = transported.Tick,
        simulationTimeSeconds = transported.ElapsedTimeSeconds,
        courantFraction,
        expectedConcentrationsKilogramsPerCubicMeter = expectedConcentrations,
        finalConcentrationsKilogramsPerCubicMeter = finalConcentrations,
        expectedEmittedMassKilograms = emittedMassKilograms,
        cumulativeEmittedMassKilograms = transported.TotalEmittedMassKilograms,
        finalAirborneMassKilograms,
        massBalanceResidualKilograms = emittedMassKilograms - finalAirborneMassKilograms
    },
    validation = new
    {
        sourceMassMatchesAnalyticalExpectation = Math.Abs(emitted.StepEmittedMassKilograms - emittedMassKilograms) <= 1e-12,
        finalConcentrationsMatchAnalyticalExpectation = finalConcentrations.Zip(expectedConcentrations).All(pair => Math.Abs(pair.First - pair.Second) <= 1e-12),
        transportEmitsNoMass = transported.StepEmittedMassKilograms == 0d,
        cumulativeEmissionAccountingPreserved = transported.TotalEmittedMassKilograms == emitted.StepEmittedMassKilograms,
        closedBoundaryAirborneMassConserved = Math.Abs(emittedMassKilograms - finalAirborneMassKilograms) <= 1e-12,
        priorFieldRemainsImmutable = empty.Tick == 0 && emitted.Tick == 1,
        sourceIdentityPreserved = emitted.SnapshotLastStepSourceIds().SequenceEqual(new[] { "source-dust-reference" }),
        velocityTickMatchesTransportInput = velocity.Tick == emitted.Tick,
        courantWithinDonorCellBound = courantFraction <= 1d
    },
    provenance = new
    {
        repository = "TrentBest/TheSingularityWorkshop.Physics",
        sourceRevision,
        generator = "tools/AirborneParticulateRunRecordGenerator",
        deterministicScenario = true
    },
    limitations = new[]
    {
        "This is a bounded 2D fixed-cell mass-concentration reference, not an individually simulated particle system.",
        "The medium velocity is a caller-supplied observation; this scenario does not generate or calibrate airflow.",
        "Only source accumulation and closed-boundary donor-cell advection are represented.",
        "Diffusion, turbulent dispersion, settling, deposition, resuspension, open-boundary exchange, and removal are not modeled.",
        "No particle-number density, size distribution, shape, chemistry, or species-specific dust, pollen, or ash behavior is represented.",
        "The browser does not execute this .NET model; this record is generated by the Physics build."
    }
};

var json = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
var outputPath = Path.GetFullPath(args[0]);
if (args.Length == 2)
{
    if (!File.Exists(outputPath) || !string.Equals(File.ReadAllText(outputPath), json, StringComparison.Ordinal))
    {
        Console.Error.WriteLine("Run record is missing or stale relative to the current Physics model output.");
        return 1;
    }

    Console.WriteLine("Airborne particulate run record matches the current Physics model output.");
    return 0;
}

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, json);
Console.WriteLine($"Wrote {transported.Tick} fixed-step states to {outputPath}");
Console.WriteLine($"Final airborne mass: {finalAirborneMassKilograms:R} kg; residual: {emittedMassKilograms - finalAirborneMassKilograms:R} kg");
return 0;
