using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class BogieCornerSuspensionPipelineTests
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
    public void Evaluate_ComposesSynchronizedKinematicsAndFourCornerLoads()
    {
        var result = BogieCornerSuspensionPipeline.Evaluate(Attachments(), Frame());
        Assert.Multiple(() =>
        {
            Assert.That(result.StepIndex, Is.EqualTo(12));
            Assert.That(result.ElapsedTimeSeconds, Is.EqualTo(1.2d));
            Assert.That(result.TrackFrame, Is.EqualTo(result.Kinematics.TrackFrame));
            Assert.That(result.Kinematics.CornerSamples, Has.Count.EqualTo(4));
            Assert.That(result.SuspensionLoads.TotalBogieSupportNewtons,
                Is.EqualTo(4d * (100d + 20000d * 0.1d)).Within(1e-9));
            Assert.That(result.SuspensionLoads.UnloadedCornerCount, Is.Zero);
        });
    }

    [Test]
    public void Evaluate_PropagatesKinematicValidationFailures()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionPipeline.Evaluate(Attachments().Take(3), Frame()));
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionPipeline.Evaluate(Attachments(),
                    new TrackLocalFrame(Vector3d.Zero, Vector3d.Zero, Vector3d.Zero, Vector3d.Zero)));
        });
    }
}
