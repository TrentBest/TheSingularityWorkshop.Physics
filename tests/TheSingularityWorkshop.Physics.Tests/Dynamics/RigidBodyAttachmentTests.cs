using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Dynamics;

[TestFixture]
public sealed class RigidBodyAttachmentTests
{
    private static Pose3d Pose(double x, double y, double z) =>
        new(new Vector3d(x, y, z), Quaterniond.Identity);

    private static RigidBodyState Body(Pose3d? pose = null) =>
        new("body:locomotive", pose ?? Pose(2d, 0d, 0d),
            new Vector3d(1d, 0d, 0d), Vector3d.Zero, 4, 0.4d);

    [Test]
    public void Attach_PreservesBodyPoseAsAnchorRelativeOffset()
    {
        var state = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));

        Assert.That(state.IsValid, Is.True);
        Assert.That(state.AnchorLocalPose.Position, Is.EqualTo(new Vector3d(1d, 0d, 0d)));
        Assert.That(state.WorldPose, Is.EqualTo(Pose(2d, 0d, 0d)));
        Assert.That(state.Revision, Is.Zero);
    }

    [Test]
    public void UpdateHeld_ComputesDeterministicWorldPoseAndIncrementsRevision()
    {
        var attached = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));

        var held = RigidBodyAttachment.UpdateHeld(attached, 0, Pose(5d, 0d, 0d), 5, 0.5d);

        Assert.That(held.WorldPose.Position, Is.EqualTo(new Vector3d(6d, 0d, 0d)));
        Assert.That(held.Revision, Is.EqualTo(1));
        Assert.That(held.StepIndex, Is.EqualTo(5));
    }

    [Test]
    public void UpdateHeld_RejectsStaleRevision()
    {
        var attached = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));
        var held = RigidBodyAttachment.UpdateHeld(attached, 0, Pose(2d, 0d, 0d), 5, 0.5d);

        Assert.Throws<InvalidOperationException>(() =>
            RigidBodyAttachment.UpdateHeld(held, 0, Pose(3d, 0d, 0d), 6, 0.6d));
    }

    [Test]
    public void Release_PreservesLastHeldPoseAndUsesSuppliedVelocities()
    {
        var attached = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));
        var held = RigidBodyAttachment.UpdateHeld(attached, 0, Pose(5d, 0d, 0d), 5, 0.5d);
        var linear = new Vector3d(2d, 3d, 0d);
        var angular = new Vector3d(0d, 0d, 0.5d);

        var released = RigidBodyAttachment.Release(held, 1, linear, angular, 6, 0.6d);

        Assert.That(released.BodyId, Is.EqualTo(held.BodyId));
        Assert.That(released.Pose, Is.EqualTo(held.WorldPose));
        Assert.That(released.LinearVelocity, Is.EqualTo(linear));
        Assert.That(released.AngularVelocity, Is.EqualTo(angular));
        Assert.That(released.StepIndex, Is.EqualTo(6));
    }

    [Test]
    public void UpdateHeld_RejectsNonAdvancingStep()
    {
        var attached = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RigidBodyAttachment.UpdateHeld(attached, 0, Pose(2d, 0d, 0d), 4, 0.4d));
    }

    [Test]
    public void Attach_RejectsInvalidAnchorIdentity()
    {
        Assert.Throws<ArgumentException>(() =>
            RigidBodyAttachment.Attach(Body(), " ", Pose(0d, 0d, 0d)));
    }
    [Test]
    public void Attach_AcceptsEvidenceBoundToFreeBodySnapshot()
    {
        var evidence = new RigidBodyInteractionEvidence(
            "evidence:1", "actor:player", "body:locomotive", "anchor:right-hand", 4, -1);

        var attached = RigidBodyAttachment.Attach(
            Body(), "anchor:right-hand", Pose(1d, 0d, 0d), evidence);

        Assert.That(attached.IsValid, Is.True);
        Assert.That(attached.Revision, Is.Zero);
    }

    [Test]
    public void Attach_RejectsEvidenceForDifferentBodyOrStaleBodyStep()
    {
        var wrongBody = new RigidBodyInteractionEvidence(
            "evidence:2", "actor:player", "body:freight-car", "anchor:right-hand", 4, -1);
        var staleStep = new RigidBodyInteractionEvidence(
            "evidence:3", "actor:player", "body:locomotive", "anchor:right-hand", 3, -1);

        Assert.Throws<InvalidOperationException>(() =>
            RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d), wrongBody));
        Assert.Throws<InvalidOperationException>(() =>
            RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d), staleStep));
    }

    [Test]
    public void UpdateHeld_RejectsEvidenceForDifferentAnchorOrRevision()
    {
        var attached = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));
        var wrongAnchor = new RigidBodyInteractionEvidence(
            "evidence:4", "actor:player", "body:locomotive", "anchor:left-hand", 4, 0);
        var staleRevision = new RigidBodyInteractionEvidence(
            "evidence:5", "actor:player", "body:locomotive", "anchor:right-hand", 4, 1);

        Assert.Throws<InvalidOperationException>(() =>
            RigidBodyAttachment.UpdateHeld(attached, 0, wrongAnchor, Pose(2d, 0d, 0d), 5, 0.5d));
        Assert.Throws<InvalidOperationException>(() =>
            RigidBodyAttachment.UpdateHeld(attached, 0, staleRevision, Pose(2d, 0d, 0d), 5, 0.5d));
    }

    [Test]
    public void ReleaseTransition_ReturnsRevisionedTerminalSnapshot()
    {
        var attached = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));
        var evidence = new RigidBodyInteractionEvidence(
            "evidence:terminal-release", "actor:player", "body:locomotive",
            "anchor:right-hand", 4, 0);

        var released = RigidBodyAttachment.ReleaseTransition(
            attached, 0, evidence, new Vector3d(0d, -1d, 0d),
            Vector3d.Zero, 5, 0.5d);

        Assert.That(released.IsValid, Is.True);
        Assert.That(released.Revision, Is.EqualTo(1));
        Assert.That(released.EvidenceId, Is.EqualTo(evidence.EvidenceId));
        Assert.That(released.AnchorId, Is.EqualTo(attached.AnchorId));
        Assert.That(released.Body.Pose, Is.EqualTo(attached.WorldPose));
        Assert.That(released.Body.StepIndex, Is.EqualTo(5));
    }

    [Test]
    public void Release_AcceptsCurrentEvidenceAndRejectsReplayedRevision()
    {
        var attached = RigidBodyAttachment.Attach(Body(), "anchor:right-hand", Pose(1d, 0d, 0d));
        var evidence = new RigidBodyInteractionEvidence(
            "evidence:6", "actor:player", "body:locomotive", "anchor:right-hand", 4, 0);

        var released = RigidBodyAttachment.Release(
            attached, 0, evidence, Vector3d.Zero, Vector3d.Zero, 5, 0.5d);

        Assert.That(released.IsValid, Is.True);
        Assert.Throws<InvalidOperationException>(() =>
            RigidBodyAttachment.Release(attached, 1, evidence, Vector3d.Zero, Vector3d.Zero, 5, 0.5d));
    }

}
