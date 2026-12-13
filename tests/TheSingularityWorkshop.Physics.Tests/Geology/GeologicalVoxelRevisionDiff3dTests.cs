using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class GeologicalVoxelRevisionDiff3dTests
{
    [Test]
    public void Compare_ReportsAddedRemovedMaterialAndProvenanceChangesInAddressOrder()
    {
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
        ]);
        var result = CreateRevision("revision.result",
        [
            new MaterialVoxelSample3d(new GridCoordinate3i(0, 0, 0), 1),
            new MaterialVoxelSample3d(new GridCoordinate3i(1, 0, 0), 4),
            new MaterialVoxelSample3d(new GridCoordinate3i(3, 0, 0), 5)
        ],
        [
            new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(0, 0, 0), "layer.changed", 1, "formation.a"),
            new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(1, 0, 0), "layer.b", 4, "formation.b"),
            new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(3, 0, 0), "layer.d", 5, "formation.d")
        ]);

        var diff = GeologicalVoxelRevisionDiff3d.Compare(source, result);

        Assert.That(diff.Changes.Select(change => change.Kind), Is.EqualTo(new[]
        {
            GeologicalVoxelRevisionChangeKind3d.ProvenanceChanged,
            GeologicalVoxelRevisionChangeKind3d.MaterialChanged,
            GeologicalVoxelRevisionChangeKind3d.Removed,
            GeologicalVoxelRevisionChangeKind3d.Added
        }));
        Assert.That(diff.Changes.Select(change => change.Voxel.X), Is.EqualTo(new[] { 0, 1, 2, 3 }));
        Assert.That(diff.Changes[2].PreviousMaterialId, Is.EqualTo(3));
        Assert.That(diff.Changes[2].ResultMaterialId, Is.Null);
        Assert.That(diff.Changes[3].PreviousMaterialId, Is.Null);
        Assert.That(diff.Changes[3].ResultMaterialId, Is.EqualTo(5));
    }

    [Test]
    public void Compare_ReportsCoverageChangeSeparatelyFromVoxelChanges()
    {
        var source = CreateRevision("revision.source",
            [new MaterialVoxelSample3d(new GridCoordinate3i(0, 0, 0), 1)],
            [new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(0, 0, 0), "layer.a", 1, "formation.a")],
            new GeologicalVoxelCoverage3d(new GridCoordinate3i(-1, -1, -1), new GridCoordinate3i(1, 1, 1)));
        var result = CreateRevision("revision.result",
            [new MaterialVoxelSample3d(new GridCoordinate3i(0, 0, 0), 1)],
            [new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(0, 0, 0), "layer.a", 1, "formation.a")],
            new GeologicalVoxelCoverage3d(new GridCoordinate3i(-2, -2, -2), new GridCoordinate3i(2, 2, 2)));

        var diff = GeologicalVoxelRevisionDiff3d.Compare(source, result);

        Assert.That(diff.Changes, Is.Empty);
        Assert.That(diff.CoverageChanged, Is.True);
        Assert.That(diff.SourceCoverage!.MinimumInclusive.X, Is.EqualTo(-1));
        Assert.That(diff.ResultCoverage!.MinimumInclusive.X, Is.EqualTo(-2));
    }

    [Test]
    public void Compare_RejectsDifferentGridGeometry()
    {
        var source = CreateRevision("revision.source",
            [new MaterialVoxelSample3d(new GridCoordinate3i(0, 0, 0), 1)],
            [new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(0, 0, 0), "layer.a", 1, "formation.a")]);
        var other = CreateRevision("revision.other",
            [new MaterialVoxelSample3d(new GridCoordinate3i(0, 0, 0), 1)],
            [new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(0, 0, 0), "layer.a", 1, "formation.a")],
            voxelSize: 0.5);

        Assert.Throws<ArgumentException>(() => GeologicalVoxelRevisionDiff3d.Compare(source, other));
    }


    [Test]
    public void Compare_MatchesThePublishedPagesFixture()
    {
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
        var fixturePath = Path.GetFullPath(Path.Combine(
            TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..",
            "site", "data", "geological-revision-diff.fixture.json"));
        using var fixture = System.Text.Json.JsonDocument.Parse(File.ReadAllText(fixturePath));
        var root = fixture.RootElement;

        Assert.That(root.GetProperty("fixtureKind").GetString(), Is.EqualTo("source-generated-physics-revision-diff"));
        Assert.That(root.GetProperty("datasetId").GetString(), Is.EqualTo(diff.DatasetId));
        Assert.That(root.GetProperty("sourceRevisionId").GetString(), Is.EqualTo(diff.SourceRevisionId));
        Assert.That(root.GetProperty("resultRevisionId").GetString(), Is.EqualTo(diff.ResultRevisionId));
        Assert.That(diff.CoverageChanged, Is.True);

        var publishedChanges = root.GetProperty("changes").EnumerateArray().ToArray();
        Assert.That(publishedChanges.Length, Is.EqualTo(diff.Changes.Count));
        for (var index = 0; index < publishedChanges.Length; index++)
        {
            var published = publishedChanges[index];
            var actual = diff.Changes[index];
            Assert.That(published.GetProperty("voxel").EnumerateArray().Select(value => value.GetInt32()),
                Is.EqualTo(new[] { actual.Voxel.X, actual.Voxel.Y, actual.Voxel.Z }));
            Assert.That(published.GetProperty("kind").GetString(), Is.EqualTo(actual.Kind.ToString()));
            AssertSample(published.GetProperty("source"), actual.PreviousMaterialId, actual.PreviousProvenance);
            AssertSample(published.GetProperty("result"), actual.ResultMaterialId, actual.ResultProvenance);
        }

        static void AssertSample(
            System.Text.Json.JsonElement published,
            int? materialId,
            GeologicalVoxelProvenanceSample3d? provenance)
        {
            if (materialId is null)
            {
                Assert.That(published.ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Null));
                return;
            }

            if (provenance is not GeologicalVoxelProvenanceSample3d expectedProvenance)
                throw new AssertionException("An occupied revision-diff sample must retain provenance.");

            Assert.That(published.GetProperty("materialId").GetInt32(), Is.EqualTo(materialId.Value));
            Assert.That(published.GetProperty("layerId").GetString(), Is.EqualTo(expectedProvenance.LayerId));
            Assert.That(published.GetProperty("formationEventId").GetString(), Is.EqualTo(expectedProvenance.FormationEventId));
        }
    }

    private static GeologicalVoxelVolumeRevision3d CreateRevision(
        string revisionId,
        IReadOnlyList<MaterialVoxelSample3d> samples,
        IReadOnlyList<GeologicalVoxelProvenanceSample3d> provenanceSamples,
        GeologicalVoxelCoverage3d? coverage = null,
        double voxelSize = 1d)
    {
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(0, 0, 0), voxelSize);
        volume.ApplyEdits(samples.Select(sample => new MaterialVoxelEdit3d(sample.Voxel, sample.MaterialId)).ToArray());
        var snapshot = volume.CaptureSnapshot();
        var envelope = new SparseMaterialVoxelVolumeEnvelope3d(
            snapshot, "region.test", "dataset.test", revisionId,
            "frame.local.east-north-up", "m", "X=east;Y=north;Z=up",
            "model-relative", "up", "materials.test.v1",
            "TrentBest/TheSingularityWorkshop.Physics", "source.revision",
            "model.geology.test", "1.0", "algorithm.geology.test", "1.0",
            "{\"fixture\":true}", "run.geology.test");
        var provenance = new GeologicalVoxelProvenance3d(envelope, provenanceSamples);
        return new GeologicalVoxelVolumeRevision3d(envelope, provenance, coverage);
    }
}
