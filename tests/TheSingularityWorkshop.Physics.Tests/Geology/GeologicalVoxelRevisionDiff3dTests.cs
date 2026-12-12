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
