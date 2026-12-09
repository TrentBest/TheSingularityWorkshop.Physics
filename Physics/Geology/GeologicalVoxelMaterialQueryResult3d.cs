using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Outcome of querying material occupancy in a sparse geological voxel revision.</summary>
public enum GeologicalVoxelMaterialQueryStatus3d
{
    /// <summary>The point maps to an occupied voxel with known material and geological provenance.</summary>
    Supported,
    /// <summary>No occupied sample exists and this revision declares no complete classification coverage.</summary>
    Unknown,
    /// <summary>No occupied sample exists inside the declared complete classification coverage.</summary>
    KnownEmpty,
    /// <summary>The mapped voxel lies outside the declared complete classification coverage.</summary>
    OutsideCoverage,
    /// <summary>World-to-voxel mapping exceeds the supported integer grid or finite numeric range.</summary>
    NumericalFailure
}

/// <summary>An immutable material/provenance observation bound to one exact geological volume revision.</summary>
public sealed class GeologicalVoxelMaterialQueryResult3d
{
    private GeologicalVoxelMaterialQueryResult3d(
        GeologicalVoxelVolumeRevision3d revision,
        Vector3d worldPosition,
        GridCoordinate3i? voxel,
        GeologicalVoxelMaterialQueryStatus3d status,
        int? materialId,
        GeologicalVoxelProvenanceSample3d? provenance)
    {
        RevisionId = revision.RevisionId;
        DatasetId = revision.DatasetId;
        WorldPosition = worldPosition;
        Voxel = voxel;
        Status = status;
        MaterialId = materialId;
        Provenance = provenance;
        CoordinateFrameId = revision.Envelope.CoordinateFrameId;
        LinearUnit = revision.Envelope.LinearUnit;
        AxisConvention = revision.Envelope.AxisConvention;
        VerticalDatum = revision.Envelope.VerticalDatum;
        VerticalPositiveDirection = revision.Envelope.VerticalPositiveDirection;
        MaterialCatalogId = revision.Envelope.MaterialCatalogId;
    }

    /// <summary>Exact immutable source revision queried.</summary>
    public string RevisionId { get; }
    /// <summary>Stable dataset identity.</summary>
    public string DatasetId { get; }
    /// <summary>Requested world-space point in the declared coordinate frame.</summary>
    public Vector3d WorldPosition { get; }
    /// <summary>Containing integer voxel when world-to-grid mapping succeeded.</summary>
    public GridCoordinate3i? Voxel { get; }
    /// <summary>Explicit support outcome; unknown occupancy is never converted to empty.</summary>
    public GeologicalVoxelMaterialQueryStatus3d Status { get; }
    /// <summary>Caller-defined material identity, populated only for Supported.</summary>
    public int? MaterialId { get; }
    /// <summary>Stratigraphic and formation-event provenance, populated only for Supported.</summary>
    public GeologicalVoxelProvenanceSample3d? Provenance { get; }
    /// <summary>Declared coordinate frame identity.</summary>
    public string CoordinateFrameId { get; }
    /// <summary>Declared linear unit for world coordinates and voxel size.</summary>
    public string LinearUnit { get; }
    /// <summary>Declared axis convention.</summary>
    public string AxisConvention { get; }
    /// <summary>Declared vertical datum.</summary>
    public string VerticalDatum { get; }
    /// <summary>Declared positive vertical direction.</summary>
    public string VerticalPositiveDirection { get; }
    /// <summary>Identity/version of the caller-owned material catalogue.</summary>
    public string MaterialCatalogId { get; }

    internal static GeologicalVoxelMaterialQueryResult3d Create(
        GeologicalVoxelVolumeRevision3d revision,
        Vector3d worldPosition,
        GridCoordinate3i? voxel,
        GeologicalVoxelMaterialQueryStatus3d status,
        int? materialId,
        GeologicalVoxelProvenanceSample3d? provenance)
    {
        if (status == GeologicalVoxelMaterialQueryStatus3d.Supported &&
            (!materialId.HasValue || !provenance.HasValue))
            throw new ArgumentException("Supported voxel queries require material and provenance evidence.");
        if (status != GeologicalVoxelMaterialQueryStatus3d.Supported &&
            (materialId.HasValue || provenance.HasValue))
            throw new ArgumentException("Non-supported voxel queries cannot contain material or provenance values.");
        return new GeologicalVoxelMaterialQueryResult3d(
            revision, worldPosition, voxel, status, materialId, provenance);
    }
}
