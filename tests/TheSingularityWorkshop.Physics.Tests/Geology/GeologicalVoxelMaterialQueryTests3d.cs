using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class GeologicalVoxelMaterialQueryTests3d
{
    private static GeologicalVoxelVolumeRevision3d CreateRevision(GeologicalVoxelCoverage3d? coverage = null)
    {
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(-10d, 20d, -5d), 0.5d, 8);
        var voxel = new GridCoordinate3i(0, 0, 0);
        volume.SetMaterial(voxel, 17);
        var envelope = new SparseMaterialVoxelVolumeEnvelope3d(
            volume.CaptureSnapshot(), "region", "dataset", "revision-7",
            "frame", "m", "X=east;Y=north;Z=up", "datum", "up",
            "materials.v1", "repo", "source", "model", "1",
            "algorithm", "1", "{}", "run");
        var provenance = new GeologicalVoxelProvenance3d(envelope, new[]
        {
            new GeologicalVoxelProvenanceSample3d(voxel, "layer-2", 17, "formation-3")
        });
        return new GeologicalVoxelVolumeRevision3d(envelope, provenance, coverage);
    }

    [Test]
    public void QueryMaterialAt_ReturnsExactRevisionMaterialAndProvenance()
    {
        var revision = CreateRevision();

        var result = revision.QueryMaterialAt(new Vector3d(-9.75d, 20.25d, -4.75d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(GeologicalVoxelMaterialQueryStatus3d.Supported));
            Assert.That(result.RevisionId, Is.EqualTo("revision-7"));
            Assert.That(result.DatasetId, Is.EqualTo("dataset"));
            Assert.That(result.Voxel, Is.EqualTo(new GridCoordinate3i(0, 0, 0)));
            Assert.That(result.MaterialId, Is.EqualTo(17));
            Assert.That(result.Provenance!.Value.LayerId, Is.EqualTo("layer-2"));
            Assert.That(result.Provenance.Value.FormationEventId, Is.EqualTo("formation-3"));
            Assert.That(result.CoordinateFrameId, Is.EqualTo("frame"));
            Assert.That(result.LinearUnit, Is.EqualTo("m"));
            Assert.That(result.MaterialCatalogId, Is.EqualTo("materials.v1"));
        });
    }

    [Test]
    public void QueryMaterialAt_AbsentVoxelWithoutCoverageIsUnknownRatherThanAssumedEmpty()
    {
        var revision = CreateRevision();

        var result = revision.QueryMaterialAt(new Vector3d(-9.25d, 20.25d, -4.75d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(GeologicalVoxelMaterialQueryStatus3d.Unknown));
            Assert.That(result.Voxel, Is.EqualTo(new GridCoordinate3i(1, 0, 0)));
            Assert.That(result.MaterialId, Is.Null);
            Assert.That(result.Provenance, Is.Null);
        });
    }

    [Test]
    public void QueryMaterialAt_AbsentVoxelInsideDeclaredCoverageIsKnownEmpty()
    {
        var coverage = new GeologicalVoxelCoverage3d(
            new GridCoordinate3i(0, 0, 0),
            new GridCoordinate3i(2, 2, 2));
        var revision = CreateRevision(coverage);

        var result = revision.QueryMaterialAt(new Vector3d(-9.25d, 20.25d, -4.75d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(GeologicalVoxelMaterialQueryStatus3d.KnownEmpty));
            Assert.That(result.Voxel, Is.EqualTo(new GridCoordinate3i(1, 0, 0)));
            Assert.That(result.MaterialId, Is.Null);
            Assert.That(result.Provenance, Is.Null);
        });
    }

    [Test]
    public void QueryMaterialAt_AbsentVoxelOutsideDeclaredCoverageIsOutsideCoverage()
    {
        var coverage = new GeologicalVoxelCoverage3d(
            new GridCoordinate3i(0, 0, 0),
            new GridCoordinate3i(0, 0, 0));
        var revision = CreateRevision(coverage);

        var result = revision.QueryMaterialAt(new Vector3d(-9.25d, 20.25d, -4.75d));

        Assert.That(result.Status, Is.EqualTo(GeologicalVoxelMaterialQueryStatus3d.OutsideCoverage));
    }

    [Test]
    public void GeologicalVoxelCoverage_RejectsBoundsThatExcludeOccupiedSamples()
    {
        var coverage = new GeologicalVoxelCoverage3d(
            new GridCoordinate3i(1, 0, 0),
            new GridCoordinate3i(2, 2, 2));

        Assert.Throws<ArgumentException>(() => CreateRevision(coverage));
    }

    [Test]
    public void QueryMaterialAt_ReportsUnrepresentableFiniteCoordinatesAsNumericalFailure()
    {
        var revision = CreateRevision();

        var overflow = revision.QueryMaterialAt(new Vector3d(double.MaxValue, 20d, -5d));

        Assert.Multiple(() =>
        {
            Assert.That(overflow.Status, Is.EqualTo(GeologicalVoxelMaterialQueryStatus3d.NumericalFailure));
            Assert.That(overflow.MaterialId, Is.Null);
        });
    }

    [Test]
    public void Vector3d_RejectsNonFiniteWorldCoordinatesBeforeQuery()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Vector3d(double.NaN, 20d, -5d));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Vector3d(0d, double.PositiveInfinity, 0d));
    }
}
