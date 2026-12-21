using System.Text.Json;
using System.Text.Json.Serialization;
using TheSingularityWorkshop.Physics.Hydrodynamics;

const int width = 3;
const int height = 2;
const double timeStepSeconds = 0.002d;
var depthMeters = new[] { 0.3d, 0.2d, 0.1d, 0.25d, 0.15d, 0.05d };
var bedElevationMeters = new[] { 0d, 0.1d, 0.2d, 0.05d, 0.15d, 0.25d };

var basin = new BathymetricShallowWaterBasin2D(
    width, height, 2d, 3d, timeStepSeconds, depthMeters, bedElevationMeters);
var snapshot = basin.CaptureSnapshot();
var json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions
{
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    NumberHandling = JsonNumberHandling.Strict
});

var outputPath = args.Length > 0
    ? Path.GetFullPath(args[0])
    : Path.Combine(AppContext.BaseDirectory, "shallow-water-observation.json");
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, json + Environment.NewLine);
Console.WriteLine($"Wrote {snapshot.Schema} from {snapshot.ModelIdentity} v{snapshot.ModelVersion}.");
Console.WriteLine($"Grid {snapshot.Width}×{snapshot.Height}; step {snapshot.StepCount}; t={snapshot.SimulationTimeSeconds:R}s.");
Console.WriteLine(outputPath);
