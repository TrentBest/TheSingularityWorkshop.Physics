using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class MaterialResolvedSedimentDepositionRebase2DTests
{
    [Test]
    public void Rebind_PreservesEverySedimentQuantityOnExactCommittedDepositionRevision()
    {
        var terrain = new GeologicalTerrainRevision2D("terrain.source",
            TerrainHeightField2D.CreatePlane(2, 2, 2d, 3d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 10d, 0d, 0d));
        var sand = new BedMaterialProperties2D(
            "sand",
            solidDensity: new MaterialPropertyEvidence(2650d, "kg/m^3", "lab:sand-density", MaterialEvidenceKind.Measured),
            porosity: new MaterialPropertyEvidence(0.25d, "1", "lab:sand-porosity", MaterialEvidenceKind.Measured),
            settlingVelocity: new MaterialPropertyEvidence(0.001d, "m/s", "lab:sand-settling", MaterialEvidenceKind.Measured));
        var materials = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal) { ["sand"] = sand };

        var bed = new BedSedimentInventory2D(
            terrain,
            new[] { "sand", "sand", "sand", "sand" },
            materials,
            new[] { 1d, 2d, 3d, 4d },
            new[] { 0.2d, 0.4d, 0.6d, 0.8d },
            new[] { 0.5d, 1d, 1.5d, 2d },
            new[] { 0d, 0d, 0d, 0d });
        var suspended = new SuspendedSedimentInventory2D(terrain, materials,
            new[] { new SuspendedSedimentFraction2D(1, "sand", 12d) });
        var inventory = new MaterialResolvedSedimentInventory2D(bed, suspended);
        var settled = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 6d) });

        var deposition = SettledSedimentTerrainDeposition2D.CreateCandidate(
            settled, "terrain.deposited", "event.deposit.001",
            new GeologicalTimeInterval(100d, 99d, 0d, 1d, 0));
        var store = new GeologicalTerrainRevisionStore2D(terrain);
        Assert.That(store.TryCommit(deposition.Candidate, terrain.RevisionId, out var committed), Is.True);

        var result = MaterialResolvedSedimentDepositionRebase2D.Rebind(inventory, settled, committed);

        Assert.That(result.TerrainRevision, Is.SameAs(committed));
        Assert.That(result.Inventory.TerrainRevision, Is.SameAs(committed));
        Assert.That(result.SettledInventory.TerrainRevision, Is.SameAs(committed));
        Assert.That(result.Inventory.BedInventory.BedSolidVolumeCubicMetres, Is.EqualTo(new[] { 1d, 2d, 3d, 4d }));
        Assert.That(result.Inventory.BedInventory.BedPoreVolumeCubicMetres, Is.EqualTo(new[] { 0.2d, 0.4d, 0.6d, 0.8d }));
        Assert.That(result.Inventory.BedInventory.ErodibleSolidVolumeCubicMetres, Is.EqualTo(new[] { 0.5d, 1d, 1.5d, 2d }));
        Assert.That(result.Inventory.SuspendedInventory.Fractions, Is.EqualTo(suspended.Fractions));
        Assert.That(result.SettledInventory.Fractions, Is.EqualTo(settled.Fractions));
        Assert.That(result.Inventory.SuspendedInventory.Fractions[0].MassKilograms, Is.EqualTo(12d));
        Assert.That(result.SettledInventory.Fractions[0].MassKilograms, Is.EqualTo(6d));
        Assert.That(result.Inventory.SuspendedInventory.Materials["sand"], Is.SameAs(sand));
        Assert.That(result.SettledInventory.Materials["sand"], Is.SameAs(sand));
        Assert.That(terrain.Terrain.SampleCell(0, 0), Is.EqualTo(10d));
        Assert.That(committed.Terrain.SampleCell(0, 0), Is.GreaterThan(10d));
    }

    [Test]
    public void Rebind_RejectsRevisionThatIsNotTheExactDepositionChild()
    {
        var terrain = new GeologicalTerrainRevision2D("terrain.source",
            TerrainHeightField2D.CreatePlane(2, 2, 1d, 1d, 0d, 0d,
                "frame", "datum", "m", "up", 0d, 0d, 0d));
        var material = new BedMaterialProperties2D("sand");
        var materials = new Dictionary<string, BedMaterialProperties2D> { ["sand"] = material };
        var bed = new BedSedimentInventory2D(terrain,
            new[] { "sand", "sand", "sand", "sand" }, materials,
            new[] { 0d, 0d, 0d, 0d }, new[] { 0d, 0d, 0d, 0d },
            new[] { 0d, 0d, 0d, 0d }, new[] { 0d, 0d, 0d, 0d });
        var suspended = new SuspendedSedimentInventory2D(terrain, materials, Array.Empty<SuspendedSedimentFraction2D>());
        var inventory = new MaterialResolvedSedimentInventory2D(bed, suspended);
        var settled = new SettledSedimentInventory2D(terrain, materials, Array.Empty<SettledSedimentFraction2D>());

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentDepositionRebase2D.Rebind(inventory, settled, terrain));
    }
}
