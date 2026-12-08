namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Outcome of an elevation query against one exact terrain revision.</summary>
public enum TerrainElevationQueryStatus2D
{
    /// <summary>The query was evaluated and returned a finite elevation.</summary>
    Supported,
    /// <summary>The finite query coordinate lies outside the sampled terrain bounds.</summary>
    OutsideBounds,
    /// <summary>One or more query coordinates are non-finite.</summary>
    InvalidInput,
    /// <summary>The coordinate is in bounds, but the terrain sampler could not produce a finite result.</summary>
    NumericalFailure
}

/// <summary>
/// Immutable evidence returned by an elevation query. A missing elevation is never represented as zero.
/// </summary>
public sealed class TerrainElevationQueryResult2D
{
    private TerrainElevationQueryResult2D(
        string revisionId,
        TerrainElevationQueryStatus2D status,
        double worldX,
        double worldY,
        double? elevation,
        string coordinateFrameId,
        string verticalDatum,
        string linearUnit,
        string positiveVerticalDirection)
    {
        RevisionId = revisionId;
        Status = status;
        WorldX = worldX;
        WorldY = worldY;
        Elevation = elevation;
        CoordinateFrameId = coordinateFrameId;
        VerticalDatum = verticalDatum;
        LinearUnit = linearUnit;
        PositiveVerticalDirection = positiveVerticalDirection;
    }

    /// <summary>Exact immutable terrain revision queried.</summary>
    public string RevisionId { get; }
    /// <summary>Explicit query outcome.</summary>
    public TerrainElevationQueryStatus2D Status { get; }
    /// <summary>Requested world X coordinate.</summary>
    public double WorldX { get; }
    /// <summary>Requested world Y coordinate.</summary>
    public double WorldY { get; }
    /// <summary>Finite elevation when supported; null for every non-supported outcome.</summary>
    public double? Elevation { get; }
    /// <summary>Caller-declared horizontal coordinate frame.</summary>
    public string CoordinateFrameId { get; }
    /// <summary>Caller-declared vertical reference.</summary>
    public string VerticalDatum { get; }
    /// <summary>Unit shared by horizontal coordinates and elevation.</summary>
    public string LinearUnit { get; }
    /// <summary>Direction represented by increasing elevation.</summary>
    public string PositiveVerticalDirection { get; }

    internal static TerrainElevationQueryResult2D Supported(
        GeologicalTerrainRevision2D revision, double x, double y, double elevation) =>
        Create(revision, TerrainElevationQueryStatus2D.Supported, x, y, elevation);

    internal static TerrainElevationQueryResult2D OutsideBounds(
        GeologicalTerrainRevision2D revision, double x, double y) =>
        Create(revision, TerrainElevationQueryStatus2D.OutsideBounds, x, y, null);

    internal static TerrainElevationQueryResult2D InvalidInput(
        GeologicalTerrainRevision2D revision, double x, double y) =>
        Create(revision, TerrainElevationQueryStatus2D.InvalidInput, x, y, null);

    internal static TerrainElevationQueryResult2D NumericalFailure(
        GeologicalTerrainRevision2D revision, double x, double y) =>
        Create(revision, TerrainElevationQueryStatus2D.NumericalFailure, x, y, null);

    private static TerrainElevationQueryResult2D Create(
        GeologicalTerrainRevision2D revision,
        TerrainElevationQueryStatus2D status,
        double x,
        double y,
        double? elevation) =>
        new(
            revision.RevisionId,
            status,
            x,
            y,
            elevation,
            revision.Terrain.CoordinateFrameId,
            revision.Terrain.VerticalDatum,
            revision.Terrain.LinearUnit,
            revision.Terrain.PositiveVerticalDirection);
}