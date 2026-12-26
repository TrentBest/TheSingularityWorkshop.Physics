using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class MaterialResolvedSedimentInventory2DTests
{
    private static GeologicalTerrainRevision2D CreateTerrain(string id = "terrain.composed") =>
        new(id, TerrainHeightField2D.CreatePlane(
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

    private static BedSedimentInventory2D Bed(
        GeologicalTerrainRevision2D terrain,
        IReadOnlyList<double>? aggregateSuspended = null) =>
        new(terrain,
            new[] { "gravel", "gravel", "sand", "sand" },
            Materials(),
            new[] { 1d, 2d, 3d, 4d },
            new[] { 0.2d, 0.4d, 0.6d, 0.8d },
            new[] { 0.5d, 1d, 1.5d, 2d },
            aggregateSuspended ?? new[] { 0d, 0d, 0d, 0d });

    private static SuspendedSedimentInventory2D Suspended(GeologicalTerrainRevision2D terrain) =>
        new(terrain, Materials(), new[]
        {
            new SuspendedSedimentFraction2D(0, "sand", 0.25d),
            new SuspendedSedimentFraction2D(0, "silt", 0.5d),
            new SuspendedSedimentFraction2D(2, "gravel", 1.25d)
        });

    [Test]
    public void Constructor_ComposesExactRevisionAndPreservesPerMaterialMass()
    {
        var terrain = CreateTerrain();
        var bed = Bed(terrain);
        var suspended = Suspended(terrain);

        var inventory = new MaterialResolvedSedimentInventory2D(bed, suspended);

        Assert.That(inventory.Schema, Is.EqualTo(MaterialResolvedSedimentInventory2D.SchemaId));
        Assert.That(inventory.TerrainRevision, Is.SameAs(terrain));
        Assert.That(inventory.BedInventory, Is.SameAs(bed));
        Assert.That(inventory.SuspendedInventory, Is.SameAs(suspended));
        Assert.That(inventory.SuspendedMassKilogramsByCell, Is.EqualTo(new[] { 0.75d, 0d, 1.25d, 0d }));
        Assert.That(suspended.GetMassKilograms(0, "sand"), Is.EqualTo(0.25d));
        Assert.That(suspended.GetMassKilograms(0, "silt"), Is.EqualTo(0.5d));
    }

    [Test]
    public void Constructor_RejectsDifferentTerrainRevisionInstancesEvenWhenIdsMatch()
    {
        var bedTerrain = CreateTerrain();
        var suspendedTerrain = CreateTerrain();
        Assert.That(suspendedTerrain.RevisionId, Is.EqualTo(bedTerrain.RevisionId));

        Assert.Throws<ArgumentException>(() =>
            new MaterialResolvedSedimentInventory2D(Bed(bedTerrain), Suspended(suspendedTerrain)));
    }

    [Test]
    public void Constructor_RejectsLegacyAggregateSuspendedMassToPreventDoubleCounting()
    {
        var terrain = CreateTerrain();
        var bed = Bed(terrain, new[] { 0d, 0.01d, 0d, 0d });

        Assert.Throws<ArgumentException>(() =>
            new MaterialResolvedSedimentInventory2D(bed, Suspended(terrain)));
    }

    [Test]
    public void Constructor_AllowsEmptyMaterialResolvedSuspendedInventory()
    {
        var terrain = CreateTerrain();
        var suspended = new SuspendedSedimentInventory2D(terrain, Materials(), Array.Empty<SuspendedSedimentFraction2D>());

        var inventory = new MaterialResolvedSedimentInventory2D(Bed(terrain), suspended);

        Assert.That(inventory.SuspendedMassKilogramsByCell, Is.EqualTo(new[] { 0d, 0d, 0d, 0d }));
    }
}
