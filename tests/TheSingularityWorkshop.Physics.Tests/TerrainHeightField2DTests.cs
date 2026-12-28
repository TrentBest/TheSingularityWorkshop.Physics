using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class TerrainHeightField2DTests
{
    private static TerrainHeightField2D Plane(double slopeX = 0d, double slopeY = 0d) =>
        TerrainHeightField2D.CreatePlane(5, 5, 2d, 3d, 100d, -20d,
            "local-east-north", "local-zero", "metres", "up", 10d, slopeX, slopeY);

    [Test]
    public void Plane_UsesExplicitOriginSpacingAndAnalyticalElevation()
    {
        var terrain = Plane(2d, -1d);
        Assert.That(terrain.TrySampleElevation(104d, -14d, out var elevation), Is.True);
        Assert.That(elevation, Is.EqualTo(12d).Within(1e-12));
        Assert.That(terrain.TrySampleElevation(99d, -14d, out _), Is.False);
        Assert.That(terrain.SampleCell(2, 2), Is.EqualTo(12d));
    }

    [Test]
    public void Ramp_HasDeclaredEndpointElevations()
    {
        var ramp = TerrainHeightField2D.CreateRamp(5, 3, 2d, 1d, 0d, 0d,
            "frame", "datum", "m", "up", 2d, 10d);
        Assert.That(ramp.SampleCell(0, 1), Is.EqualTo(2d));
        Assert.That(ramp.SampleCell(4, 1), Is.EqualTo(10d));
        Assert.That(ramp.GetSurfaceNormal(2, 1).X, Is.LessThan(0f));
    }

    [Test]
    public void Bowl_HasMinimumAtCenterAndRimAtRadius()
    {
        var bowl = TerrainHeightField2D.CreateBowl(9, 9, 1d, 1d, -4d, -4d,
            "frame", "datum", "m", "up", 20d, 8d, 0d, 0d, 4d);
        Assert.That(bowl.SampleCell(4, 4), Is.EqualTo(12d));
        Assert.That(bowl.SampleCell(8, 4), Is.EqualTo(20d));
    }

    [Test]
    public void RadialBrush_IsLocalizedDeterministicAndDoesNotMutateSource()
    {
        var source = Plane();
        var first = source.ApplyRadialBrush(104d, -14d, 2d, 5d);
        var second = source.ApplyRadialBrush(104d, -14d, 2d, 5d);
        Assert.That(first.SnapshotElevations(), Is.EqualTo(second.SnapshotElevations()));
        Assert.That(source.SampleCell(2, 2), Is.EqualTo(10d));
        Assert.That(first.SampleCell(2, 2), Is.EqualTo(15d));
        Assert.That(first.SampleCell(0, 0), Is.EqualTo(10d));
    }

    [Test]
    public void RadialBrushOperation_PreservesIdentityProvenanceAndDirtyRegion()
    {
        var source = Plane();
        var operation = new TerrainRadialBrushOperation2D(
            OperationId: "terrain-demo/brush-001",
            AlgorithmVersion: "smoothstep-radial/1",
            AuthoringSourceId: "physics-terrain-height-field-learning-experience",
            CenterX: 104d,
            CenterY: -14d,
            Radius: 3.1d,
            ElevationDelta: 2d);

        var edit = source.ApplyRadialBrush(operation);

        Assert.That(edit.Operation, Is.EqualTo(operation));
        Assert.That(edit.ChangedSampleCount, Is.EqualTo(5));
        Assert.That(edit.ChangedRegion, Is.EqualTo(new TerrainChangedRegion2D(102d, -17d, 106d, -11d)));
        Assert.That(source.SampleCell(2, 2), Is.EqualTo(10d));
        Assert.That(edit.Result.SampleCell(2, 2), Is.EqualTo(12d));
        Assert.That(edit.Result.SnapshotElevations(),
            Is.EqualTo(source.ApplyRadialBrush(104d, -14d, 3.1d, 2d).SnapshotElevations()));
    }

    [Test]
    public void HorizontalAndVerticalUnitsCanBeDeclaredIndependently()
    {
        var terrain = TerrainHeightField2D.CreatePlane(
            width: 2,
            height: 2,
            cellWidth: 10d,
            cellHeight: 10d,
            originX: 727000d,
            originY: 4352000d,
            coordinateFrameId: "EPSG:26910",
            verticalDatum: "UNVERIFIED:USGS-3DEP-IMAGE-SERVICE",
            linearUnit: "metre",
            positiveVerticalDirection: "unverified-up",
            baseElevation: 1000d,
            slopeX: 0d,
            slopeY: 0d,
            verticalUnit: "unknown");

        Assert.That(terrain.LinearUnit, Is.EqualTo("metre"));
        Assert.That(terrain.VerticalUnit, Is.EqualTo("unknown"));
        Assert.Throws<InvalidOperationException>(() => terrain.GetSurfaceNormal(0, 0));
        Assert.DoesNotThrow(() => terrain.GetSurfaceNormal(0, 0, verticalToHorizontalUnitScale: 1d));
        Assert.That(terrain.ApplyRadialBrush(727000d, 4352000d, 1d, 2d).VerticalUnit, Is.EqualTo("unknown"));
    }

    [Test]
    public void Constructor_RejectsNonFiniteSamplesAndWrongSampleCount()
    {
        Assert.Throws<ArgumentException>(() => new TerrainHeightField2D(2, 2, 1d, 1d, 0d, 0d,
            "frame", "datum", "m", "up", new[] { 0d, 0d, 0d, double.NaN }));
        Assert.Throws<ArgumentException>(() => new TerrainHeightField2D(2, 2, 1d, 1d, 0d, 0d,
            "frame", "datum", "m", "up", new[] { 0d }));
    }

    [Test]
    public void BrushOverflow_DoesNotChangeSource()
    {
        var source = new TerrainHeightField2D(2, 2, 1d, 1d, 0d, 0d,
            "frame", "datum", "m", "up", new[] { double.MaxValue, 0d, 0d, 0d });
        Assert.Throws<ArithmeticException>(() => source.ApplyRadialBrush(0d, 0d, 1d, double.MaxValue));
        Assert.That(source.SampleCell(0, 0), Is.EqualTo(double.MaxValue));
    }
}
