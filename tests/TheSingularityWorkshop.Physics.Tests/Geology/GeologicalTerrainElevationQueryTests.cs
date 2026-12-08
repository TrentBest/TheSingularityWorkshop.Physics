using TheSingularityWorkshop.Physics.Geology;
using NUnit.Framework;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class GeologicalTerrainElevationQueryTests
{
    private static GeologicalTerrainRevision2D CreateRevision()
    {
        var terrain = TerrainHeightField2D.CreatePlane(
            width: 2,
            height: 2,
            cellWidth: 1d,
            cellHeight: 1d,
            originX: 0d,
            originY: 0d,
            coordinateFrameId: "fixture:world",
            verticalDatum: "fixture:datum",
            linearUnit: "m",
            positiveVerticalDirection: "+Z",
            baseElevation: 10d,
            slopeX: 2d,
            slopeY: 3d);

        return new GeologicalTerrainRevision2D("terrain:fixture:revision-1", terrain);
    }

    [Test]
    public void QueryElevationReturnsInterpolatedValueAndExactRevisionMetadata()
    {
        var revision = CreateRevision();

        var result = revision.QueryElevation(0.5d, 0.5d);

        Assert.That(result.Status, Is.EqualTo(TerrainElevationQueryStatus2D.Supported));
        Assert.That(result.Elevation, Is.EqualTo(12.5d).Within(1e-12));
        Assert.That(result.RevisionId, Is.EqualTo(revision.RevisionId));
        Assert.That(result.CoordinateFrameId, Is.EqualTo("fixture:world"));
        Assert.That(result.VerticalDatum, Is.EqualTo("fixture:datum"));
        Assert.That(result.LinearUnit, Is.EqualTo("m"));
        Assert.That(result.PositiveVerticalDirection, Is.EqualTo("+Z"));
        Assert.That(result.WorldX, Is.EqualTo(0.5d));
        Assert.That(result.WorldY, Is.EqualTo(0.5d));
    }

    [Test]
    public void QueryElevationReportsOutsideBoundsWithoutInventingZero()
    {
        var revision = CreateRevision();

        var result = revision.QueryElevation(1.01d, 0.5d);

        Assert.That(result.Status, Is.EqualTo(TerrainElevationQueryStatus2D.OutsideBounds));
        Assert.That(result.Elevation, Is.Null);
        Assert.That(result.RevisionId, Is.EqualTo(revision.RevisionId));
    }

    [Test]
    public void QueryElevationReportsNonFiniteCoordinatesAsInvalidInput()
    {
        var revision = CreateRevision();

        var result = revision.QueryElevation(double.NaN, 0.5d);

        Assert.That(result.Status, Is.EqualTo(TerrainElevationQueryStatus2D.InvalidInput));
        Assert.That(result.Elevation, Is.Null);
        Assert.That(result.RevisionId, Is.EqualTo(revision.RevisionId));
    }
}