using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class MaterialResolvedSuspendedSedimentAdvection2DTests
{
    private static (MaterialResolvedSedimentInventory2D Inventory, TerrainHydrodynamicsGridAlignment2D Alignment)
        CreateCase(double[]? depths = null, double[]? velocityX = null, double[]? velocityY = null,
            SuspendedSedimentFraction2D[]? fractions = null)
    {
        const int width = 3;
        const int height = 2;
        const double dx = 2d;
        const double dy = 3d;
        var terrain = new GeologicalTerrainRevision2D("terrain.advection",
            TerrainHeightField2D.CreatePlane(width, height, dx, dy, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 10d, 0d, 0d));
        var materials = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal)
        {
            ["gravel"] = new("gravel"),
            ["sand"] = new("sand"),
            ["silt"] = new("silt")
        };
        var bed = new BedSedimentInventory2D(terrain,
            Enumerable.Repeat("gravel", width * height).ToArray(), materials,
            Enumerable.Repeat(1d, width * height).ToArray(),
            new double[width * height],
            Enumerable.Repeat(1d, width * height).ToArray(),
            new double[width * height]);
        var suspended = new SuspendedSedimentInventory2D(terrain, materials,
            fractions ?? new[]
            {
                new SuspendedSedimentFraction2D(0, "sand", 4d),
                new SuspendedSedimentFraction2D(1, "silt", 8d),
                new SuspendedSedimentFraction2D(2, "sand", 2d)
            });
        var inventory = new MaterialResolvedSedimentInventory2D(bed, suspended);
        var h = depths ?? Enumerable.Repeat(1d, width * height).ToArray();
        var u = velocityX ?? Enumerable.Repeat(1d, width * height).ToArray();
        var v = velocityY ?? new double[width * height];
        var bedElevation = Enumerable.Repeat(10d, width * height).ToArray();
        var snapshot = new BathymetricShallowWaterSnapshot2D(
            width, height, dx, dy, 0.01d, 0, 0d, h.Sum() * dx * dy,
            h, bedElevation, h.Select(value => 10d + value).ToArray(), u, v);
        var alignment = new TerrainHydrodynamicsGridAlignment2D(
            terrain, snapshot, 0, 0, "rail-layout-local", "layout-datum", "up");
        return (inventory, alignment);
    }

    private static double TotalSuspended(MaterialResolvedSedimentInventory2D inventory) =>
        inventory.SuspendedInventory.Fractions.Sum(fraction => fraction.MassKilograms);

    [Test]
    public void Advance_UsesPositiveXUpwindFluxAndPreservesMaterialIdentity()
    {
        var (initial, alignment) = CreateCase();

        var result = MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 0.25d);

        Assert.That(result.CellTransfers, Has.Count.EqualTo(2));
        Assert.That(result.CellTransfers.Any(t => t.SourceCellIndex == 0 && t.DestinationCellIndex == 1 &&
            t.MaterialId == "sand" && t.MassKilograms == 0.5d), Is.True);
        Assert.That(result.UpdatedInventory.SuspendedInventory.GetMassKilograms(0, "sand"), Is.EqualTo(3.5d));
        Assert.That(result.UpdatedInventory.SuspendedInventory.GetMassKilograms(1, "sand"), Is.EqualTo(0.5d));
        Assert.That(result.UpdatedInventory.SuspendedInventory.GetMassKilograms(1, "silt"), Is.EqualTo(7d));
        Assert.That(result.UpdatedInventory.BedInventory, Is.SameAs(initial.BedInventory));
        Assert.That(result.UpdatedInventory.TerrainRevision, Is.SameAs(initial.TerrainRevision));
        Assert.That(result.MaximumCourantNumber, Is.EqualTo(0.125d).Within(1e-14));
    }

    [Test]
    public void Advance_ConservesSuspendedMassInClosedDomain()
    {
        var (initial, alignment) = CreateCase();
        var before = TotalSuspended(initial);

        var result = MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 0.25d);

        Assert.That(TotalSuspended(result.UpdatedInventory), Is.EqualTo(before).Within(1e-12));
        Assert.That(result.CellTransfers, Is.Not.Empty);
    }

    [Test]
    public void Advance_UsesNegativeXVelocityToReverseDonorDirection()
    {
        var (initial, alignment) = CreateCase(velocityX: Enumerable.Repeat(-1d, 6).ToArray());

        var result = MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 0.25d);

        Assert.That(result.CellTransfers.Any(t => t.SourceCellIndex == 1 && t.DestinationCellIndex == 0 &&
            t.MaterialId == "silt" && t.MassKilograms == 1d), Is.True);
    }

    [Test]
    public void Advance_UsesYFaceLengthForVerticalTransportOnNonSquareCells()
    {
        var (initial, alignment) = CreateCase(velocityX: new double[6],
            velocityY: Enumerable.Repeat(1d, 6).ToArray());

        var result = MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 0.25d);

        Assert.That(result.CellTransfers.Any(t => t.SourceCellIndex == 0 && t.DestinationCellIndex == 3 &&
            t.MaterialId == "sand" && t.MassKilograms == 1d / 3d), Is.True);
        Assert.That(TotalSuspended(result.UpdatedInventory), Is.EqualTo(TotalSuspended(initial)).Within(1e-12));
    }

    [Test]
    public void Advance_RejectsCourantNumberAboveDeclaredLimitWithoutChangingInput()
    {
        var (initial, alignment) = CreateCase();
        var before = TotalSuspended(initial);

        Assert.Throws<InvalidOperationException>(() =>
            MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 1d));

        Assert.That(TotalSuspended(initial), Is.EqualTo(before));
    }

    [Test]
    public void Advance_RejectsSuspendedSedimentInDryCell()
    {
        var depths = Enumerable.Repeat(1d, 6).ToArray();
        depths[0] = 0d;
        var (initial, alignment) = CreateCase(depths: depths);

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 0.1d));
    }

    [Test]
    public void Advance_RejectsInventoryFromDifferentTerrainRevision()
    {
        var (_, alignment) = CreateCase();
        var otherTerrain = new GeologicalTerrainRevision2D("terrain.other",
            TerrainHeightField2D.CreatePlane(3, 2, 2d, 3d, 0d, 0d,
                "rail-layout-local", "layout-datum", "m", "up", 10d, 0d, 0d));
        var materials = new Dictionary<string, BedMaterialProperties2D>(StringComparer.Ordinal)
        {
            ["gravel"] = new("gravel")
        };
        var bed = new BedSedimentInventory2D(otherTerrain, Enumerable.Repeat("gravel", 6).ToArray(),
            materials, Enumerable.Repeat(1d, 6).ToArray(), new double[6],
            Enumerable.Repeat(1d, 6).ToArray(), new double[6]);
        var suspended = new SuspendedSedimentInventory2D(otherTerrain, materials,
            new[] { new SuspendedSedimentFraction2D(0, "gravel", 1d) });
        var otherInventory = new MaterialResolvedSedimentInventory2D(bed, suspended);

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSuspendedSedimentAdvection2D.Advance(otherInventory, alignment, 0.1d));
    }

    [Test]
    public void Advance_RejectsInvalidTimeAndCourantLimit()
    {
        var (initial, alignment) = CreateCase();

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            MaterialResolvedSuspendedSedimentAdvection2D.Advance(initial, alignment, 0.1d, 1.01d));
    }
}
