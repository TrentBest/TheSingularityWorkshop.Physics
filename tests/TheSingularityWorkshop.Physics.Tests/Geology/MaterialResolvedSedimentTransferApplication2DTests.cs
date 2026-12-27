using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class MaterialResolvedSedimentTransferApplication2DTests
{
    private static GeologicalTerrainRevision2D CreateTerrain() =>
        new("terrain.transfer", TerrainHeightField2D.CreatePlane(
            2, 2, 2d, 3d, 100d, 200d,
            "rail-layout-local", "layout-datum", "m", "up",
            10d, 0d, 0d));

    private static Dictionary<string, BedMaterialProperties2D> Materials() =>
        new(StringComparer.Ordinal)
        {
            ["gravel"] = new BedMaterialProperties2D("gravel"),
            ["sand"] = new BedMaterialProperties2D("sand"),
            ["silt"] = new BedMaterialProperties2D("silt")
        };

    private static MaterialResolvedSedimentInventory2D Initial()
    {
        var terrain = CreateTerrain();
        var materials = Materials();
        var bed = new BedSedimentInventory2D(terrain,
            new[] { "gravel", "gravel", "sand", "sand" }, materials,
            new[] { 1d, 2d, 3d, 4d }, new[] { 0.2d, 0.4d, 0.6d, 0.8d },
            new[] { 0.5d, 1d, 1.5d, 2d }, new[] { 0d, 0d, 0d, 0d });
        var suspended = new SuspendedSedimentInventory2D(terrain, materials, new[]
        {
            new SuspendedSedimentFraction2D(0, "sand", 2d),
            new SuspendedSedimentFraction2D(0, "silt", 1d)
        });
        return new MaterialResolvedSedimentInventory2D(bed, suspended);
    }

    [Test]
    public void Apply_DebitsDonorAndCreditsReceiverWithoutChangingMaterialIdentity()
    {
        var initial = Initial();

        var result = MaterialResolvedSedimentTransferApplication2D.Apply(
            initial, 2d,
            new[] { new SedimentCellTransfer2D(0, 1, "sand", 0.75d) },
            Array.Empty<SedimentBoundaryTransfer2D>());

        Assert.That(result.SuspendedInventory.GetMassKilograms(0, "sand"), Is.EqualTo(1.25d));
        Assert.That(result.SuspendedInventory.GetMassKilograms(1, "sand"), Is.EqualTo(0.75d));
        Assert.That(result.SuspendedInventory.GetMassKilograms(1, "gravel"), Is.Zero);
        Assert.That(result.BedInventory, Is.SameAs(initial.BedInventory));
        Assert.That(result.TerrainRevision, Is.SameAs(initial.TerrainRevision));
        Assert.That(initial.SuspendedInventory.GetMassKilograms(0, "sand"), Is.EqualTo(2d));
    }

    [Test]
    public void Apply_IncomingMassCannotFundOutgoingTransferInSameInterval()
    {
        var initial = Initial();

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentTransferApplication2D.Apply(
                initial, 1d,
                new[] { new SedimentCellTransfer2D(0, 1, "sand", 2.1d) },
                new[] { new SedimentBoundaryTransfer2D(0, SedimentBoundaryTransferDirection2D.Inflow, "sand", 1d) }));
    }

    [Test]
    public void Apply_PreservesBoundaryInflowMaterialIdentity()
    {
        var initial = Initial();

        var result = MaterialResolvedSedimentTransferApplication2D.Apply(
            initial, 1d,
            Array.Empty<SedimentCellTransfer2D>(),
            new[] { new SedimentBoundaryTransfer2D(3, SedimentBoundaryTransferDirection2D.Inflow, "silt", 0.4d) });

        Assert.That(result.SuspendedInventory.GetMassKilograms(3, "silt"), Is.EqualTo(0.4d));
        Assert.That(result.SuspendedInventory.GetMassKilograms(3, "sand"), Is.Zero);
    }

    [Test]
    public void Apply_JointlyLimitsInternalAndBoundaryOutflowToInitialMaterialMass()
    {
        var initial = Initial();

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentTransferApplication2D.Apply(
                initial, 1d,
                new[] { new SedimentCellTransfer2D(0, 1, "sand", 1.5d) },
                new[] { new SedimentBoundaryTransfer2D(0, SedimentBoundaryTransferDirection2D.Outflow, "sand", 0.6d) }));
    }

    [Test]
    public void Apply_RejectsDiagonalAndUnknownMaterialTransfers()
    {
        var initial = Initial();

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentTransferApplication2D.Apply(
                initial, 1d,
                new[] { new SedimentCellTransfer2D(0, 3, "sand", 0.1d) },
                Array.Empty<SedimentBoundaryTransfer2D>()));

        Assert.Throws<ArgumentException>(() =>
            MaterialResolvedSedimentTransferApplication2D.Apply(
                initial, 1d,
                new[] { new SedimentCellTransfer2D(0, 1, "clay", 0.1d) },
                Array.Empty<SedimentBoundaryTransfer2D>()));
    }
}
