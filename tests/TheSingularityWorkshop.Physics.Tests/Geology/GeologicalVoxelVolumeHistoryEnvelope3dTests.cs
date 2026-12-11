using System.Text.Json.Nodes;
using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class GeologicalVoxelVolumeHistoryEnvelope3dTests
{
    [Test]
    public void SerializeAndDeserialize_PreservesContiguousRootToHeadHistory()
    {
        var root = CreateRevision("revision.1", "layer.1", "formation.1", 7);
        var child = CreateChild(root, "revision.2", "event.1", "layer.2", "formation.2", 8);
        var grandchild = CreateChild(child, "revision.3", "event.2", "layer.3", "formation.3", 9);

        var restored = GeologicalVoxelVolumeHistoryEnvelope3d.Deserialize(
            GeologicalVoxelVolumeHistoryEnvelope3d.Serialize([root, child, grandchild]));

        Assert.That(restored.Select(item => item.RevisionId),
            Is.EqualTo(new[] { "revision.1", "revision.2", "revision.3" }));
        Assert.That(restored[1].ParentRevisionId, Is.EqualTo(root.RevisionId));
        Assert.That(restored[2].AppliedEvent!.SourceRevisionId, Is.EqualTo(child.RevisionId));
        Assert.That(restored[2].Provenance.Samples[0].MaterialId, Is.EqualTo(9));
    }

    [Test]
    public void Serialize_RejectsBrokenParentChainAndDuplicateRevisionIds()
    {
        var root = CreateRevision("revision.1", "layer.1", "formation.1", 7);
        var child = CreateChild(root, "revision.2", "event.1", "layer.2", "formation.2", 8);
        var unrelated = CreateRevision("revision.3", "layer.3", "formation.3", 9);

        Assert.Throws<ArgumentException>(() =>
            GeologicalVoxelVolumeHistoryEnvelope3d.Serialize([root, unrelated]));
        Assert.Throws<ArgumentException>(() =>
            GeologicalVoxelVolumeHistoryEnvelope3d.Serialize([root, child, child]));
    }

    [Test]
    public void Deserialize_RejectsBrokenChainAndRevisionLimit()
    {
        var root = CreateRevision("revision.1", "layer.1", "formation.1", 7);
        var child = CreateChild(root, "revision.2", "event.1", "layer.2", "formation.2", 8);
        var json = GeologicalVoxelVolumeHistoryEnvelope3d.Serialize([root, child]);
        var broken = JsonNode.Parse(json)!;
        broken["revisions"]![1]!["parentRevisionId"] = "revision.missing";

        Assert.Throws<ArgumentException>(() =>
            GeologicalVoxelVolumeHistoryEnvelope3d.Deserialize(broken.ToJsonString()));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            GeologicalVoxelVolumeHistoryEnvelope3d.Deserialize(json, maximumRevisionCount: 1));
    }

    private static GeologicalVoxelVolumeRevision3d CreateRevision(
        string revisionId, string layerId, string formationId, int materialId)
    {
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(0, 0, 0), 1);
        volume.SetMaterial(new GridCoordinate3i(0, 0, 0), materialId);
        var envelope = CreateEnvelope(volume.CaptureSnapshot(), revisionId);
        var provenance = new GeologicalVoxelProvenance3d(envelope,
        [
            new GeologicalVoxelProvenanceSample3d(
                new GridCoordinate3i(0, 0, 0), layerId, materialId, formationId)
        ]);
        return new GeologicalVoxelVolumeRevision3d(envelope, provenance,
            new GeologicalVoxelCoverage3d(new GridCoordinate3i(-1, -1, -1), new GridCoordinate3i(1, 1, 1)));
    }

    private static GeologicalVoxelVolumeRevision3d CreateChild(
        GeologicalVoxelVolumeRevision3d parent, string revisionId, string eventId,
        string layerId, string formationId, int materialId)
    {
        var volume = new SparseMaterialVoxelVolume3d(new Vector3d(0, 0, 0), 1);
        volume.SetMaterial(new GridCoordinate3i(0, 0, 0), materialId);
        var envelope = CreateEnvelope(volume.CaptureSnapshot(), revisionId);
        var provenance = new GeologicalVoxelProvenance3d(envelope,
        [
            new GeologicalVoxelProvenanceSample3d(
                new GridCoordinate3i(0, 0, 0), layerId, materialId, formationId)
        ]);
        var geologicalEvent = new GeologicalEventRecord(
            eventId, "deposition", new GeologicalTimeInterval(100, 90, 0, 1, 1),
            parent.RevisionId, revisionId, "model.deposition", "1.0",
            "algorithm.voxel-deposition", "1.0", "{\"thickness\":1}", "Deposited one voxel.");
        var candidate = GeologicalVoxelVolumeCandidate3d.Create(
            parent, envelope, provenance, geologicalEvent);
        var store = new GeologicalVoxelVolumeRevisionStore3d(parent);
        Assert.That(store.TryCommit(candidate, parent.RevisionId, out var committed), Is.True);
        return committed;
    }

    private static SparseMaterialVoxelVolumeEnvelope3d CreateEnvelope(
        SparseMaterialVoxelVolumeSnapshot3d snapshot, string revisionId) =>
        new(snapshot, "region.test", "dataset.test", revisionId,
            "frame.local.east-north-up", "m", "X=east;Y=north;Z=up",
            "model-relative", "up", "materials.test.v1",
            "TrentBest/TheSingularityWorkshop.Physics", "source.revision",
            "model.geology.test", "1.0", "algorithm.geology.test", "1.0",
            "{\"fixture\":true}", "run.geology.test");
}
