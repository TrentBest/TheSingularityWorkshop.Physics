using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// Explicit one-to-one mapping from a basin-local shallow-water snapshot to a terrain revision.
/// </summary>
/// <remarks>
/// V1 supports only co-oriented, axis-aligned grids with identical cell spacing and an integer
/// terrain-cell offset. The caller declares the basin coordinate frame, vertical datum, and
/// positive vertical direction; these declarations must match the terrain metadata. Every
/// snapshot bed elevation is also checked against the mapped terrain sample. Rotated grids,
/// re-projection, resampling, and non-integer offsets are not supported.
/// </remarks>
public sealed class TerrainHydrodynamicsGridAlignment2D
{
    /// <summary>Stable schema identity for this grid-alignment contract.</summary>
    public const string SchemaId = "physics.geology.terrain-hydrodynamics-grid-alignment-2d.v1";

    /// <summary>Creates and validates an explicit basin-to-terrain cell mapping.</summary>
    public TerrainHydrodynamicsGridAlignment2D(
        GeologicalTerrainRevision2D terrainRevision,
        BathymetricShallowWaterSnapshot2D waterSnapshot,
        int terrainOffsetX,
        int terrainOffsetY,
        string declaredWaterCoordinateFrameId,
        string declaredWaterVerticalDatum,
        string declaredWaterPositiveVerticalDirection,
        double bedElevationToleranceMetres = 1e-9d)
    {
        TerrainRevision = terrainRevision ?? throw new ArgumentNullException(nameof(terrainRevision));
        WaterSnapshot = waterSnapshot ?? throw new ArgumentNullException(nameof(waterSnapshot));
        if (string.IsNullOrWhiteSpace(declaredWaterCoordinateFrameId))
            throw new ArgumentException("The basin coordinate-frame declaration is required.", nameof(declaredWaterCoordinateFrameId));
        if (string.IsNullOrWhiteSpace(declaredWaterVerticalDatum))
            throw new ArgumentException("The basin vertical-datum declaration is required.", nameof(declaredWaterVerticalDatum));
        if (string.IsNullOrWhiteSpace(declaredWaterPositiveVerticalDirection))
            throw new ArgumentException("The basin positive-vertical declaration is required.", nameof(declaredWaterPositiveVerticalDirection));
        if (!double.IsFinite(bedElevationToleranceMetres) || bedElevationToleranceMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(bedElevationToleranceMetres));

        var terrain = terrainRevision.Terrain;
        if (!string.Equals(terrain.LinearUnit, "m", StringComparison.Ordinal))
            throw new ArgumentException("Grid alignment requires terrain coordinates and elevations in metres.", nameof(terrainRevision));
        if (!string.Equals(terrain.CoordinateFrameId, declaredWaterCoordinateFrameId, StringComparison.Ordinal))
            throw new ArgumentException("The declared basin coordinate frame does not match the terrain frame.", nameof(declaredWaterCoordinateFrameId));
        if (!string.Equals(terrain.VerticalDatum, declaredWaterVerticalDatum, StringComparison.Ordinal))
            throw new ArgumentException("The declared basin vertical datum does not match the terrain datum.", nameof(declaredWaterVerticalDatum));
        if (!string.Equals(terrain.PositiveVerticalDirection, declaredWaterPositiveVerticalDirection, StringComparison.Ordinal))
            throw new ArgumentException("The declared basin positive-vertical direction does not match the terrain convention.", nameof(declaredWaterPositiveVerticalDirection));
        if (waterSnapshot.CellWidthMeters != terrain.CellWidth || waterSnapshot.CellHeightMeters != terrain.CellHeight)
            throw new ArgumentException("Basin and terrain cell spacing must match exactly in V1.", nameof(waterSnapshot));
        if (terrainOffsetX < 0 || terrainOffsetX > terrain.Width - waterSnapshot.Width)
            throw new ArgumentOutOfRangeException(nameof(terrainOffsetX), "The basin grid must fit within the terrain along X.");
        if (terrainOffsetY < 0 || terrainOffsetY > terrain.Height - waterSnapshot.Height)
            throw new ArgumentOutOfRangeException(nameof(terrainOffsetY), "The basin grid must fit within the terrain along Y.");

        TerrainOffsetX = terrainOffsetX;
        TerrainOffsetY = terrainOffsetY;
        BedElevationToleranceMetres = bedElevationToleranceMetres;
        DeclaredWaterCoordinateFrameId = declaredWaterCoordinateFrameId;
        DeclaredWaterVerticalDatum = declaredWaterVerticalDatum;
        DeclaredWaterPositiveVerticalDirection = declaredWaterPositiveVerticalDirection;

        for (var y = 0; y < waterSnapshot.Height; y++)
        for (var x = 0; x < waterSnapshot.Width; x++)
        {
            var basinIndex = (y * waterSnapshot.Width) + x;
            var terrainElevation = terrain.SampleCell(terrainOffsetX + x, terrainOffsetY + y);
            var bedElevation = waterSnapshot.BedElevationMeters[basinIndex];
            if (Math.Abs(terrainElevation - bedElevation) > bedElevationToleranceMetres)
                throw new ArgumentException(
                    $"Basin bed elevation at ({x},{y}) does not match the mapped terrain revision within the declared tolerance.",
                    nameof(waterSnapshot));
        }

        TerrainWorldOriginX = terrain.OriginX + (terrainOffsetX * terrain.CellWidth);
        TerrainWorldOriginY = terrain.OriginY + (terrainOffsetY * terrain.CellHeight);
        if (!double.IsFinite(TerrainWorldOriginX) || !double.IsFinite(TerrainWorldOriginY))
            throw new ArgumentException("Mapped basin world origin must be finite.", nameof(terrainRevision));
    }

    /// <summary>Gets the stable schema identity.</summary>
    public string Schema => SchemaId;
    /// <summary>Gets the exact immutable terrain revision used for alignment.</summary>
    public GeologicalTerrainRevision2D TerrainRevision { get; }
    /// <summary>Gets the exact immutable water observation used for alignment.</summary>
    public BathymetricShallowWaterSnapshot2D WaterSnapshot { get; }
    /// <summary>Gets the terrain-cell X offset corresponding to basin cell (0,0).</summary>
    public int TerrainOffsetX { get; }
    /// <summary>Gets the terrain-cell Y offset corresponding to basin cell (0,0).</summary>
    public int TerrainOffsetY { get; }
    /// <summary>Gets the caller-declared basin coordinate-frame identity.</summary>
    public string DeclaredWaterCoordinateFrameId { get; }
    /// <summary>Gets the caller-declared basin vertical datum.</summary>
    public string DeclaredWaterVerticalDatum { get; }
    /// <summary>Gets the caller-declared basin positive-vertical direction.</summary>
    public string DeclaredWaterPositiveVerticalDirection { get; }
    /// <summary>Gets the accepted absolute bed-elevation comparison tolerance in metres.</summary>
    public double BedElevationToleranceMetres { get; }
    /// <summary>Gets the world X coordinate of basin cell (0,0)'s centre.</summary>
    public double TerrainWorldOriginX { get; }
    /// <summary>Gets the world Y coordinate of basin cell (0,0)'s centre.</summary>
    public double TerrainWorldOriginY { get; }

    /// <summary>Maps a basin-local cell to its exact terrain-grid cell; returns false outside the basin.</summary>
    public bool TryMapBasinCellToTerrainCell(int basinX, int basinY, out int terrainX, out int terrainY)
    {
        terrainX = 0;
        terrainY = 0;
        if ((uint)basinX >= (uint)WaterSnapshot.Width || (uint)basinY >= (uint)WaterSnapshot.Height)
            return false;
        terrainX = TerrainOffsetX + basinX;
        terrainY = TerrainOffsetY + basinY;
        return true;
    }
}
