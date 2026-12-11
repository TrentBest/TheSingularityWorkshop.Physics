using System.Text.Json.Nodes;
using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class GeologicalVoxelVolumeRevisionEnvelope3dTests
{
    [Test]
    public void SerializeAndDeserialize_InitialRevisionPreservesCoverageAndVoxelProvenance()
    {
        var revision = CreateInitialRevision();

        var json = GeologicalVoxelVolumeRevisionEnvelope3d.Serialize(revision);
        var restored = GeologicalVoxelVolumeRevisionEnvelope3d.Deserialize(json);

        Assert.That(json, Does.Contain(GeologicalVoxelVolumeRevisionEnvelope3d.SchemaId));
        Assert.That(restored.RevisionId, Is.EqualTo(revision.RevisionId));
        Assert.That(restored.DatasetId, Is.EqualTo(revision.DatasetId));
        Assert.That(restored.ParentRevisionId, Is.Null);
        Assert.That(restored.AppliedEvent, Is.Null);
        Assert.That(restored.Coverage, Is.Not.Null);
        Assert.That(restored.Coverage!.MinimumInclusive, Is.EqualTo(new GridCoordinate3i(-1, -1, -1)));
        Assert.That(restored.Coverage.MaximumInclusive, Is.EqualTo(new GridCoordinate3i(1, 1, 1)));
        Assert.That(restored.Provenance.Samples, Is.EqualTo(revision.Provenance.Samples));
        Assert.That(restored.QueryMaterialAt(new Vector3d(0.5d, 0.5d, 0.5d)).Status,
            Is.EqualTo(GeologicalVoxelMaterialQueryStatus3d.Supported));
        Assert.That(restored.QueryMaterialAt(new Vector3d(-0.5d, 0.5d, 0.5d)).Status,
            Is.EqualTo(GeologicalVoxelMaterialQueryStatus3d.KnownEmpty));
    }

    [Test]
    public void SerializeAndDeserialize_CommittedRevisionPreservesParentAndAppliedEvent()
    {
        var initial = CreateInitialRevision();
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(0d, 0d, 0d), 1d);
        volume.SetMaterial(new GridCoordinate3i(0, 0, 0), 7);
        var resultEnvelope = CreateEnvelope(volume.CaptureSnapshot(), "revision.2");
        var resultProvenance = new GeologicalVoxelProvenance3d(resultEnvelope,
        [
            new GeologicalVoxelProvenanceSample3d(
                new GridCoordinate3i(0, 0, 0), "layer.2", 7, "formation.2")
        ]);
        var geologicalEvent = new GeologicalEventRecord(
            "event.1", "deposition", new GeologicalTimeInterval(100d, 90d, 0d, 2d, 1),
            "revision.1", "revision.2", "model.deposition", "1.0",
            "algorithm.voxel-deposition", "1.0", "{\"thickness\":1}", "Deposited one voxel.");
        var candidate = GeologicalVoxelVolumeCandidate3d.Create(
            initial, resultEnvelope, resultProvenance, geologicalEvent);
        var store = new GeologicalVoxelVolumeRevisionStore3d(initial);
        Assert.That(store.TryCommit(candidate, "revision.1", out var committed), Is.True);

        var restored = GeologicalVoxelVolumeRevisionEnvelope3d.Deserialize(
            GeologicalVoxelVolumeRevisionEnvelope3d.Serialize(committed));

        Assert.That(restored.RevisionId, Is.EqualTo("revision.2"));
        Assert.That(restored.ParentRevisionId, Is.EqualTo("revision.1"));
        Assert.That(restored.AppliedEvent, Is.Not.Null);
        Assert.That(restored.AppliedEvent!.EventId, Is.EqualTo("event.1"));
        Assert.That(restored.AppliedEvent.SourceRevisionId, Is.EqualTo("revision.1"));
        Assert.That(restored.AppliedEvent.ResultRevisionId, Is.EqualTo("revision.2"));
        Assert.That(restored.AppliedEvent.Time, Is.EqualTo(geologicalEvent.Time));
        Assert.That(restored.Provenance.Samples[0].LayerId, Is.EqualTo("layer.2"));
    }

    [Test]
    public void Deserialize_RejectsMismatchedEventLineage()
    {
        var initial = CreateInitialRevision();
        var root = JsonNode.Parse(GeologicalVoxelVolumeRevisionEnvelope3d.Serialize(initial))!;
        root["parentRevisionId"] = "revision.missing";
        root["appliedEvent"] = new JsonObject
        {
            ["eventId"] = "event.1",
            ["eventTypeId"] = "deposition",
            ["time"] = new JsonObject
            {
                ["startAgeYearsBeforePresent"] = 100,
                ["endAgeYearsBeforePresent"] = 90,
                ["simulationStartSeconds"] = 0,
                ["simulationEndSeconds"] = 1,
                ["stepIndex"] = 1
            },
            ["sourceRevisionId"] = "revision.other",
            ["resultRevisionId"] = "revision.1",
            ["modelId"] = "model",
            ["modelVersion"] = "1",
            ["algorithmId"] = "algorithm",
            ["algorithmVersion"] = "1",
            ["parametersJson"] = new JsonObject(),
            ["summary"] = "Mismatch"
        };

        Assert.Throws<ArgumentException>(() =>
            GeologicalVoxelVolumeRevisionEnvelope3d.Deserialize(root.ToJsonString()));
    }

    [Test]
    public void Deserialize_RejectsUnknownPropertiesAndProvenanceSampleLimit()
    {
        var revision = CreateInitialRevision();
        var json = GeologicalVoxelVolumeRevisionEnvelope3d.Serialize(revision);
        var unknown = JsonNode.Parse(json)!;
        unknown["unexpected"] = true;

        Assert.Throws<ArgumentException>(() =>
            GeologicalVoxelVolumeRevisionEnvelope3d.Deserialize(unknown.ToJsonString()));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            GeologicalVoxelVolumeRevisionEnvelope3d.Deserialize(json, maximumSampleCount: 0));
    }

    private static GeologicalVoxelVolumeRevision3d CreateInitialRevision()
    {
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(0d, 0d, 0d), 1d);
        volume.SetMaterial(new GridCoordinate3i(0, 0, 0), 7);
        var envelope = CreateEnvelope(volume.CaptureSnapshot(), "revision.1");
        var provenance = new GeologicalVoxelProvenance3d(envelope,
        [
            new GeologicalVoxelProvenanceSample3d(
                new GridCoordinate3i(0, 0, 0), "layer.1", 7, "formation.1")
        ]);
        return new GeologicalVoxelVolumeRevision3d(
            envelope, provenance,
            new GeologicalVoxelCoverage3d(
                new GridCoordinate3i(-1, -1, -1),
                new GridCoordinate3i(1, 1, 1)));
    }

    private static SparseMaterialVoxelVolumeEnvelope3d CreateEnvelope(
        SparseMaterialVoxelVolumeSnapshot3d snapshot,
        string revisionId) =>
        new(snapshot, "region.test", "dataset.test", revisionId,
            "frame.local.east-north-up", "m", "X=east;Y=north;Z=up",
            "model-relative", "up", "materials.test.v1",
            "TrentBest/TheSingularityWorkshop.Physics", "source.revision",
            "model.geology.test", "1.0", "algorithm.geology.test", "1.0",
            "{\"fixture\":true}", "run.geology.test");
}
