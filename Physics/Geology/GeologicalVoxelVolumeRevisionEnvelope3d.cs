using System.Text.Json;
using System.Text.Json.Serialization;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>
/// Versioned interchange boundary for one immutable geological voxel-volume revision.
/// </summary>
/// <remarks>
/// This format composes the existing generic sparse-volume envelope with geology-owned
/// coverage, per-occupied-voxel provenance, and optional revision-event lineage. It does
/// not change the generic sparse-volume schema and is not a durable revision store,
/// transaction log, or event replay engine.
/// </remarks>
public static class GeologicalVoxelVolumeRevisionEnvelope3d
{
    /// <summary>Stable schema identity for geological voxel-volume revision interchange.</summary>
    public const string SchemaId = "singularity-physics.geological-voxel-volume-revision.v1";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        WriteIndented = true,
        MaxDepth = 48
    };

    /// <summary>Serializes one revision without dropping geology-specific annotations or lineage.</summary>
    public static string Serialize(GeologicalVoxelVolumeRevision3d revision)
    {
        ArgumentNullException.ThrowIfNull(revision);

        using var envelopeDocument = JsonDocument.Parse(revision.Envelope.Serialize());
        var record = new SerializedRevision
        {
            Schema = SchemaId,
            Envelope = envelopeDocument.RootElement.Clone(),
            Provenance = revision.Provenance.Samples.Select(sample => new SerializedProvenance
            {
                X = sample.Voxel.X,
                Y = sample.Voxel.Y,
                Z = sample.Voxel.Z,
                LayerId = sample.LayerId,
                MaterialId = sample.MaterialId,
                FormationEventId = sample.FormationEventId
            }).ToList(),
            Coverage = revision.Coverage is null ? null : new SerializedCoverage
            {
                Minimum = ToCoordinate(revision.Coverage.MinimumInclusive),
                Maximum = ToCoordinate(revision.Coverage.MaximumInclusive)
            },
            ParentRevisionId = revision.ParentRevisionId,
            AppliedEvent = revision.AppliedEvent is null ? null : ToEvent(revision.AppliedEvent)
        };

        return JsonSerializer.Serialize(record, JsonOptions);
    }

    /// <summary>
    /// Deserializes a geological revision and validates that all annotations bind to its exact envelope.
    /// </summary>
    /// <param name="json">Complete geological revision JSON payload.</param>
    /// <param name="maximumSampleCount">Maximum occupied voxel/provenance samples accepted.</param>
    /// <exception cref="ArgumentException">The payload is malformed or violates the revision contract.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A configured sample limit is invalid or exceeded.</exception>
    public static GeologicalVoxelVolumeRevision3d Deserialize(
        string json,
        int maximumSampleCount = 5_000_000)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new ArgumentException("A geological revision JSON payload is required.", nameof(json));
        if (maximumSampleCount < 0)
            throw new ArgumentOutOfRangeException(nameof(maximumSampleCount));

        SerializedRevision record;
        try
        {
            record = JsonSerializer.Deserialize<SerializedRevision>(json, JsonOptions)
                ?? throw new ArgumentException("The geological revision payload cannot be null.", nameof(json));
        }
        catch (JsonException exception)
        {
            throw new ArgumentException("The geological revision payload is malformed or violates its schema.", nameof(json), exception);
        }

        if (!string.Equals(record.Schema, SchemaId, StringComparison.Ordinal))
            throw new ArgumentException($"Unsupported geological revision schema '{record.Schema}'.", nameof(json));
        if (record.Envelope.ValueKind != JsonValueKind.Object || record.Provenance is null)
            throw new ArgumentException("The payload must include a sparse-volume envelope and provenance array.", nameof(json));
        if (record.Provenance.Count > maximumSampleCount)
            throw new ArgumentOutOfRangeException(nameof(maximumSampleCount), "The payload exceeds the configured provenance sample limit.");

        var envelope = SparseMaterialVoxelVolumeEnvelope3d.Deserialize(
            record.Envelope.GetRawText(), maximumSampleCount);
        if (record.Provenance.Count != envelope.Snapshot.SolidVoxelCount)
            throw new ArgumentException("Every occupied voxel must have exactly one geological provenance sample.", nameof(json));

        var provenanceSamples = new GeologicalVoxelProvenanceSample3d[record.Provenance.Count];
        for (var index = 0; index < provenanceSamples.Length; index++)
        {
            var sample = record.Provenance[index];
            if (sample is null)
                throw new ArgumentException("Provenance samples cannot be null.", nameof(json));
            provenanceSamples[index] = new GeologicalVoxelProvenanceSample3d(
                new GridCoordinate3i(sample.X, sample.Y, sample.Z),
                sample.LayerId,
                sample.MaterialId,
                sample.FormationEventId);
        }

        var provenance = new GeologicalVoxelProvenance3d(envelope, provenanceSamples);
        GeologicalVoxelCoverage3d? coverage = null;
        if (record.Coverage is not null)
        {
            if (record.Coverage.Minimum is null || record.Coverage.Maximum is null)
                throw new ArgumentException("Coverage must include minimum and maximum inclusive coordinates.", nameof(json));
            coverage = new GeologicalVoxelCoverage3d(
                FromCoordinate(record.Coverage.Minimum),
                FromCoordinate(record.Coverage.Maximum));
        }

        if ((record.ParentRevisionId is null) != (record.AppliedEvent is null))
            throw new ArgumentException("Parent revision identity and applied event must either both be present or both be absent.", nameof(json));

        if (record.AppliedEvent is null)
            return new GeologicalVoxelVolumeRevision3d(envelope, provenance, coverage);

        var appliedEvent = FromEvent(record.AppliedEvent);
        if (!string.Equals(appliedEvent.SourceRevisionId, record.ParentRevisionId, StringComparison.Ordinal))
            throw new ArgumentException("Applied event source revision must match the parent revision identity.", nameof(json));
        if (!string.Equals(appliedEvent.ResultRevisionId, envelope.RevisionId, StringComparison.Ordinal))
            throw new ArgumentException("Applied event result revision must match the embedded volume revision.", nameof(json));

        return new GeologicalVoxelVolumeRevision3d(
            record.ParentRevisionId!,
            envelope,
            provenance,
            appliedEvent,
            coverage);
    }

    private static JsonElement ParseJsonObject(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private static SerializedCoordinate ToCoordinate(GridCoordinate3i value) => new()
    {
        X = value.X,
        Y = value.Y,
        Z = value.Z
    };

    private static GridCoordinate3i FromCoordinate(SerializedCoordinate value) =>
        new(value.X, value.Y, value.Z);

    private static SerializedEvent ToEvent(GeologicalEventRecord value) => new()
    {
        EventId = value.EventId,
        EventTypeId = value.EventTypeId,
        Time = new SerializedTime
        {
            StartAgeYearsBeforePresent = value.Time.StartAgeYearsBeforePresent,
            EndAgeYearsBeforePresent = value.Time.EndAgeYearsBeforePresent,
            SimulationStartSeconds = value.Time.SimulationStartSeconds,
            SimulationEndSeconds = value.Time.SimulationEndSeconds,
            StepIndex = value.Time.StepIndex
        },
        SourceRevisionId = value.SourceRevisionId,
        ResultRevisionId = value.ResultRevisionId,
        ModelId = value.ModelId,
        ModelVersion = value.ModelVersion,
        AlgorithmId = value.AlgorithmId,
        AlgorithmVersion = value.AlgorithmVersion,
        ParametersJson = ParseJsonObject(value.ParametersJson),
        Summary = value.Summary
    };

    private static GeologicalEventRecord FromEvent(SerializedEvent value)
    {
        if (value.Time is null || value.ParametersJson.ValueKind != JsonValueKind.Object)
            throw new ArgumentException("Applied event must include a valid time interval and JSON-object parameters.");

        var time = new GeologicalTimeInterval(
            value.Time.StartAgeYearsBeforePresent,
            value.Time.EndAgeYearsBeforePresent,
            value.Time.SimulationStartSeconds,
            value.Time.SimulationEndSeconds,
            value.Time.StepIndex);

        return new GeologicalEventRecord(
            value.EventId,
            value.EventTypeId,
            time,
            value.SourceRevisionId,
            value.ResultRevisionId,
            value.ModelId,
            value.ModelVersion,
            value.AlgorithmId,
            value.AlgorithmVersion,
            value.ParametersJson.GetRawText(),
            value.Summary);
    }

    private sealed class SerializedRevision
    {
        public required string Schema { get; init; }
        public required JsonElement Envelope { get; init; }
        public required List<SerializedProvenance> Provenance { get; init; }
        public SerializedCoverage? Coverage { get; init; }
        public string? ParentRevisionId { get; init; }
        public SerializedEvent? AppliedEvent { get; init; }
    }

    private sealed class SerializedProvenance
    {
        public required int X { get; init; }
        public required int Y { get; init; }
        public required int Z { get; init; }
        public required string LayerId { get; init; }
        public required int MaterialId { get; init; }
        public required string FormationEventId { get; init; }
    }

    private sealed class SerializedCoverage
    {
        public required SerializedCoordinate Minimum { get; init; }
        public required SerializedCoordinate Maximum { get; init; }
    }

    private sealed class SerializedCoordinate
    {
        public required int X { get; init; }
        public required int Y { get; init; }
        public required int Z { get; init; }
    }

    private sealed class SerializedTime
    {
        public required double StartAgeYearsBeforePresent { get; init; }
        public required double EndAgeYearsBeforePresent { get; init; }
        public required double SimulationStartSeconds { get; init; }
        public required double SimulationEndSeconds { get; init; }
        public required long StepIndex { get; init; }
    }

    private sealed class SerializedEvent
    {
        public required string EventId { get; init; }
        public required string EventTypeId { get; init; }
        public required SerializedTime Time { get; init; }
        public required string SourceRevisionId { get; init; }
        public required string ResultRevisionId { get; init; }
        public required string ModelId { get; init; }
        public required string ModelVersion { get; init; }
        public required string AlgorithmId { get; init; }
        public required string AlgorithmVersion { get; init; }
        public required JsonElement ParametersJson { get; init; }
        public required string Summary { get; init; }
    }
}
