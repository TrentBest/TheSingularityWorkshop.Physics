using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class TerrainPolylineDraperTests
{
    private static TerrainHeightField2D CreateHeightField(
        string verticalDatum = "UNVERIFIED:USGS-3DEP-CONUS-DYNAMIC-MOSAIC")
        => TerrainHeightField2D.CreatePlane(
            width: 3,
            height: 3,
            cellWidth: 10d,
            cellHeight: 10d,
            originX: 0d,
            originY: 0d,
            coordinateFrameId: "EPSG:26910",
            verticalDatum: verticalDatum,
            linearUnit: "metre",
            positiveVerticalDirection: "up",
            baseElevation: 100d,
            slopeX: 0.1d,
            slopeY: 0.2d);

    [Test]
    public void DrapeSamplesTerrainAndPreservesTheUnverifiedDatum()
    {
        var field = CreateHeightField();
        TerrainPolylineVertex2D[] route =
        [
            new(0d, 0d),
            new(10d, 10d),
            new(20d, 20d),
        ];

        var draped = TerrainPolylineDraper.Drape(
            field,
            route,
            coordinateFrameId: "EPSG:26910",
            surfaceOffset: 0.5d);

        Assert.Multiple(() =>
        {
            Assert.That(draped.CoordinateFrameId, Is.EqualTo("EPSG:26910"));
            Assert.That(draped.VerticalDatum, Does.StartWith("UNVERIFIED:"));
            Assert.That(draped.IsVerticalDatumVerified, Is.False);
            Assert.That(draped.LinearUnit, Is.EqualTo("metre"));
            Assert.That(draped.PositiveVerticalDirection, Is.EqualTo("up"));
            Assert.That(draped.SurfaceOffset, Is.EqualTo(0.5d));
            Assert.That(draped.SourceVertexCount, Is.EqualTo(3));
            Assert.That(draped.MaximumHorizontalStep, Is.EqualTo(0d));
            Assert.That(draped.HorizontalLength, Is.EqualTo(Math.Sqrt(800d)).Within(1e-9));
            Assert.That(draped.MinimumTerrainElevation, Is.EqualTo(100d).Within(1e-9));
            Assert.That(draped.MaximumTerrainElevation, Is.EqualTo(106d).Within(1e-9));
            Assert.That(draped.Vertices.Select(point => point.TerrainElevation),
                Is.EqualTo(new[] { 100d, 103d, 106d }));
            Assert.That(draped.Vertices.Select(point => point.OffsetSurfaceElevation),
                Is.EqualTo(new[] { 100.5d, 103.5d, 106.5d }));
            Assert.That(draped.Vertices[^1].HorizontalMeasure,
                Is.EqualTo(Math.Sqrt(800d)).Within(1e-9));
        });
    }

    [Test]
    public void DrapedTracePreservesIndependentVerticalUnit()
    {
        var field = TerrainHeightField2D.CreatePlane(
            width: 3,
            height: 3,
            cellWidth: 10d,
            cellHeight: 10d,
            originX: 0d,
            originY: 0d,
            coordinateFrameId: "EPSG:26910",
            verticalDatum: "UNVERIFIED:USGS-3DEP-IMAGE-SERVICE",
            linearUnit: "metre",
            positiveVerticalDirection: "unverified-up",
            baseElevation: 1000d,
            slopeX: 0d,
            slopeY: 0d,
            verticalUnit: "unknown");
        TerrainPolylineVertex2D[] route = [new(0d, 0d), new(20d, 20d)];

        var draped = TerrainPolylineDraper.Drape(field, route, "EPSG:26910");

        Assert.That(draped.LinearUnit, Is.EqualTo("metre"));
        Assert.That(draped.VerticalUnit, Is.EqualTo("unknown"));
        Assert.That(draped.VerticalDatum, Does.StartWith("UNVERIFIED:"));
        Assert.That(draped.IsVerticalDatumVerified, Is.False);
    }

    [Test]
    public void RequiresMatchingHorizontalCoordinateFrame()
    {
        var field = CreateHeightField();
        TerrainPolylineVertex2D[] route = [new(0d, 0d), new(10d, 10d)];

        Assert.Throws<ArgumentException>(() =>
            TerrainPolylineDraper.Drape(field, route, coordinateFrameId: "EPSG:4326"));
    }

    [Test]
    public void RejectsRouteVerticesOutsideTerrainBounds()
    {
        var field = CreateHeightField();
        TerrainPolylineVertex2D[] route = [new(0d, 0d), new(30d, 10d)];

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TerrainPolylineDraper.Drape(field, route, coordinateFrameId: "EPSG:26910"));
    }

    [Test]
    public void RejectsInsufficientOrNonFiniteRouteInput()
    {
        var field = CreateHeightField();
        Assert.Throws<ArgumentException>(() =>
            TerrainPolylineDraper.Drape(
                field,
                [new TerrainPolylineVertex2D(0d, 0d)],
                coordinateFrameId: "EPSG:26910"));
        Assert.Throws<ArgumentException>(() =>
            TerrainPolylineDraper.Drape(
                field,
                [new TerrainPolylineVertex2D(0d, 0d), new TerrainPolylineVertex2D(double.NaN, 1d)],
                coordinateFrameId: "EPSG:26910"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            TerrainPolylineDraper.Drape(
                field,
                [new TerrainPolylineVertex2D(0d, 0d), new TerrainPolylineVertex2D(1d, 1d)],
                coordinateFrameId: "EPSG:26910",
                surfaceOffset: double.PositiveInfinity));
    }

    [Test]
    public void CanRequireVerifiedVerticalDatumForAuthoritativeUse()
    {
        var field = CreateHeightField();
        TerrainPolylineVertex2D[] route = [new(0d, 0d), new(10d, 10d)];

        Assert.Throws<InvalidOperationException>(() =>
            TerrainPolylineDraper.Drape(
                field,
                route,
                coordinateFrameId: "EPSG:26910",
                requireVerifiedVerticalDatum: true));
    }

    [Test]
    public void VerifiedDatumIsReportedWithoutChangingSampledElevation()
    {
        var field = CreateHeightField("NAVD88");
        TerrainPolylineVertex2D[] route = [new(0d, 0d), new(10d, 10d)];

        var draped = TerrainPolylineDraper.Drape(
            field,
            route,
            coordinateFrameId: "EPSG:26910",
            requireVerifiedVerticalDatum: true);

        Assert.That(draped.IsVerticalDatumVerified, Is.True);
        Assert.That(draped.Vertices[1].TerrainElevation, Is.EqualTo(103d).Within(1e-9));
    }
}
