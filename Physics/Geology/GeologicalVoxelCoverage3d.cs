namespace TheSingularityWorkshop.Physics.Geology;

using TheSingularityWorkshop.Physics.Spatial;

/// <summary>
/// Declares a completely classified, axis-aligned region of a geological voxel grid.
/// </summary>
/// <remarks>
/// Bounds are inclusive integer voxel coordinates. Within this region, an absent material sample
/// is known empty; outside it, absence is outside the declared coverage. This is a caller assertion
/// about classification completeness, not a survey-quality estimate or a physical material property.
/// </remarks>
public sealed class GeologicalVoxelCoverage3d
{
    /// <summary>Creates complete coverage using inclusive minimum and maximum voxel coordinates.</summary>
    public GeologicalVoxelCoverage3d(GridCoordinate3i minimumInclusive, GridCoordinate3i maximumInclusive)
    {
        if (minimumInclusive.X > maximumInclusive.X ||
            minimumInclusive.Y > maximumInclusive.Y ||
            minimumInclusive.Z > maximumInclusive.Z)
            throw new ArgumentException("Coverage minimum coordinates must not exceed maximum coordinates.");

        MinimumInclusive = minimumInclusive;
        MaximumInclusive = maximumInclusive;
    }

    /// <summary>Minimum covered voxel coordinate on each axis, inclusive.</summary>
    public GridCoordinate3i MinimumInclusive { get; }

    /// <summary>Maximum covered voxel coordinate on each axis, inclusive.</summary>
    public GridCoordinate3i MaximumInclusive { get; }

    /// <summary>Returns whether a voxel lies within all three inclusive coverage intervals.</summary>
    public bool Contains(GridCoordinate3i voxel) =>
        voxel.X >= MinimumInclusive.X && voxel.X <= MaximumInclusive.X &&
        voxel.Y >= MinimumInclusive.Y && voxel.Y <= MaximumInclusive.Y &&
        voxel.Z >= MinimumInclusive.Z && voxel.Z <= MaximumInclusive.Z;

    internal void EnsureContainsAllOccupied(SparseMaterialVoxelVolumeSnapshot3d snapshot)
    {
        foreach (var sample in snapshot.Samples)
        {
            if (!Contains(sample.Voxel))
                throw new ArgumentException(
                    $"Occupied voxel {sample.Voxel} lies outside the declared complete geological coverage.",
                    nameof(snapshot));
        }
    }
}
