using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class SettledSedimentIncrementalTerrainDeposition2DTests
{
    private static (GeologicalTerrainRevision2D Terrain, BedMaterialProperties2D Sand,
        Dictionary<string, BedMaterialProperties2D> Materials) CreateTerrain()
    {
        var terrain = new GeologicalTerrainRevision2D("terrain.source",
            TerrainHeightField2D.CreatePlane(2, 2, 2d, 3d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 10d, 0d, 0d));
        var sand = new BedMaterialProperties2D(
            "sand",
            solidDensity: new MaterialPropertyEvidence(2650d, "kg/m^3", "lab:sand-density", MaterialEvidenceKind.Measured),
            porosity: new MaterialPropertyEvidence(0.25d, "1", "lab:sand-porosity", MaterialEvidenceKind.Measured));
        return (terrain, sand, new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal) { ["sand"] = sand });
    }

    private static GeologicalTimeInterval Time(double start) =>
        new(start + 1d, start, 0d, 1d, 0);

    [Test]
    public void CreateCandidate_AfterCommit_OnlyDepositsNewMassAndAdvancesWatermark()
    {
        var (terrain, sand, materials) = CreateTerrain();
        var initial = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 6d) });
        var ledger = SettledSedimentDepositionLedger2D.CreateEmpty(terrain, materials);

        var first = SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate(
            initial, ledger, "terrain.first", "event.deposit.first", Time(0d));
        Assert.That(first.NewlyDepositedMassKilograms, Is.EqualTo(6d));
        var store = new GeologicalTerrainRevisionStore2D(terrain);
        Assert.That(store.TryCommit(first.Deposition.Candidate, terrain.RevisionId, out var firstRevision), Is.True);
        var firstLedger = first.CreateCommittedLedger(firstRevision);
        Assert.That(firstLedger.GetMassKilograms(0, "sand"), Is.EqualTo(6d));

        var cumulative = new SettledSedimentInventory2D(firstRevision, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 10d) });
        var second = SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate(
            cumulative, firstLedger, "terrain.second", "event.deposit.second", Time(1d));

        Assert.That(second.NewlyDepositedMassKilograms, Is.EqualTo(4d));
        Assert.That(second.Deposition.TotalMassKilograms, Is.EqualTo(4d));
        var expectedAdditionalThickness = (4d / 2650d / (1d - 0.25d)) / 6d;
        Assert.That(second.Deposition.Candidate.Terrain.SampleCell(0, 0) - firstRevision.Terrain.SampleCell(0, 0),
            Is.EqualTo(expectedAdditionalThickness).Within(1e-12));

        Assert.That(store.TryCommit(second.Deposition.Candidate, firstRevision.RevisionId, out var secondRevision), Is.True);
        var secondLedger = second.CreateCommittedLedger(secondRevision);
        Assert.That(secondLedger.GetMassKilograms(0, "sand"), Is.EqualTo(10d));
        Assert.That(() => SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate(
            cumulative, firstLedger, "terrain.duplicate", "event.deposit.duplicate", Time(2d)),
            Throws.Nothing);
        Assert.That(() => SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate(
            cumulative, secondLedger, "terrain.duplicate", "event.deposit.duplicate", Time(2d)),
            Throws.InvalidOperationException);
    }

    [Test]
    public void CreateCandidate_RejectsDecreasedSettledMassAndStaleLedger()
    {
        var (terrain, _, materials) = CreateTerrain();
        var baseline = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 5d) });
        var ledger = SettledSedimentDepositionLedger2D.CreateBaseline(baseline);
        var decreased = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 4d) });

        Assert.Throws<InvalidOperationException>(() =>
            SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate(
                decreased, ledger, "terrain.next", "event.deposit.next", Time(0d)));

        var otherRevision = new GeologicalTerrainRevision2D("terrain.other", terrain.Terrain);
        var stale = SettledSedimentDepositionLedger2D.CreateEmpty(otherRevision, materials);
        Assert.Throws<ArgumentException>(() =>
            SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate(
                baseline, stale, "terrain.next", "event.deposit.next", Time(0d)));
    }

    [Test]
    public void CreateCommittedLedger_RejectsUnrelatedOrUncommittedRevision()
    {
        var (terrain, _, materials) = CreateTerrain();
        var settled = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 2d) });
        var candidate = SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate(
            settled, SettledSedimentDepositionLedger2D.CreateEmpty(terrain, materials),
            "terrain.next", "event.deposit.next", Time(0d));

        Assert.Throws<ArgumentException>(() => candidate.CreateCommittedLedger(terrain));
        var unrelated = new GeologicalTerrainRevision2D("terrain.unrelated", terrain.Terrain);
        Assert.Throws<ArgumentException>(() => candidate.CreateCommittedLedger(unrelated));
    }
}
