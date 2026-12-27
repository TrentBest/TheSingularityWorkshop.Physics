using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class TerrainHydrodynamicsGridAlignment2DTests
{
    private static GeologicalTerrainRevision2D CreateTerrain(
        int width = 4,
        int height = 4,
        double cellWidth = 2d,
        double cellHeight = 3d,
        string coordinateFrame = "rail-layout-local",
        string verticalDatum = "layout-datum",
        string linearUnit = "m",
        string positiveVertical = "up")
    {
        var terrain = TerrainHeightField2D.CreatePlane(
            width, height, cellWidth, cellHeight, 100d, 200d,
            coordinateFrame, verticalDatum, linearUnit, positiveVertical,
            10d, 0.02d, -0.01d);
        return new GeologicalTerrainRevision2D("terrain.rev.1", terrain);
    }

    private static BathymetricShallowWaterSnapshot2D CreateSnapshot(
        GeologicalTerrainRevision2D terrain,
        int offsetX = 1,
        int offsetY = 1,
        double? cellWidth = null,
        double? cellHeight = null,
        double bedOffset = 0d)
    {
        const int width = 2;
        const int height = 2;
        var bed = new double[width * height];
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
            bed[(y * width) + x] = terrain.Terrain.SampleCell(offsetX + x, offsetY + y) + bedOffset;

        var basin = new BathymetricShallowWaterBasin2D(
            width, height, cellWidth ?? terrain.Terrain.CellWidth, cellHeight ?? terrain.Terrain.CellHeight,
            0.001d, new[] { 0.1d, 0.1d, 0.1d, 0.1d }, bed);
        return basin.CaptureSnapshot();
    }

    private static TerrainHydrodynamicsGridAlignment2D CreateAlignment(
        GeologicalTerrainRevision2D? terrain = null,
        BathymetricShallowWaterSnapshot2D? snapshot = null,
        int offsetX = 1,
        int offsetY = 1,
        string frame = "rail-layout-local",
        string datum = "layout-datum",
        string positiveVertical = "up",
        double tolerance = 1e-9d) =>
        new(
            terrain ?? CreateTerrain(),
            snapshot ?? CreateSnapshot(terrain ?? CreateTerrain(), offsetX, offsetY),
            offsetX, offsetY, frame, datum, positiveVertical, tolerance);

    [Test]
    public void Constructor_BindsExactTerrainRevisionAndWaterSnapshot()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain);
        var alignment = CreateAlignment(terrain, snapshot);

        Assert.That(alignment.Schema, Is.EqualTo(TerrainHydrodynamicsGridAlignment2D.SchemaId));
        Assert.That(alignment.TerrainRevision, Is.SameAs(terrain));
        Assert.That(alignment.WaterSnapshot, Is.SameAs(snapshot));
        Assert.That(alignment.TerrainOffsetX, Is.EqualTo(1));
        Assert.That(alignment.TerrainOffsetY, Is.EqualTo(1));
        Assert.That(alignment.TerrainWorldOriginX, Is.EqualTo(102d));
        Assert.That(alignment.TerrainWorldOriginY, Is.EqualTo(203d));
        Assert.That(alignment.BedElevationToleranceMetres, Is.EqualTo(1e-9d));
    }

    [Test]
    public void TryMapBasinCellToTerrainCell_MapsOffsetAndRejectsOutsideCells()
    {
        var alignment = CreateAlignment();

        Assert.That(alignment.TryMapBasinCellToTerrainCell(0, 0, out var firstX, out var firstY), Is.True);
        Assert.That(firstX, Is.EqualTo(1));
        Assert.That(firstY, Is.EqualTo(1));
        Assert.That(alignment.TryMapBasinCellToTerrainCell(1, 1, out var lastX, out var lastY), Is.True);
        Assert.That(lastX, Is.EqualTo(2));
        Assert.That(lastY, Is.EqualTo(2));
        Assert.That(alignment.TryMapBasinCellToTerrainCell(2, 1, out _, out _), Is.False);
        Assert.That(alignment.TryMapBasinCellToTerrainCell(-1, 0, out _, out _), Is.False);
    }

    [Test]
    public void Constructor_RejectsCoordinateFrameMismatch()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain);
        Assert.Throws<ArgumentException>(() => CreateAlignment(terrain, snapshot, frame: "other-frame"));
    }

    [Test]
    public void Constructor_RejectsVerticalDatumMismatch()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain);
        Assert.Throws<ArgumentException>(() => CreateAlignment(terrain, snapshot, datum: "other-datum"));
    }

    [Test]
    public void Constructor_RejectsPositiveVerticalDirectionMismatch()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain);
        Assert.Throws<ArgumentException>(() => CreateAlignment(terrain, snapshot, positiveVertical: "down"));
    }

    [Test]
    public void Constructor_RejectsNonMetreTerrain()
    {
        var terrain = CreateTerrain(linearUnit: "ft");
        var snapshot = CreateSnapshot(terrain);
        Assert.Throws<ArgumentException>(() => CreateAlignment(terrain, snapshot));
    }

    [Test]
    public void Constructor_RejectsCellSpacingMismatch()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain, cellWidth: 2.1d);
        Assert.Throws<ArgumentException>(() => CreateAlignment(terrain, snapshot));
    }

    [Test]
    public void Constructor_RejectsBasinOutsideTerrainBounds()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain, offsetX: 0, offsetY: 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateAlignment(terrain, snapshot, offsetX: 3, offsetY: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateAlignment(terrain, snapshot, offsetX: 0, offsetY: 3));
    }

    [Test]
    public void Constructor_RejectsBedElevationMismatchBeyondTolerance()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain, bedOffset: 0.01d);
        Assert.Throws<ArgumentException>(() => CreateAlignment(terrain, snapshot));
    }

    [Test]
    public void Constructor_AcceptsBedElevationDifferenceWithinDeclaredTolerance()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain, bedOffset: 5e-10d);
        var alignment = CreateAlignment(terrain, snapshot, tolerance: 1e-9d);
        Assert.That(alignment.TerrainRevision, Is.SameAs(terrain));
    }


    [Test]
    public void Constructor_RejectsWaterSnapshotBoundToPreviousTerrainAfterDepositionCommit()
    {
        var source = CreateTerrain();
        var sourceSnapshot = CreateSnapshot(source);
        var store = new GeologicalTerrainRevisionStore2D(source);
        var eventRecord = new GeologicalEventRecord(
            "terrain-deposition-event", "geology.sediment.deposition",
            new GeologicalTimeInterval(1_000_000d, 999_999d, 0d, 1d, 1),
            source.RevisionId, "terrain.rev.2",
            "physics.geology.test-deposition", "1.0",
            "test.uniform-deposition", "1.0", "{\"thicknessMetres\":1}",
            "Test terrain deposition");
        var candidate = GeologicalTerrainCandidate2D.Create(
            source, "terrain.rev.2", eventRecord,
            terrain => terrain.ApplyRadialBrush(102d, 203d, 2d, 1d));

        Assert.That(store.TryCommit(candidate, source.RevisionId, out var committed), Is.True);
        Assert.That(committed.RevisionId, Is.EqualTo("terrain.rev.2"));
        Assert.Throws<ArgumentException>(() => new TerrainHydrodynamicsGridAlignment2D(
            committed, sourceSnapshot, 1, 1,
            "rail-layout-local", "layout-datum", "up"));
    }

    [Test]
    public void Constructor_RejectsInvalidBedElevationTolerance()
    {
        var terrain = CreateTerrain();
        var snapshot = CreateSnapshot(terrain);
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateAlignment(terrain, snapshot, tolerance: -1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateAlignment(terrain, snapshot, tolerance: double.NaN));
    }
}
