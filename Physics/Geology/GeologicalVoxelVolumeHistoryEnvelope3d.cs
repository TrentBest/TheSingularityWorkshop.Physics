using System.Text.Json;
using System.Text.Json.Serialization;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// Versioned interchange for an ordered, contiguous geological voxel-volume revision history.
/// </summary>
/// <remarks>
/// A package is a self-contained root-to-head chain. It validates revision identity, dataset
/// continuity, and each child-to-parent link, but does not provide durable storage, event replay,
/// branching histories, or cryptographic content addressing.
/// </remarks>
public static class GeologicalVoxelVolumeHistoryEnvelope3d
{
    /// <summary>Stable schema identity for geological voxel-volume history interchange.</summary>
    public const string SchemaId = "singularity-physics.geological-voxel-volume-history.v1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true,
        MaxDepth = 64
    };

    /// <summary>Serializes a complete root-to-head chain of immutable revisions.</summary>
    public static string Serialize(IReadOnlyList<GeologicalVoxelVolumeRevision3d> revisions)
    {
        ValidateChain(revisions);
        var serialized = revisions.Select(revision =>
        {
            using var document = JsonDocument.Parse(GeologicalVoxelVolumeRevisionEnvelope3d.Serialize(revision));
            return document.RootElement.Clone();
        }).ToList();

        return JsonSerializer.Serialize(new SerializedHistory
        {
            Schema = SchemaId,
            Revisions = serialized
        }, JsonOptions);
    }

    /// <summary>Deserializes and validates a complete root-to-head chain.</summary>
    /// <param name="json">History package JSON.</param>
    /// <param name="maximumRevisionCount">Maximum revisions accepted.</param>
    /// <param name="maximumSamplesPerRevision">Maximum occupied/provenance samples per revision.</param>
    public static IReadOnlyList<GeologicalVoxelVolumeRevision3d> Deserialize(
        string json,
        int maximumRevisionCount = 10_000,
        int maximumSamplesPerRevision = 5_000_000)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("A geological history JSON payload is required.", nameof(json));
        if (maximumRevisionCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumRevisionCount));
        if (maximumSamplesPerRevision < 0)
            throw new ArgumentOutOfRangeException(nameof(maximumSamplesPerRevision));

        SerializedHistory record;
        try
        {
            record = JsonSerializer.Deserialize<SerializedHistory>(json, JsonOptions)
                ?? throw new ArgumentException("The geological history payload cannot be null.", nameof(json));
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("The geological history payload is malformed or violates its schema.", nameof(json), exception);
        }

        if (!string.Equals(record.Schema, SchemaId, StringComparison.Ordinal))
            throw new ArgumentException($"Unsupported geological history schema '{record.Schema}'.", nameof(json));
        if (record.Revisions is null || record.Revisions.Count == 0)
            throw new ArgumentException("A geological history must contain at least one revision.", nameof(json));
        if (record.Revisions.Count > maximumRevisionCount)
            throw new ArgumentOutOfRangeException(nameof(maximumRevisionCount), "The history exceeds the configured revision limit.");

        var revisions = new GeologicalVoxelVolumeRevision3d[record.Revisions.Count];
        for (var index = 0; index < revisions.Length; index++)
        {
            var item = record.Revisions[index];
            if (item.ValueKind != JsonValueKind.Object)
                throw new ArgumentException("Every history entry must be a geological revision object.", nameof(json));
            revisions[index] = GeologicalVoxelVolumeRevisionEnvelope3d.Deserialize(
                item.GetRawText(), maximumSamplesPerRevision);
        }

        ValidateChain(revisions);
        return Array.AsReadOnly(revisions);
    }

    private static void ValidateChain(IReadOnlyList<GeologicalVoxelVolumeRevision3d> revisions)
    {
        ArgumentNullException.ThrowIfNull(revisions);
        if (revisions.Count == 0)
            throw new ArgumentException("A geological history must contain at least one revision.", nameof(revisions));

        var datasetId = revisions[0]?.DatasetId
            ?? throw new ArgumentException("History revisions cannot be null.", nameof(revisions));
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var index = 0; index < revisions.Count; index++)
        {
            var revision = revisions[index]
                ?? throw new ArgumentException("History revisions cannot be null.", nameof(revisions));

            if (!string.Equals(revision.DatasetId, datasetId, StringComparison.Ordinal))
                throw new ArgumentException("Every revision in a history must belong to the same dataset.", nameof(revisions));
            if (!seen.Add(revision.RevisionId))
                throw new ArgumentException($"Duplicate revision identity '{revision.RevisionId}' in history.", nameof(revisions));

            if (index == 0)
            {
                if (revision.ParentRevisionId is not null || revision.AppliedEvent is not null)
                    throw new ArgumentException("The first history entry must be an initial revision without parent/event lineage.", nameof(revisions));
                continue;
            }

            var previous = revisions[index - 1];
            if (!string.Equals(revision.ParentRevisionId, previous.RevisionId, StringComparison.Ordinal))
                throw new ArgumentException("History entries must form one contiguous root-to-head parent chain.", nameof(revisions));
            if (revision.AppliedEvent is null ||
                !string.Equals(revision.AppliedEvent.SourceRevisionId, previous.RevisionId, StringComparison.Ordinal) ||
                !string.Equals(revision.AppliedEvent.ResultRevisionId, revision.RevisionId, StringComparison.Ordinal))
                throw new ArgumentException("Every child revision must carry an event linking its adjacent parent and result identities.", nameof(revisions));
        }
    }

    private sealed class SerializedHistory
    {
        public required string Schema { get; init; }
        public required List<JsonElement> Revisions { get; init; }
    }
}
