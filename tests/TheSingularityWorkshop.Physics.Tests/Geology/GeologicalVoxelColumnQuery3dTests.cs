using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class GeologicalVoxelColumnQuery3dTests
{
    private static GeologicalVoxelVolumeRevision3d CreateRevision(
        GeologicalVoxelCoverage3d? coverage = null,
        double originZ = -5d,
        double voxelSize = 0.5d)
    {
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(-10d, 20d, originZ), voxelSize, 8);
        volume.SetMaterial(new GridCoordinate3i(2, 3, -1), 17);
        volume.SetMaterial(new GridCoordinate3i(2, 3, 0), 17);
        volume.SetMaterial(new GridCoordinate3i(2, 3, 1), 17);
        volume.SetMaterial(new GridCoordinate3i(2, 3, 3), 22);
        var envelope = new SparseMaterialVoxelVolumeEnvelope3d(
            volume.CaptureSnapshot(), "region", "dataset", "revision-column",
            "frame", "m", "X=east;Y=north;Z=up", "datum", "up",
            "materials.v1", "repo", "source", "model", "1",
            "algorithm", "1", "{}", "run");
        var provenance = new GeologicalVoxelProvenance3d(envelope, new[]
        {
            new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(2, 3, -1), "layer-a", 17, "event-a"),
            new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(2, 3, 0), "layer-a", 17, "event-a"),
            new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(2, 3, 1), "layer-a", 17, "event-b"),
            new GeologicalVoxelProvenanceSample3d(new GridCoordinate3i(2, 3, 3), "layer-b", 22, "event-c")
        });
        return new GeologicalVoxelVolumeRevision3d(envelope, provenance, coverage);
    }

    [Test]
    public void QueryVoxelColumn_GroupsOnlyAdjacentMatchingMaterialAndProvenance()
    {
        var coverage = new GeologicalVoxelCoverage3d(
            new GridCoordinate3i(2, 3, -2),
            new GridCoordinate3i(2, 3, 3));
        var result = CreateRevision(coverage).QueryVoxelColumn(2, 3, -2, 4);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(GeologicalVoxelColumnQueryStatus3d.Complete));
            Assert.That(result.RevisionId, Is.EqualTo("revision-column"));
            Assert.That(result.DatasetId, Is.EqualTo("dataset"));
            Assert.That(result.CoordinateFrameId, Is.EqualTo("frame"));
            Assert.That(result.LinearUnit, Is.EqualTo("m"));
            Assert.That(result.AxisConvention, Is.EqualTo("X=east;Y=north;Z=up"));
            Assert.That(result.VerticalDatum, Is.EqualTo("datum"));
            Assert.That(result.VerticalPositiveDirection, Is.EqualTo("up"));
            Assert.That(result.MaterialCatalogId, Is.EqualTo("materials.v1"));
            Assert.That(result.Intervals, Has.Count.EqualTo(6));
            Assert.That(result.Intervals[0].Status, Is.EqualTo(GeologicalVoxelColumnIntervalStatus3d.KnownEmpty));
            Assert.That(result.Intervals[0].MinimumVoxelZInclusive, Is.EqualTo(-2));
            Assert.That(result.Intervals[1].Status, Is.EqualTo(GeologicalVoxelColumnIntervalStatus3d.Supported));
            Assert.That(result.Intervals[1].MinimumVoxelZInclusive, Is.EqualTo(-1));
            Assert.That(result.Intervals[1].MaximumVoxelZInclusive, Is.EqualTo(0));
            Assert.That(result.Intervals[1].MaterialId, Is.EqualTo(17));
            Assert.That(result.Intervals[1].Provenance!.Value.FormationEventId, Is.EqualTo("event-a"));
            Assert.That(result.Intervals[2].MinimumVoxelZInclusive, Is.EqualTo(1));
            Assert.That(result.Intervals[2].MaximumVoxelZInclusive, Is.EqualTo(1));
            Assert.That(result.Intervals[2].Provenance!.Value.FormationEventId, Is.EqualTo("event-b"));
            Assert.That(result.Intervals[3].Status, Is.EqualTo(GeologicalVoxelColumnIntervalStatus3d.KnownEmpty));
            Assert.That(result.Intervals[4].MinimumVoxelZInclusive, Is.EqualTo(3));
            Assert.That(result.Intervals[4].MaterialId, Is.EqualTo(22));
            Assert.That(result.Intervals[5].Status, Is.EqualTo(GeologicalVoxelColumnIntervalStatus3d.OutsideCoverage));
            Assert.That(result.Intervals[5].MaximumVoxelZInclusive, Is.EqualTo(4));
        });
    }

    [Test]
    public void QueryVoxelColumn_WithoutCoveragePreservesUnknown()
    {
        var result = CreateRevision().QueryVoxelColumn(2, 3, 2, 2);
        Assert.That(result.Intervals.Single().Status, Is.EqualTo(GeologicalVoxelColumnIntervalStatus3d.Unknown));
    }

    [Test]
    public void QueryVoxelColumn_UsesNumericWorldZBoundaries()
    {
        var result = CreateRevision().QueryVoxelColumn(2, 3, -1, 0);
        Assert.Multiple(() =>
        {
            Assert.That(result.Intervals.Single().MinimumWorldZBoundary, Is.EqualTo(-5.5d));
            Assert.That(result.Intervals.Single().MaximumWorldZBoundary, Is.EqualTo(-4.5d));
        });
    }

    [Test]
    public void QueryVoxelColumn_RejectsReversedBoundsAndOversizedScans()
    {
        var revision = CreateRevision();
        Assert.Throws<ArgumentException>(() => revision.QueryVoxelColumn(2, 3, 1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => revision.QueryVoxelColumn(2, 3, int.MinValue, int.MaxValue));
        Assert.Throws<ArgumentOutOfRangeException>(() => revision.QueryVoxelColumn(2, 3, 0, 0, 0));
    }

    [Test]
    public void QueryVoxelColumn_ReturnsNumericalFailureWhenWorldBoundaryOverflows()
    {
        var result = CreateRevision(originZ: double.MaxValue, voxelSize: double.MaxValue)
            .QueryVoxelColumn(2, 3, 0, 0);
        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(GeologicalVoxelColumnQueryStatus3d.NumericalFailure));
            Assert.That(result.Intervals, Is.Empty);
        });
    }
}
