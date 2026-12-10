using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Classification of one contiguous interval in a revision-bound voxel column.</summary>
public enum GeologicalVoxelColumnIntervalStatus3d
{
    /// <summary>Occupied voxels share one material and one exact geological provenance identity.</summary>
    Supported,
    /// <summary>Unoccupied voxels lie inside the revision's declared complete classification coverage.</summary>
    KnownEmpty,
    /// <summary>Unoccupied voxels have no complete classification declaration.</summary>
    Unknown,
    /// <summary>Unoccupied voxels lie outside the revision's declared coverage.</summary>
    OutsideCoverage
}

/// <summary>A contiguous, provenance-consistent run of voxel addresses in one vertical grid column.</summary>
public sealed record GeologicalVoxelColumnInterval3d(
    int MinimumVoxelZInclusive,
    int MaximumVoxelZInclusive,
    double MinimumWorldZBoundary,
    double MaximumWorldZBoundary,
    GeologicalVoxelColumnIntervalStatus3d Status,
    int? MaterialId,
    GeologicalVoxelProvenanceSample3d? Provenance);

/// <summary>Immutable result of inspecting a bounded vertical column in one geological volume revision.</summary>
public sealed class GeologicalVoxelColumnQueryResult3d
{
    private readonly IReadOnlyList<GeologicalVoxelColumnInterval3d> _intervals;

    internal GeologicalVoxelColumnQueryResult3d(
        GeologicalVoxelVolumeRevision3d revision,
        GridCoordinate3i column,
        int minimumVoxelZInclusive,
        int maximumVoxelZInclusive,
        bool numericalFailure,
        IReadOnlyList<GeologicalVoxelColumnInterval3d> intervals)
    {
        RevisionId = revision.RevisionId;
        DatasetId = revision.DatasetId;
        ColumnX = column.X;
        ColumnY = column.Y;
        MinimumVoxelZInclusive = minimumVoxelZInclusive;
        MaximumVoxelZInclusive = maximumVoxelZInclusive;
        Status = numericalFailure ? GeologicalVoxelColumnQueryStatus3d.NumericalFailure : GeologicalVoxelColumnQueryStatus3d.Complete;
        _intervals = Array.AsReadOnly(intervals.ToArray());
        var envelope = revision.Envelope;
        CoordinateFrameId = envelope.CoordinateFrameId;
        LinearUnit = envelope.LinearUnit;
        AxisConvention = envelope.AxisConvention;
        VerticalDatum = envelope.VerticalDatum;
        VerticalPositiveDirection = envelope.VerticalPositiveDirection;
        MaterialCatalogId = envelope.MaterialCatalogId;
    }

    /// <summary>Exact immutable source revision queried.</summary>
    public string RevisionId { get; }
    /// <summary>Stable dataset identity.</summary>
    public string DatasetId { get; }
    /// <summary>Fixed X voxel address of this column.</summary>
    public int ColumnX { get; }
    /// <summary>Fixed Y voxel address of this column.</summary>
    public int ColumnY { get; }
    /// <summary>Requested inclusive minimum Z voxel index.</summary>
    public int MinimumVoxelZInclusive { get; }
    /// <summary>Requested inclusive maximum Z voxel index.</summary>
    public int MaximumVoxelZInclusive { get; }
    /// <summary>Whether the requested column was completely represented within finite world-coordinate bounds.</summary>
    public GeologicalVoxelColumnQueryStatus3d Status { get; }
    /// <summary>Ordered, immutable contiguous intervals; empty when numeric boundary calculation failed.</summary>
    public IReadOnlyList<GeologicalVoxelColumnInterval3d> Intervals => _intervals;
    /// <summary>Declared coordinate frame.</summary>
    public string CoordinateFrameId { get; }
    /// <summary>Declared linear unit.</summary>
    public string LinearUnit { get; }
    /// <summary>Declared axis convention.</summary>
    public string AxisConvention { get; }
    /// <summary>Declared vertical datum.</summary>
    public string VerticalDatum { get; }
    /// <summary>Declared positive vertical direction; numeric interval bounds are not relabelled as up/down.</summary>
    public string VerticalPositiveDirection { get; }
    /// <summary>Identity/version of the caller-owned material catalogue.</summary>
    public string MaterialCatalogId { get; }
}

/// <summary>Overall completion status of a bounded voxel-column query.</summary>
public enum GeologicalVoxelColumnQueryStatus3d
{
    /// <summary>Every requested voxel was classified and represented by finite world-coordinate boundaries.</summary>
    Complete,
    /// <summary>At least one requested world-coordinate boundary exceeded the finite numeric range.</summary>
    NumericalFailure
}

public sealed partial class GeologicalVoxelVolumeRevision3d
{
    /// <summary>
    /// Inspects a bounded vertical column and coalesces only adjacent voxels with identical classification and provenance.
    /// </summary>
    /// <param name="columnX">Fixed X voxel index.</param>
    /// <param name="columnY">Fixed Y voxel index.</param>
    /// <param name="minimumVoxelZInclusive">Inclusive minimum Z voxel index.</param>
    /// <param name="maximumVoxelZInclusive">Inclusive maximum Z voxel index.</param>
    /// <param name="maximumVoxelCount">Safety bound preventing accidentally unbounded dense scans.</param>
    /// <remarks>
    /// This is a voxel-address projection, not a continuous stratigraphic reconstruction. Numeric world-Z
    /// boundaries follow the grid's Z axis; their physical up/down meaning remains the declared metadata.
    /// No material properties or geological continuity are inferred.
    /// </remarks>
    public GeologicalVoxelColumnQueryResult3d QueryVoxelColumn(
        int columnX,
        int columnY,
        int minimumVoxelZInclusive,
        int maximumVoxelZInclusive,
        int maximumVoxelCount = 100_000)
    {
        if (minimumVoxelZInclusive > maximumVoxelZInclusive)
            throw new ArgumentException("Minimum voxel Z must not exceed maximum voxel Z.");
        if (maximumVoxelCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumVoxelCount), "Maximum voxel count must be positive.");

        var count = (long)maximumVoxelZInclusive - minimumVoxelZInclusive + 1L;
        if (count > maximumVoxelCount)
            throw new ArgumentOutOfRangeException(nameof(maximumVoxelCount), "Requested column exceeds the configured voxel scan limit.");

        var snapshot = Envelope.Snapshot;
        var intervals = new List<GeologicalVoxelColumnInterval3d>();
        GeologicalVoxelColumnInterval3d? current = null;

        for (long z = minimumVoxelZInclusive; z <= maximumVoxelZInclusive; z++)
        {
            var voxel = new GridCoordinate3i(columnX, columnY, (int)z);
            var materialId = snapshot.GetMaterialId(voxel);
            GeologicalVoxelColumnIntervalStatus3d status;
            GeologicalVoxelProvenanceSample3d? provenance = null;

            if (materialId > 0)
            {
                status = GeologicalVoxelColumnIntervalStatus3d.Supported;
                if (!Provenance.TryGet(voxel, out var sample))
                    throw new InvalidOperationException("An occupied voxel in a geological revision must have bound provenance.");
                provenance = sample;
            }
            else
            {
                status = Coverage is null
                    ? GeologicalVoxelColumnIntervalStatus3d.Unknown
                    : Coverage.Contains(voxel)
                        ? GeologicalVoxelColumnIntervalStatus3d.KnownEmpty
                        : GeologicalVoxelColumnIntervalStatus3d.OutsideCoverage;
            }

            var lower = WorldZBoundary(snapshot.Origin.Z, z, snapshot.VoxelSize);
            var upper = WorldZBoundary(snapshot.Origin.Z, z + 1L, snapshot.VoxelSize);
            if (!double.IsFinite(lower) || !double.IsFinite(upper))
                return new GeologicalVoxelColumnQueryResult3d(
                    this, new GridCoordinate3i(columnX, columnY, minimumVoxelZInclusive),
                    minimumVoxelZInclusive, maximumVoxelZInclusive, true,
                    Array.Empty<GeologicalVoxelColumnInterval3d>());

            var canMerge = current is not null &&
                (long)current.MaximumVoxelZInclusive + 1L == z &&
                current.Status == status &&
                current.MaterialId == materialIdOrNull(status, materialId) &&
                SameProvenance(current.Provenance, provenance);

            if (canMerge)
            {
                current = current! with
                {
                    MaximumVoxelZInclusive = (int)z,
                    MaximumWorldZBoundary = upper
                };
                intervals[^1] = current;
            }
            else
            {
                current = new GeologicalVoxelColumnInterval3d(
                    (int)z, (int)z, lower, upper, status,
                    materialIdOrNull(status, materialId), provenance);
                intervals.Add(current);
            }
        }

        return new GeologicalVoxelColumnQueryResult3d(
            this, new GridCoordinate3i(columnX, columnY, minimumVoxelZInclusive),
            minimumVoxelZInclusive, maximumVoxelZInclusive, false, intervals);
    }

    private static bool SameProvenance(
        GeologicalVoxelProvenanceSample3d? left,
        GeologicalVoxelProvenanceSample3d? right) =>
        left.HasValue == right.HasValue &&
        (!left.HasValue ||
         (string.Equals(left.Value.LayerId, right!.Value.LayerId, StringComparison.Ordinal) &&
          left.Value.MaterialId == right.Value.MaterialId &&
          string.Equals(left.Value.FormationEventId, right.Value.FormationEventId, StringComparison.Ordinal)));

    private static int? materialIdOrNull(GeologicalVoxelColumnIntervalStatus3d status, int materialId) =>
        status == GeologicalVoxelColumnIntervalStatus3d.Supported ? materialId : null;

    private static double WorldZBoundary(double origin, long voxelIndex, double voxelSize) =>
        origin + (voxelIndex * voxelSize);
}
