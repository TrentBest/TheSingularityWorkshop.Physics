using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class SettledSedimentTerrainDeposition2DTests
{
    private static (GeologicalTerrainRevision2D Terrain, Dictionary<string, BedMaterialProperties2D> Materials)
        CreateDefinitions(string positiveVerticalDirection = "up")
    {
        var terrain = new GeologicalTerrainRevision2D("terrain.source",
            TerrainHeightField2D.CreatePlane(2, 2, 2d, 3d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", positiveVerticalDirection, 10d, 0d, 0d));
        var sand = new BedMaterialProperties2D(
            "sand",
            solidDensity: new MaterialPropertyEvidence(2650d, "kg/m^3", "lab:sand-density", MaterialEvidenceKind.Measured),
            porosity: new MaterialPropertyEvidence(0.25d, "1", "lab:sand-porosity", MaterialEvidenceKind.Measured));
        return (terrain, new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal) { ["sand"] = sand });
    }

    [Test]
    public void CreateCandidate_AddsCellBulkThicknessAndPreservesSourceRevision()
    {
        var (terrain, materials) = CreateDefinitions();
        var inventory = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 1590d) });
        var time = new GeologicalTimeInterval(100d, 99d, 0d, 1d, 0);

        var result = SettledSedimentTerrainDeposition2D.CreateCandidate(
            inventory, "terrain.deposited", "event.deposit.001", time);

        Assert.That(result.Candidate.SourceRevision, Is.SameAs(terrain));
        Assert.That(result.Candidate.ResultRevisionId, Is.EqualTo("terrain.deposited"));
        Assert.That(result.Candidate.Terrain.SampleCell(0, 0), Is.EqualTo(10d + (0.8d / 6d)).Within(1e-12));
        Assert.That(result.Candidate.Terrain.SampleCell(1, 0), Is.EqualTo(10d).Within(1e-12));
        Assert.That(terrain.Terrain.SampleCell(0, 0), Is.EqualTo(10d));
        Assert.That(result.TotalMassKilograms, Is.EqualTo(1590d));
        Assert.That(result.TotalSolidVolumeCubicMetres, Is.EqualTo(0.6d).Within(1e-12));
        Assert.That(result.TotalPoreVolumeCubicMetres, Is.EqualTo(0.2d).Within(1e-12));
        Assert.That(result.TotalBulkVolumeCubicMetres, Is.EqualTo(0.8d).Within(1e-12));
        Assert.That(result.Candidate.GeologicalEvent.EventTypeId,
            Is.EqualTo(SettledSedimentTerrainDeposition2D.EventTypeIdentity));
        Assert.That(result.Candidate.GeologicalEvent.SourceRevisionId, Is.EqualTo("terrain.source"));
        Assert.That(result.Candidate.GeologicalEvent.ResultRevisionId, Is.EqualTo("terrain.deposited"));
    }

    [Test]
    public void CreateCandidate_RejectsDownwardPositiveVerticalConvention()
    {
        var (terrain, materials) = CreateDefinitions("down");
        var inventory = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 1590d) });

        Assert.Throws<InvalidOperationException>(() =>
            SettledSedimentTerrainDeposition2D.CreateCandidate(
                inventory, "terrain.deposited", "event.deposit.001",
                new GeologicalTimeInterval(100d, 99d, 0d, 1d, 0)));
    }

    [Test]
    public void CreateCandidate_RejectsEmptyInventoryRatherThanCreatingNoOpRevision()
    {
        var (terrain, materials) = CreateDefinitions();
        var inventory = new SettledSedimentInventory2D(terrain, materials,
            Array.Empty<SettledSedimentFraction2D>());

        Assert.Throws<ArgumentException>(() =>
            SettledSedimentTerrainDeposition2D.CreateCandidate(
                inventory, "terrain.deposited", "event.deposit.001",
                new GeologicalTimeInterval(100d, 99d, 0d, 1d, 0)));
    }

    [Test]
    public void CreateCandidate_RejectsNonMetreTerrain()
    {
        var terrain = new GeologicalTerrainRevision2D("terrain.feet",
            TerrainHeightField2D.CreatePlane(2, 2, 2d, 3d, 0d, 0d,
                "rail-layout-local", "layout-datum", "ft", "up", 0d, 0d, 0d));
        var material = new BedMaterialProperties2D(
            "sand",
            solidDensity: new MaterialPropertyEvidence(2650d, "kg/m^3", "lab:sand-density", MaterialEvidenceKind.Measured),
            porosity: new MaterialPropertyEvidence(0.25d, "1", "lab:sand-porosity", MaterialEvidenceKind.Measured));
        var inventory = new SettledSedimentInventory2D(terrain,
            new Dictionary<string, BedMaterialProperties2D> { ["sand"] = material },
            new[] { new SettledSedimentFraction2D(0, "sand", 1d) });

        Assert.Throws<ArgumentException>(() =>
            SettledSedimentTerrainDeposition2D.CreateCandidate(
                inventory, "terrain.deposited", "event.deposit.001",
                new GeologicalTimeInterval(100d, 99d, 0d, 1d, 0)));
    }
}
