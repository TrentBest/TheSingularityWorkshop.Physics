using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class BogieCornerSuspensionDynamicsPipelineTests
{
    private static TrackLocalFrame Frame() => new(
        Vector3d.Zero, new Vector3d(1d, 0d, 0d),
        new Vector3d(0d, 0d, 1d), new Vector3d(0d, -1d, 0d));

    private static RigidBodyState Body(string id, Vector3d position) =>
        new(id, new Pose3d(position, Quaterniond.Identity),
            Vector3d.Zero, Vector3d.Zero, 12, 1.2d);

    private static BogieCornerSuspensionKinematicSampler.CornerAttachment[] Attachments()
    {
        var sprung = Body("bogie:body", new Vector3d(0d, 0d, 0.9d));
        var leading = Body("wheelset:leading", Vector3d.Zero);
        var trailing = Body("wheelset:trailing", Vector3d.Zero);
        return Enum.GetValues<BogieCornerSuspensionLoadSet.Corner>().Select(corner =>
        {
            var wheelset = corner is BogieCornerSuspensionLoadSet.Corner.LeadingLeft or
                BogieCornerSuspensionLoadSet.Corner.LeadingRight ? leading : trailing;
            return new BogieCornerSuspensionKinematicSampler.CornerAttachment(
                corner,
                new VerticalSuspensionSpringDamper.Definition(corner.ToString(), 100d, 20000d, 500d, 0d, 0.25d),
                sprung, wheelset, Vector3d.Zero, Vector3d.Zero, 1d);
        }).ToArray();
    }

    [Test]
    public void Evaluate_ComposesLoadsForceBalanceAndOneSprungBodyStep()
    {
        var result = BogieCornerSuspensionDynamicsPipeline.Evaluate(
            Attachments(), Frame(),
            new BogieVerticalForceBalance.Input(1000d, 9.81d, 0d), 0.1d);

        Assert.Multiple(() =>
        {
            Assert.That(result.Suspension.StepIndex, Is.EqualTo(12));
            Assert.That(result.Suspension.SuspensionLoads.TotalBogieSupportNewtons,
                Is.EqualTo(8400d).Within(1e-9));
            Assert.That(result.ForceBalance.WeightForceNewtons, Is.EqualTo(9810d));
            Assert.That(result.ForceBalance.NetVerticalForceNewtons, Is.EqualTo(-1410d).Within(1e-9));
            Assert.That(result.ForceBalance.VerticalAccelerationMetresPerSecondSquared,
                Is.EqualTo(-1.41d).Within(1e-12));
            Assert.That(result.StateStep.WorldAccelerationMetresPerSecondSquared.X, Is.Zero);
            Assert.That(result.StateStep.WorldAccelerationMetresPerSecondSquared.Y, Is.Zero);
            Assert.That(result.StateStep.WorldAccelerationMetresPerSecondSquared.Z,
                Is.EqualTo(-1.41d).Within(1e-12));
            Assert.That(result.StateStep.State.StepIndex, Is.EqualTo(13));
            Assert.That(result.StateStep.State.ElapsedTime, Is.EqualTo(1.3d).Within(1e-12));
            Assert.That(result.StateStep.State.LinearVelocity.Z, Is.EqualTo(-0.141d).Within(1e-12));
            Assert.That(result.StateStep.State.Pose.Position.Z, Is.EqualTo(0.8859d).Within(1e-12));
            Assert.That(result.Suspension.Kinematics.StepIndex, Is.EqualTo(12));
        });
    }

    [Test]
    public void Evaluate_RejectsInvalidCornerTopologyAndTimestep()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionDynamicsPipeline.Evaluate(
                    Attachments().Take(3), Frame(),
                    new BogieVerticalForceBalance.Input(1000d, 9.81d, 0d), 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieCornerSuspensionDynamicsPipeline.Evaluate(
                    Attachments(), Frame(),
                    new BogieVerticalForceBalance.Input(1000d, 9.81d, 0d), 0d));
        });
    }
}
