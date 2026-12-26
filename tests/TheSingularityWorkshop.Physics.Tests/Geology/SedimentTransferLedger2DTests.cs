using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class SedimentTransferLedger2DTests
{
    private static BedSedimentInventory2D Inventory(double[]? suspended = null) =>
        new(
            new GeologicalTerrainRevision2D("terrain.transfer.1", TerrainHeightField2D.CreatePlane(
                2, 2, 1d, 1d, 0d, 0d, "transfer-local", "transfer-datum", "m", "up", 0d, 0d, 0d)),
            new[] { "gravel", "gravel", "gravel", "gravel" },
            new Dictionary<string, BedMaterialProperties2D>
            {
                ["gravel"] = new BedMaterialProperties2D("gravel")
            },
            new[] { 1d, 1d, 1d, 1d },
            new[] { 0d, 0d, 0d, 0d },
            new[] { 1d, 1d, 1d, 1d },
            suspended ?? new[] { 5d, 5d, 5d, 5d });

    [Test]
    public void Constructor_AccountsInternalTransfersAndBoundaryExchangePerCell()
    {
        var inventory = Inventory();
        var ledger = new SedimentTransferLedger2D(
            inventory,
            0.25d,
            new[]
            {
                new SedimentCellTransfer2D(0, 1, "gravel", 2d),
                new SedimentCellTransfer2D(1, 3, "gravel", 1d)
            },
            new[]
            {
                new SedimentBoundaryTransfer2D(2, SedimentBoundaryTransferDirection2D.Inflow, "gravel", 4d),
                new SedimentBoundaryTransfer2D(3, SedimentBoundaryTransferDirection2D.Outflow, "gravel", 1d)
            });

        Assert.That(ledger.Schema, Is.EqualTo(SedimentTransferLedger2D.SchemaId));
        Assert.That(ledger.InitialInventory, Is.SameAs(inventory));
        Assert.That(ledger.DeltaTimeSeconds, Is.EqualTo(0.25d));
        Assert.That(ledger.BoundaryInputKilograms, Is.EqualTo(4d));
        Assert.That(ledger.BoundaryOutputKilograms, Is.EqualTo(1d));
        Assert.That(ledger.CellNetMassChangeKilograms, Is.EqualTo(new[] { -2d, 1d, 4d, 0d }));
    }

    [Test]
    public void Constructor_JointlyLimitsAllInternalAndBoundaryDonorOutflows()
    {
        var inventory = Inventory(new[] { 2d, 5d, 5d, 5d });

        Assert.Throws<ArgumentException>(() => new SedimentTransferLedger2D(
            inventory,
            1d,
            new[]
            {
                new SedimentCellTransfer2D(0, 1, "gravel", 1.25d),
                new SedimentCellTransfer2D(0, 2, "gravel", 0.5d)
            },
            new[]
            {
                new SedimentBoundaryTransfer2D(0, SedimentBoundaryTransferDirection2D.Outflow, "gravel", 0.5d)
            }));
    }

    [Test]
    public void Constructor_DoesNotAllowIncomingMassToFundSameIntervalDonorOutflow()
    {
        var inventory = Inventory(new[] { 0d, 5d, 5d, 5d });

        Assert.Throws<ArgumentException>(() => new SedimentTransferLedger2D(
            inventory,
            1d,
            new[] { new SedimentCellTransfer2D(0, 1, "gravel", 1d) },
            Array.Empty<SedimentBoundaryTransfer2D>()));
    }

    [Test]
    public void Constructor_RejectsNonAdjacentAndDiagonalTransfers()
    {
        var inventory = Inventory();
        Assert.Throws<ArgumentException>(() => new SedimentTransferLedger2D(
            inventory, 1d,
            new[] { new SedimentCellTransfer2D(0, 3, "gravel", 1d) },
            Array.Empty<SedimentBoundaryTransfer2D>()));
    }

    [Test]
    public void Constructor_RejectsMaterialIdentityThatDoesNotMatchDonor()
    {
        var inventory = Inventory();
        Assert.Throws<ArgumentException>(() => new SedimentTransferLedger2D(
            inventory, 1d,
            new[] { new SedimentCellTransfer2D(0, 1, "sand", 1d) },
            Array.Empty<SedimentBoundaryTransfer2D>()));
    }

    [Test]
    public void Constructor_RejectsInvalidTimeAndNonPositiveMass()
    {
        var inventory = Inventory();
        Assert.Throws<ArgumentOutOfRangeException>(() => new SedimentTransferLedger2D(
            inventory, 0d, Array.Empty<SedimentCellTransfer2D>(), Array.Empty<SedimentBoundaryTransfer2D>()));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SedimentTransferLedger2D(
            inventory, 1d,
            new[] { new SedimentCellTransfer2D(0, 1, "gravel", 0d) },
            Array.Empty<SedimentBoundaryTransfer2D>()));
    }

    [Test]
    public void Constructor_RejectsOutOfRangeCellAndUndefinedBoundaryMaterial()
    {
        var inventory = Inventory();
        Assert.Throws<ArgumentOutOfRangeException>(() => new SedimentTransferLedger2D(
            inventory, 1d,
            new[] { new SedimentCellTransfer2D(4, 0, "gravel", 1d) },
            Array.Empty<SedimentBoundaryTransfer2D>()));
        Assert.Throws<ArgumentException>(() => new SedimentTransferLedger2D(
            inventory, 1d,
            Array.Empty<SedimentCellTransfer2D>(),
            new[] { new SedimentBoundaryTransfer2D(0, SedimentBoundaryTransferDirection2D.Inflow, "sand", 1d) }));
    }
}
