using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Classification of a voxel's change between two adjacent immutable geological revisions.</summary>
public enum GeologicalVoxelRevisionChangeKind3d
{
    /// <summary>A voxel became occupied.</summary>
    Added,
    /// <summary>A previously occupied voxel became empty.</summary>
    Removed,
    /// <summary>An occupied voxel retained its address but changed material identity.</summary>
    MaterialChanged,
    /// <summary>A voxel retained its material identity but changed layer or formation-event provenance.</summary>
    ProvenanceChanged
}

/// <summary>One deterministic, address-specific change between two geological voxel revisions.</summary>
public sealed record GeologicalVoxelRevisionChange3d(
    GridCoordinate3i Voxel,
    GeologicalVoxelRevisionChangeKind3d Kind,
    int? PreviousMaterialId,
    int? ResultMaterialId,
    GeologicalVoxelProvenanceSample3d? PreviousProvenance,
    GeologicalVoxelProvenanceSample3d? ResultProvenance);

/// <summary>
/// Compares adjacent immutable geological voxel revisions without inferring physical behavior.
/// </summary>
/// <remarks>
/// Both revisions must describe the same dataset, region, coordinate reference, material catalogue,
/// and voxel grid. The result is a deterministic sparse address diff; it does not estimate volume,
/// mass, deformation, causality, or event replay. Coverage declarations are reported separately
/// because a change in classification completeness is not itself a material edit.
/// </remarks>
public sealed class GeologicalVoxelRevisionDiff3d
{
    private GeologicalVoxelRevisionDiff3d(
        GeologicalVoxelVolumeRevision3d source,
        GeologicalVoxelVolumeRevision3d result,
        IReadOnlyList<GeologicalVoxelRevisionChange3d> changes)
    {
        SourceRevisionId = source.RevisionId;
        ResultRevisionId = result.RevisionId;
        DatasetId = source.DatasetId;
        Changes = Array.AsReadOnly(changes.ToArray());
        SourceCoverage = source.Coverage;
        ResultCoverage = result.Coverage;
        CoverageChanged = !SameCoverage(source.Coverage, result.Coverage);
        CoordinateFrameId = source.Envelope.CoordinateFrameId;
        LinearUnit = source.Envelope.LinearUnit;
        AxisConvention = source.Envelope.AxisConvention;
        VerticalDatum = source.Envelope.VerticalDatum;
        VerticalPositiveDirection = source.Envelope.VerticalPositiveDirection;
        MaterialCatalogId = source.Envelope.MaterialCatalogId;
    }

    /// <summary>Identity of the earlier immutable revision.</summary>
    public string SourceRevisionId { get; }
    /// <summary>Identity of the later immutable revision.</summary>
    public string ResultRevisionId { get; }
    /// <summary>Stable dataset identity shared by both revisions.</summary>
    public string DatasetId { get; }
    /// <summary>Voxel changes in deterministic lexicographical address order.</summary>
    public IReadOnlyList<GeologicalVoxelRevisionChange3d> Changes { get; }
    /// <summary>Coverage declaration on the source revision, or null when undeclared.</summary>
    public GeologicalVoxelCoverage3d? SourceCoverage { get; }
    /// <summary>Coverage declaration on the result revision, or null when undeclared.</summary>
    public GeologicalVoxelCoverage3d? ResultCoverage { get; }
    /// <summary>Whether complete-classification coverage metadata changed.</summary>
    public bool CoverageChanged { get; }
    /// <summary>Declared coordinate frame shared by both revisions.</summary>
    public string CoordinateFrameId { get; }
    /// <summary>Declared linear unit shared by both revisions.</summary>
    public string LinearUnit { get; }
    /// <summary>Declared axis convention shared by both revisions.</summary>
    public string AxisConvention { get; }
    /// <summary>Declared vertical datum shared by both revisions.</summary>
    public string VerticalDatum { get; }
    /// <summary>Declared positive vertical direction shared by both revisions.</summary>
    public string VerticalPositiveDirection { get; }
    /// <summary>Caller-owned material catalogue identity shared by both revisions.</summary>
    public string MaterialCatalogId { get; }

    /// <summary>Builds a sparse voxel diff for two compatible revisions of the same dataset.</summary>
    /// <remarks>
    /// This operation compares state only. It does not require that the result revision's parent
    /// identity names the source revision; callers may compare any two compatible snapshots.
    /// </remarks>
    public static GeologicalVoxelRevisionDiff3d Compare(
        GeologicalVoxelVolumeRevision3d source,
        GeologicalVoxelVolumeRevision3d result)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(result);
        EnsureCompatible(source, result);

        var sourceSamples = source.Envelope.Snapshot.Samples.ToDictionary(sample => sample.Voxel);
        var resultSamples = result.Envelope.Snapshot.Samples.ToDictionary(sample => sample.Voxel);
        var addresses = new HashSet<GridCoordinate3i>(sourceSamples.Keys);
        addresses.UnionWith(resultSamples.Keys);
        var orderedAddresses = addresses.ToArray();
        Array.Sort(orderedAddresses, GridCoordinate3iComparer.Instance);

        var changes = new List<GeologicalVoxelRevisionChange3d>();
        foreach (var voxel in orderedAddresses)
        {
            var hasSource = sourceSamples.TryGetValue(voxel, out var sourceMaterial);
            var hasResult = resultSamples.TryGetValue(voxel, out var resultMaterial);
            source.Provenance.TryGet(voxel, out var sourceProvenance);
            result.Provenance.TryGet(voxel, out var resultProvenance);

            GeologicalVoxelRevisionChangeKind3d? kind = (hasSource, hasResult) switch
            {
                (false, true) => GeologicalVoxelRevisionChangeKind3d.Added,
                (true, false) => GeologicalVoxelRevisionChangeKind3d.Removed,
                (true, true) when sourceMaterial.MaterialId != resultMaterial.MaterialId =>
                    GeologicalVoxelRevisionChangeKind3d.MaterialChanged,
                (true, true) when !SameProvenance(sourceProvenance, resultProvenance) =>
                    GeologicalVoxelRevisionChangeKind3d.ProvenanceChanged,
                _ => null
            };

            if (kind is null)
                continue;

            changes.Add(new GeologicalVoxelRevisionChange3d(
                voxel,
                kind.Value,
                hasSource ? sourceMaterial.MaterialId : null,
                hasResult ? resultMaterial.MaterialId : null,
                hasSource ? sourceProvenance : null,
                hasResult ? resultProvenance : null));
        }

        return new GeologicalVoxelRevisionDiff3d(source, result, changes);
    }

    private static void EnsureCompatible(
        GeologicalVoxelVolumeRevision3d source,
        GeologicalVoxelVolumeRevision3d result)
    {
        var left = source.Envelope;
        var right = result.Envelope;
        var leftGrid = left.Snapshot;
        var rightGrid = right.Snapshot;
        if (!string.Equals(source.DatasetId, result.DatasetId, StringComparison.Ordinal) ||
            !string.Equals(left.RegionId, right.RegionId, StringComparison.Ordinal) ||
            !string.Equals(left.CoordinateFrameId, right.CoordinateFrameId, StringComparison.Ordinal) ||
            !string.Equals(left.LinearUnit, right.LinearUnit, StringComparison.Ordinal) ||
            !string.Equals(left.AxisConvention, right.AxisConvention, StringComparison.Ordinal) ||
            !string.Equals(left.VerticalDatum, right.VerticalDatum, StringComparison.Ordinal) ||
            !string.Equals(left.VerticalPositiveDirection, right.VerticalPositiveDirection, StringComparison.Ordinal) ||
            !string.Equals(left.MaterialCatalogId, right.MaterialCatalogId, StringComparison.Ordinal) ||
            leftGrid.Origin != rightGrid.Origin ||
            leftGrid.VoxelSize != rightGrid.VoxelSize ||
            leftGrid.ChunkSize != rightGrid.ChunkSize)
            throw new ArgumentException("Revisions must share dataset, region, spatial reference, material catalogue, and voxel-grid geometry.");
    }

    private static bool SameProvenance(
        GeologicalVoxelProvenanceSample3d left,
        GeologicalVoxelProvenanceSample3d right) =>
        string.Equals(left.LayerId, right.LayerId, StringComparison.Ordinal) &&
        left.MaterialId == right.MaterialId &&
        string.Equals(left.FormationEventId, right.FormationEventId, StringComparison.Ordinal);

    private static bool SameCoverage(GeologicalVoxelCoverage3d? left, GeologicalVoxelCoverage3d? right) =>
        left is null
            ? right is null
            : right is not null &&
              left.MinimumInclusive == right.MinimumInclusive &&
              left.MaximumInclusive == right.MaximumInclusive;
}
