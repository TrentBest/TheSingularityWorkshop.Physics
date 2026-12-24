using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class BedSedimentInventory2DTests
{
    private static GeologicalTerrainRevision2D CreateTerrain(string linearUnit = "m")
    {
        var terrain = TerrainHeightField2D.CreatePlane(
            2, 2, 2d, 3d, 100d, 200d,
            "rail-layout-local", "layout-datum", linearUnit, "up",
            10d, 0d, 0d);
        return new GeologicalTerrainRevision2D("terrain.rev.1", terrain);
    }

    private static Dictionary<string, BedMaterialProperties2D> CreateMaterials() =>
        new(StringComparer.Ordinal)
        {
            ["material.gravel"] = new BedMaterialProperties2D("material.gravel"),
            ["material.sand"] = new BedMaterialProperties2D("material.sand")
        };

    private static BedSedimentInventory2D CreateInventory(
        GeologicalTerrainRevision2D? terrain = null,
        IReadOnlyList<string>? materialIds = null,
        IReadOnlyDictionary<string, BedMaterialProperties2D>? materials = null,
        IReadOnlyList<double>? solid = null,
        IReadOnlyList<double>? pore = null,
        IReadOnlyList<double>? erodible = null,
        IReadOnlyList<double>? suspended = null) =>
        new(
            terrain ?? CreateTerrain(),
            materialIds ?? new[] { "material.gravel", "material.gravel", "material.sand", "material.sand" },
            materials ?? CreateMaterials(),
            solid ?? new[] { 1d, 2d, 3d, 4d },
            pore ?? new[] { 0.2d, 0.4d, 0.6d, 0.8d },
            erodible ?? new[] { 0.5d, 1d, 1.5d, 2d },
            suspended ?? new[] { 0.01d, 0.02d, 0.03d, 0.04d });

    [Test]
    public void Constructor_PreservesRevisionAlignedPerCellInventories()
    {
        var terrain = CreateTerrain();
        var inventory = CreateInventory(terrain);

        Assert.That(inventory.Schema, Is.EqualTo(BedSedimentInventory2D.SchemaId));
        Assert.That(inventory.TerrainRevision, Is.SameAs(terrain));
        Assert.That(inventory.TerrainRevisionId, Is.EqualTo("terrain.rev.1"));
        Assert.That(inventory.Width, Is.EqualTo(2));
        Assert.That(inventory.Height, Is.EqualTo(2));
        Assert.That(inventory.CellAreaSquareMetres, Is.EqualTo(6d));
        Assert.That(inventory.MaterialIds, Is.EqualTo(new[] { "material.gravel", "material.gravel", "material.sand", "material.sand" }));
        Assert.That(inventory.BedSolidVolumeCubicMetres, Is.EqualTo(new[] { 1d, 2d, 3d, 4d }));
        Assert.That(inventory.BedPoreVolumeCubicMetres, Is.EqualTo(new[] { 0.2d, 0.4d, 0.6d, 0.8d }));
        Assert.That(inventory.ErodibleSolidVolumeCubicMetres, Is.EqualTo(new[] { 0.5d, 1d, 1.5d, 2d }));
        Assert.That(inventory.SuspendedSedimentMassKilograms, Is.EqualTo(new[] { 0.01d, 0.02d, 0.03d, 0.04d }));
        Assert.That(inventory.Materials.Keys, Is.EquivalentTo(new[] { "material.gravel", "material.sand" }));
    }

    [Test]
    public void Constructor_DefensivelyCopiesCellInputs()
    {
        var materialIds = new[] { "material.gravel", "material.gravel", "material.sand", "material.sand" };
        var solid = new[] { 1d, 2d, 3d, 4d };
        var inventory = new BedSedimentInventory2D(
            CreateTerrain(), materialIds, CreateMaterials(),
            solid, new[] { 0d, 0d, 0d, 0d }, new[] { 1d, 1d, 1d, 1d }, new[] { 0d, 0d, 0d, 0d });

        materialIds[0] = "material.sand";
        solid[0] = 99d;

        Assert.That(inventory.MaterialIds[0], Is.EqualTo("material.gravel"));
        Assert.That(inventory.BedSolidVolumeCubicMetres[0], Is.EqualTo(1d));
        Assert.Throws<NotSupportedException>(() => ((IList<double>)inventory.BedSolidVolumeCubicMetres)[0] = 8d);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<string, BedMaterialProperties2D>)inventory.Materials).Add(
            "material.clay", new BedMaterialProperties2D("material.clay")));
    }

    [Test]
    public void Constructor_RejectsTerrainWithoutMetreUnits()
    {
        Assert.Throws<ArgumentException>(() => CreateInventory(terrain: CreateTerrain("ft")));
    }

    [Test]
    public void Constructor_RejectsMismatchedInventoryFieldLengths()
    {
        Assert.Throws<ArgumentException>(() => CreateInventory(solid: new[] { 1d, 2d }));
    }

    [Test]
    public void Constructor_RejectsUndefinedCellMaterial()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateInventory(materialIds: new[] { "material.unknown", "material.gravel", "material.sand", "material.sand" }));
    }

    [Test]
    public void Constructor_RejectsMaterialDictionaryKeyThatDiffersFromDefinitionIdentity()
    {
        var materials = new Dictionary<string, BedMaterialProperties2D>
        {
            ["material.alias"] = new BedMaterialProperties2D("material.gravel"),
            ["material.sand"] = new BedMaterialProperties2D("material.sand")
        };
        Assert.Throws<ArgumentException>(() => CreateInventory(materials: materials));
    }

    [Test]
    public void Constructor_RejectsErodibleVolumeGreaterThanBedSolidVolume()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateInventory(solid: new[] { 1d, 1d, 1d, 1d }, erodible: new[] { 1d, 1.1d, 1d, 1d }));
    }

    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    [TestCase(-0.01d)]
    public void Constructor_RejectsInvalidInventoryQuantities(double invalid)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateInventory(suspended: new[] { 0d, invalid, 0d, 0d }));
    }

    [Test]
    public void Constructor_RejectsOverflowingTerrainCellArea()
    {
        var terrainField = TerrainHeightField2D.CreatePlane(
            2, 2, 1e200d, 1e200d, 0d, 0d,
            "large-grid", "datum", "m", "up", 0d, 0d, 0d);
        var terrain = new GeologicalTerrainRevision2D("terrain.large", terrainField);

        Assert.Throws<ArgumentException>(() => CreateInventory(terrain: terrain));
    }
}
