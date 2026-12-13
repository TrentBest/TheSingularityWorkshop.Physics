using System.Text.Json;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Spatial;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--check"))
{
    Console.Error.WriteLine("Usage: GeologicalRevisionDiffFixtureGenerator <output.json> [--check]");
    return 2;
}

var outputPath = Path.GetFullPath(args[0]);
var check = args.Length == 2;
var source = CreateRevision("revision.source",
[
    new MaterialVoxelSample3d(new GridCoordinate3i(0, 0, 0), 1),
    new MaterialVoxelSample3d(new GridCoordinate3i(1, 0, 0), 2),
    new MaterialVoxelSample3d(new GridCoordinate3i(2, 0, 0), 3)
],
[
    new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(0, 0, 0), "layer.a", 1, "formation.a"),
    new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(1, 0, 0), "layer.b", 2, "formation.b"),
    new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(2, 0, 0), "layer.c", 3, "formation.c")
],
new GeologicalVoxelCoverage3d(new GridCoordinate3i(-1, -1, -1), new GridCoordinate3i(2, 1, 1)));
var result = CreateRevision("revision.result",
[
    new MaterialVoxelSample3d(new GridCoordinate3i(0, 0, 0), 1),
    new MaterialVoxelSample3d(new GridCoordinate3i(1, 0, 0), 4),
    new MaterialVoxelSample3d(new GridCoordinate3i(-1, 0, 0), 5)
],
[
    new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(0, 0, 0), "layer.changed", 1, "formation.a"),
    new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(1, 0, 0), "layer.b", 4, "formation.b"),
    new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(-1, 0, 0), "layer.d", 5, "formation.d")
],
new GeologicalVoxelCoverage3d(new GridCoordinate3i(-2, -2, -2), new GridCoordinate3i(2, 2, 2)));

var diff = GeologicalVoxelRevisionDiff3d.Compare(source, result);
var record = new
{
    fixtureKind = "source-generated-physics-revision-diff",
    datasetId = diff.DatasetId,
    sourceRevisionId = diff.SourceRevisionId,
    resultRevisionId = diff.ResultRevisionId,
    coordinate = new { y = 0, z = 0 },
    sourceCoverage = Coverage(diff.SourceCoverage),
    resultCoverage = Coverage(diff.ResultCoverage),
    changes = diff.Changes.Select(change => new
    {
        voxel = new[] { change.Voxel.X, change.Voxel.Y, change.Voxel.Z },
        kind = change.Kind.ToString(),
        source = Sample(change.PreviousMaterialId, change.PreviousProvenance),
        result = Sample(change.ResultMaterialId, change.ResultProvenance)
    }).ToArray()
};
var generated = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;

if (check)
{
    if (!File.Exists(outputPath))
    {
        Console.Error.WriteLine($"Revision diff fixture is missing: {outputPath}");
        return 1;
    }
    using var expected = JsonDocument.Parse(File.ReadAllText(outputPath));
    using var actual = JsonDocument.Parse(generated);
    if (!JsonElement.DeepEquals(expected.RootElement, actual.RootElement))
    {
        Console.Error.WriteLine("Revision diff fixture is stale: regenerate it from GeologicalVoxelRevisionDiff3d.");
        return 1;
    }
    Console.WriteLine("Revision diff fixture matches fresh Physics revision comparison output.");
    return 0;
}

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, generated);
Console.WriteLine($"Wrote {diff.Changes.Count} source-generated geological voxel changes to {outputPath}");
return 0;

static object? Sample(int? materialId, GeologicalVoxelProvenanceSample3d? provenance)
{
    if (materialId is null)
        return null;
    if (provenance is not GeologicalVoxelProvenanceSample3d sample)
        throw new InvalidOperationException("An occupied diff sample must retain geological provenance.");
    return new { materialId, layerId = sample.LayerId, formationEventId = sample.FormationEventId };
}

static object? Coverage(GeologicalVoxelCoverage3d? coverage) => coverage is null
    ? null
    : new
    {
        minimumInclusive = new[] { coverage.MinimumInclusive.X, coverage.MinimumInclusive.Y, coverage.MinimumInclusive.Z },
        maximumInclusive = new[] { coverage.MaximumInclusive.X, coverage.MaximumInclusive.Y, coverage.MaximumInclusive.Z }
    };

static GeologicalVoxelVolumeRevision3d CreateRevision(
    string revisionId,
    IReadOnlyList<MaterialVoxelSample3d> samples,
    IReadOnlyList<GeologicalVoxelProvenanceSample3d> provenanceSamples,
    GeologicalVoxelCoverage3d coverage)
{
    var volume = new SparseMaterialVoxelVolume3d(new Vector3d(0, 0, 0), 1d);
    volume.ApplyEdits(samples.Select(sample => new MaterialVoxelEdit3d(sample.Voxel, sample.MaterialId)).ToArray());
    var envelope = new SparseMaterialVoxelVolumeEnvelope3d(
        volume.CaptureSnapshot(), "region.test", "dataset.test", revisionId,
        "frame.local.east-north-up", "m", "X=east;Y=north;Z=up",
        "model-relative", "up", "materials.test.v1",
        "TrentBest/TheSingularityWorkshop.Physics", "source.revision",
        "model.geology.test", "1.0", "algorithm.geology.test", "1.0",
        "{\"fixture\":true}", "run.geology.test");
    var provenance = new GeologicalVoxelProvenance3d(envelope, provenanceSamples);
    return new GeologicalVoxelVolumeRevision3d(envelope, provenance, coverage);
}
