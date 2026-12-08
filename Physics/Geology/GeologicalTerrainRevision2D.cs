namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// An immutable, identified terrain state revision with optional parent and applied geological event.
/// </summary>
public sealed class GeologicalTerrainRevision2D
{
    /// <summary>Creates the initial revision of a terrain history.</summary>
    /// <param name="revisionId">Stable identity of this revision.</param>
    /// <param name="terrain">Immutable terrain snapshot represented by this revision.</param>
    public GeologicalTerrainRevision2D(string revisionId, TerrainHeightField2D terrain)
    {
        RevisionId = RequireText(revisionId, nameof(revisionId));
        Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
    }

    internal GeologicalTerrainRevision2D(
        string revisionId,
        string parentRevisionId,
        TerrainHeightField2D terrain,
        GeologicalEventRecord appliedEvent)
    {
        RevisionId = RequireText(revisionId, nameof(revisionId));
        ParentRevisionId = RequireText(parentRevisionId, nameof(parentRevisionId));
        Terrain = terrain ?? throw new ArgumentNullException(nameof(terrain));
        AppliedEvent = appliedEvent ?? throw new ArgumentNullException(nameof(appliedEvent));
    }

    /// <summary>Stable identity of this immutable terrain revision.</summary>
    public string RevisionId { get; }

    /// <summary>Identity of the revision from which this revision was derived; null for an initial revision.</summary>
    public string? ParentRevisionId { get; }

    /// <summary>Immutable exterior terrain snapshot.</summary>
    public TerrainHeightField2D Terrain { get; }

    /// <summary>Geological event that produced this revision; null for an initial revision.</summary>
    public GeologicalEventRecord? AppliedEvent { get; }

    /// <summary>
    /// Queries elevation against this exact immutable revision.
    /// The result carries the revision identity and the terrain's spatial conventions.
    /// </summary>
    public TerrainElevationQueryResult2D QueryElevation(double worldX, double worldY)
    {
        if (!double.IsFinite(worldX) || !double.IsFinite(worldY))
            return TerrainElevationQueryResult2D.InvalidInput(this, worldX, worldY);

        var maximumX = Terrain.OriginX + ((Terrain.Width - 1) * Terrain.CellWidth);
        var maximumY = Terrain.OriginY + ((Terrain.Height - 1) * Terrain.CellHeight);
        if (worldX < Terrain.OriginX || worldX > maximumX ||
            worldY < Terrain.OriginY || worldY > maximumY)
        {
            return TerrainElevationQueryResult2D.OutsideBounds(this, worldX, worldY);
        }

        if (!Terrain.TrySampleElevation(worldX, worldY, out var elevation))
            return TerrainElevationQueryResult2D.NumericalFailure(this, worldX, worldY);

        return TerrainElevationQueryResult2D.Supported(this, worldX, worldY, elevation);
    }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A non-empty value is required.", parameterName);
        return value;
    }
}

/// <summary>
/// Thread-safe in-memory commit point for a single current geological terrain revision.
/// </summary>
/// <remarks>
/// Candidate construction and validation happen before commit. Commit uses optimistic source identity
/// and a lock so only one candidate derived from the current revision can advance the store. This is
/// an in-memory state boundary, not durable persistence, a multi-writer event ledger, or a replay engine.
/// </remarks>
public sealed class GeologicalTerrainRevisionStore2D
{
    private readonly object _gate = new();
    private readonly HashSet<string> _usedRevisionIds;
    private GeologicalTerrainRevision2D _current;

    /// <summary>Creates a store at the supplied initial immutable terrain revision.</summary>
    /// <param name="initialRevision">Initial authoritative terrain revision.</param>
    public GeologicalTerrainRevisionStore2D(GeologicalTerrainRevision2D initialRevision)
    {
        _current = initialRevision ?? throw new ArgumentNullException(nameof(initialRevision));
        _usedRevisionIds = new HashSet<string>(StringComparer.Ordinal) { initialRevision.RevisionId };
    }

    /// <summary>Gets the current committed revision using a thread-safe snapshot read.</summary>
    public GeologicalTerrainRevision2D Current
    {
        get { lock (_gate) return _current; }
    }

    /// <summary>
    /// Attempts to commit a candidate if it was derived from the exact current revision and the
    /// expected source identity still matches. A rejected candidate never changes the store.
    /// </summary>
    /// <param name="candidate">Previously constructed and validated candidate.</param>
    /// <param name="expectedSourceRevisionId">Optimistic concurrency identity expected by the caller.</param>
    /// <param name="committedRevision">The new revision on success, or current revision on rejection.</param>
    /// <returns>True only when the candidate becomes the new current revision.</returns>
    public bool TryCommit(
        GeologicalTerrainCandidate2D candidate,
        string expectedSourceRevisionId,
        out GeologicalTerrainRevision2D committedRevision)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        if (string.IsNullOrWhiteSpace(expectedSourceRevisionId))
            throw new ArgumentException("A non-empty expected source revision ID is required.", nameof(expectedSourceRevisionId));

        lock (_gate)
        {
            if (!ReferenceEquals(candidate.SourceRevision, _current) ||
                !string.Equals(expectedSourceRevisionId, _current.RevisionId, StringComparison.Ordinal) ||
                !string.Equals(candidate.GeologicalEvent.SourceRevisionId, _current.RevisionId, StringComparison.Ordinal) ||
                _usedRevisionIds.Contains(candidate.ResultRevisionId))
            {
                committedRevision = _current;
                return false;
            }

            committedRevision = new GeologicalTerrainRevision2D(
                candidate.ResultRevisionId,
                _current.RevisionId,
                candidate.Terrain,
                candidate.GeologicalEvent);
            _usedRevisionIds.Add(committedRevision.RevisionId);
            _current = committedRevision;
            return true;
        }
    }
}