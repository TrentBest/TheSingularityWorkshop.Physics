using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class MaterialResolvedSedimentSettling2DTests
{
    private static (MaterialResolvedSedimentInventory2D Inventory, SettledSedimentInventory2D Settled,
        TerrainHydrodynamicsGridAlignment2D Alignment) CreateCase(
        MaterialPropertyEvidence? sandSettlingVelocity = null,
        MaterialPropertyEvidence? siltSettlingVelocity = null,
        double[]? depths = null,
        SuspendedSedimentFraction2D[]? fractions = null)
    {
        const int width = 2;
        const int height = 2;
        var terrain = new GeologicalTerrainRevision2D("terrain.settling",
            TerrainHeightField2D.CreatePlane(width, height, 1d, 1d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 0d, 0d, 0d));
        var materials = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal)
        {
            ["sand"] = new("sand", settlingVelocity: sandSettlingVelocity),
            ["silt"] = new("silt", settlingVelocity: siltSettlingVelocity)
        };
        var bed = new BedSedimentInventory2D(terrain,
            new[] { "sand", "sand", "sand", "sand" }, materials,
            new[] { 1d, 1d, 1d, 1d }, new double[4], new[] { 1d, 1d, 1d, 1d }, new double[4]);
        var suspended = new SuspendedSedimentInventory2D(terrain, materials,
            fractions ?? new[]
            {
                new SuspendedSedimentFraction2D(0, "sand", 10d),
                new SuspendedSedimentFraction2D(1, "silt", 4d)
            });
        var inventory = new MaterialResolvedSedimentInventory2D(bed, suspended);
        var settled = new SettledSedimentInventory2D(terrain, materials,
            new[] { new SettledSedimentFraction2D(0, "sand", 1d) });
        var h = depths ?? new[] { 2d, 1d, 1d, 1d };
        var snapshot = new BathymetricShallowWaterSnapshot2D(
            width, height, 1d, 1d, 0.01d, 0, 0d, h.Sum(),
            h, new double[4], h, new double[4], new double[4]);
        var alignment = new TerrainHydrodynamicsGridAlignment2D(
            terrain, snapshot, 0, 0, "rail-layout-local", "layout-datum", "up");
        return (inventory, settled, alignment);
    }

    private static double Total(MaterialResolvedSedimentInventory2D inventory, SettledSedimentInventory2D settled) =>
        inventory.SuspendedInventory.Fractions.Sum(f => f.MassKilograms) +
        settled.Fractions.Sum(f => f.MassKilograms);

    [Test]
    public void Advance_UsesEvidenceBackedVelocityAndConservesSuspendedPlusSettledMass()
    {
        var evidenceSand = new MaterialPropertyEvidence(0.5d, "m/s", "lab:sand-column-01", MaterialEvidenceKind.Measured);
        var evidenceSilt = new MaterialPropertyEvidence(0.25d, "m/s", "lab:silt-column-02", MaterialEvidenceKind.Measured);
        var (initial, settled, alignment) = CreateCase(evidenceSand, evidenceSilt);
        var before = Total(initial, settled);

        var result = MaterialResolvedSedimentSettling2D.Advance(initial, settled, alignment, 2d);

        Assert.That(result.Transfers, Has.Count.EqualTo(2));
        Assert.That(result.Transfers[0].MassKilograms, Is.EqualTo(5d));
        Assert.That(result.Transfers[1].MassKilograms, Is.EqualTo(2d));
        Assert.That(result.UpdatedInventory.SuspendedInventory.GetMassKilograms(0, "sand"), Is.EqualTo(5d));
        Assert.That(result.UpdatedSettledInventory.GetMassKilograms(0, "sand"), Is.EqualTo(6d));
        Assert.That(result.UpdatedInventory.SuspendedInventory.GetMassKilograms(1, "silt"), Is.EqualTo(2d));
        Assert.That(Total(result.UpdatedInventory, result.UpdatedSettledInventory), Is.EqualTo(before).Within(1e-12));
        Assert.That(result.UpdatedInventory.BedInventory, Is.SameAs(initial.BedInventory));
        Assert.That(result.UpdatedInventory.TerrainRevision, Is.SameAs(initial.TerrainRevision));
    }

    [Test]
    public void Advance_ZeroSettlingVelocityLeavesMassSuspended()
    {
        var zero = new MaterialPropertyEvidence(0d, "m/s", "lab:nonsettling-tracer", MaterialEvidenceKind.Measured);
        var (initial, settled, alignment) = CreateCase(zero, zero);
        var result = MaterialResolvedSedimentSettling2D.Advance(initial, settled, alignment, 100d);
        Assert.That(result.Transfers, Is.Empty);
        Assert.That(Total(result.UpdatedInventory, result.UpdatedSettledInventory), Is.EqualTo(Total(initial, settled)));
    }

    [Test]
    public void Advance_FullySettlesWhenSettlingDistanceExceedsWaterDepth()
    {
        var fast = new MaterialPropertyEvidence(10d, "m/s", "lab:rapid-settling-test", MaterialEvidenceKind.Assumed);
        var (initial, settled, alignment) = CreateCase(fast, fast);
        var result = MaterialResolvedSedimentSettling2D.Advance(initial, settled, alignment, 1d);
        Assert.That(result.UpdatedInventory.SuspendedInventory.Fractions, Is.Empty);
        Assert.That(Total(result.UpdatedInventory, result.UpdatedSettledInventory), Is.EqualTo(Total(initial, settled)));
    }

    [Test]
    public void Advance_RejectsMissingSettlingVelocityRatherThanInventingOne()
    {
        var (initial, settled, alignment) = CreateCase();
        Assert.Throws<InvalidOperationException>(() =>
            MaterialResolvedSedimentSettling2D.Advance(initial, settled, alignment, 1d));
    }

    [Test]
    public void Advance_RejectsSuspendedMassInDryCell()
    {
        var velocity = new MaterialPropertyEvidence(0.1d, "m/s", "lab:settling", MaterialEvidenceKind.Measured);
        var (initial, settled, alignment) = CreateCase(velocity, velocity, depths: new[] { 0d, 1d, 1d, 1d });
        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentSettling2D.Advance(initial, settled, alignment, 1d));
    }

    [Test]
    public void Advance_RejectsSettledInventoryFromDifferentTerrainRevision()
    {
        var velocity = new MaterialPropertyEvidence(0.1d, "m/s", "lab:settling", MaterialEvidenceKind.Measured);
        var (initial, _, alignment) = CreateCase(velocity, velocity);
        var otherTerrain = new GeologicalTerrainRevision2D("terrain.other-settling",
            TerrainHeightField2D.CreatePlane(2, 2, 1d, 1d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 0d, 0d, 0d));
        var otherSettled = new SettledSedimentInventory2D(otherTerrain,
            initial.SuspendedInventory.Materials, Array.Empty<SettledSedimentFraction2D>());
        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentSettling2D.Advance(initial, otherSettled, alignment, 1d));
    }

    [Test]
    public void Advance_RejectsInvalidTimeStep()
    {
        var velocity = new MaterialPropertyEvidence(0.1d, "m/s", "lab:settling", MaterialEvidenceKind.Measured);
        var (initial, settled, alignment) = CreateCase(velocity, velocity);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialResolvedSedimentSettling2D.Advance(initial, settled, alignment, 0d));
    }
}
