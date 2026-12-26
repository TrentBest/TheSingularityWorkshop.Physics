using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class SuspendedSedimentInventory2DTests
{
    private static GeologicalTerrainRevision2D Terrain(string unit = "m") =>
        new("terrain.suspended.1", TerrainHeightField2D.CreatePlane(
            2, 2, 2d, 3d, 100d, 200d, "rail-layout-local", "layout-datum", unit, "up", 10d, 0d, 0d));

    private static Dictionary<string, BedMaterialProperties2D> Materials() =>
        new(StringComparer.Ordinal)
        {
            ["gravel"] = new BedMaterialProperties2D("gravel"),
            ["sand"] = new BedMaterialProperties2D("sand"),
            ["silt"] = new BedMaterialProperties2D("silt")
        };

    [Test]
    public void Constructor_PreservesMultipleMaterialFractionsInOneCell()
    {
        var terrain = Terrain();
        var inventory = new SuspendedSedimentInventory2D(terrain, Materials(), new[]
        {
            new SuspendedSedimentFraction2D(0, "gravel", 1.25d),
            new SuspendedSedimentFraction2D(0, "sand", 0.75d),
            new SuspendedSedimentFraction2D(3, "silt", 2d)
        });

        Assert.That(inventory.Schema, Is.EqualTo(SuspendedSedimentInventory2D.SchemaId));
        Assert.That(inventory.TerrainRevision, Is.SameAs(terrain));
        Assert.That(inventory.CellMassKilograms, Is.EqualTo(new[] { 2d, 0d, 0d, 2d }));
        Assert.That(inventory.GetMassKilograms(0, "gravel"), Is.EqualTo(1.25d));
        Assert.That(inventory.GetMassKilograms(0, "sand"), Is.EqualTo(0.75d));
        Assert.That(inventory.GetMassKilograms(0, "silt"), Is.EqualTo(0d));
        Assert.That(inventory.GetMassKilograms(3, "silt"), Is.EqualTo(2d));
    }

    [Test]
    public void Constructor_AllowsSuspendedMaterialDifferentFromLocalBedMaterial()
    {
        var inventory = new SuspendedSedimentInventory2D(Terrain(), Materials(), new[]
        {
            new SuspendedSedimentFraction2D(0, "sand", 4d)
        });

        Assert.That(inventory.GetMassKilograms(0, "sand"), Is.EqualTo(4d));
    }

    [Test]
    public void Constructor_DefensivelyCopiesEntriesAndExposesReadOnlyCollections()
    {
        var fractions = new[] { new SuspendedSedimentFraction2D(1, "gravel", 3d) };
        var inventory = new SuspendedSedimentInventory2D(Terrain(), Materials(), fractions);
        fractions[0] = new SuspendedSedimentFraction2D(1, "sand", 99d);

        Assert.That(inventory.GetMassKilograms(1, "gravel"), Is.EqualTo(3d));
        Assert.Throws<NotSupportedException>(() => ((IList<SuspendedSedimentFraction2D>)inventory.Fractions)[0] =
            new SuspendedSedimentFraction2D(1, "sand", 1d));
    }

    [Test]
    public void Constructor_RejectsDuplicateCellMaterialPair()
    {
        Assert.Throws<ArgumentException>(() => new SuspendedSedimentInventory2D(Terrain(), Materials(), new[]
        {
            new SuspendedSedimentFraction2D(0, "sand", 1d),
            new SuspendedSedimentFraction2D(0, "sand", 2d)
        }));
    }

    [Test]
    public void Constructor_RejectsUndefinedMaterialAndOutOfRangeCell()
    {
        Assert.Throws<ArgumentException>(() => new SuspendedSedimentInventory2D(Terrain(), Materials(),
            new[] { new SuspendedSedimentFraction2D(0, "clay", 1d) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SuspendedSedimentInventory2D(Terrain(), Materials(),
            new[] { new SuspendedSedimentFraction2D(4, "sand", 1d) }));
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(-1d)]
    public void Constructor_RejectsInvalidMass(double mass)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SuspendedSedimentInventory2D(Terrain(), Materials(),
            new[] { new SuspendedSedimentFraction2D(0, "sand", mass) }));
    }

    [Test]
    public void Constructor_RejectsNonMetreTerrain()
    {
        Assert.Throws<ArgumentException>(() => new SuspendedSedimentInventory2D(Terrain("ft"), Materials(),
            Array.Empty<SuspendedSedimentFraction2D>()));
    }

    [Test]
    public void Constructor_RejectsPerCellAccumulationOverflow()
    {
        Assert.Throws<ArithmeticException>(() => new SuspendedSedimentInventory2D(Terrain(), Materials(), new[]
        {
            new SuspendedSedimentFraction2D(0, "sand", double.MaxValue),
            new SuspendedSedimentFraction2D(0, "silt", double.MaxValue)
        }));
    }
}
