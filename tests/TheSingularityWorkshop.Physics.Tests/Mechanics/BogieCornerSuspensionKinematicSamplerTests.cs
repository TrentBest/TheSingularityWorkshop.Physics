using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class BogieCornerSuspensionKinematicSamplerTests
{
    private static TrackLocalFrame Frame() => new(
        Vector3d.Zero,
        new Vector3d(1d, 0d, 0d),
        new Vector3d(0d, 0d, 1d),
        new Vector3d(0d, -1d, 0d));

    private static RigidBodyState Body(
        string id,
        Vector3d position,
        Vector3d? linearVelocity = null,
        Vector3d? angularVelocity = null,
        long step = 7,
        double time = 0.7d) =>
        new(id, new Pose3d(position, Quaterniond.Identity),
            linearVelocity ?? Vector3d.Zero,
            angularVelocity ?? Vector3d.Zero,
            step, time);

    private static VerticalSuspensionSpringDamper.Definition Definition(string id) =>
        new(id, 100d, 20000d, 500d, 0d, 0.25d);

    private static BogieCornerSuspensionKinematicSampler.CornerAttachment[] Attachments(
        RigidBodyState sprung,
        RigidBodyState leading,
        RigidBodyState trailing,
        Vector3d? sprungLocal = null)
    {
        var corners = Enum.GetValues<BogieCornerSuspensionLoadSet.Corner>();
        return corners.Select(corner =>
        {
            var unsprung = corner is BogieCornerSuspensionLoadSet.Corner.LeadingLeft or
                BogieCornerSuspensionLoadSet.Corner.LeadingRight ? leading : trailing;
            return new BogieCornerSuspensionKinematicSampler.CornerAttachment(
                corner,
                Definition(corner.ToString()),
                sprung,
                unsprung,
                sprungLocal ?? Vector3d.Zero,
                Vector3d.Zero,
                1d);
        }).ToArray();
    }

    [Test]
    public void Sample_ReturnsFourOrderedCompressionSamplesAtOneLogicalInstant()
    {
        var sprung = Body("bogie:body", new Vector3d(0d, 0d, 0.9d));
        var leading = Body("wheelset:leading", Vector3d.Zero);
        var trailing = Body("wheelset:trailing", Vector3d.Zero);

        var result = BogieCornerSuspensionKinematicSampler.Sample(
            Attachments(sprung, leading, trailing), Frame());

        Assert.Multiple(() =>
        {
            Assert.That(result.StepIndex, Is.EqualTo(7));
            Assert.That(result.ElapsedTimeSeconds, Is.EqualTo(0.7d));
            Assert.That(result.CornerSamples, Has.Count.EqualTo(4));
            Assert.That(result.CornerSamples.Select(x => x.Position),
                Is.EqualTo(Enum.GetValues<BogieCornerSuspensionLoadSet.Corner>()));
            Assert.That(result.CornerSamples.Select(x => x.CompressionMetres),
                Is.All.EqualTo(0.1d).Within(1e-12));
            Assert.That(result.CornerSamples.Select(x => x.CompressionVelocityMetresPerSecond),
                Is.All.EqualTo(0d));
        });

        var forceSet = BogieCornerSuspensionLoadSet.Evaluate(result.CornerSamples);
        Assert.That(forceSet.TotalBogieSupportNewtons,
            Is.EqualTo(4d * (100d + 20000d * 0.1d)).Within(1e-9));
    }

    [Test]
    public void Sample_UsesRelativeLinearVelocityWithCompressionPositiveOnApproach()
    {
        var sprung = Body("bogie:body", new Vector3d(0d, 0d, 1d),
            linearVelocity: new Vector3d(0d, 0d, -0.2d));
        var leading = Body("wheelset:leading", Vector3d.Zero);
        var trailing = Body("wheelset:trailing", Vector3d.Zero);

        var result = BogieCornerSuspensionKinematicSampler.Sample(
            Attachments(sprung, leading, trailing), Frame());

        Assert.That(result.CornerSamples.Select(x => x.CompressionVelocityMetresPerSecond),
            Is.All.EqualTo(0.2d).Within(1e-12));
    }

    [Test]
    public void Sample_IncludesAngularVelocityAtBodyLocalAttachmentPoint()
    {
        var sprung = Body("bogie:body", new Vector3d(0d, 0d, 1d),
            angularVelocity: new Vector3d(0d, -2d, 0d));
        var leading = Body("wheelset:leading", Vector3d.Zero);
        var trailing = Body("wheelset:trailing", Vector3d.Zero);

        var result = BogieCornerSuspensionKinematicSampler.Sample(
            Attachments(sprung, leading, trailing, new Vector3d(0.5d, 0d, 0d)), Frame());

        Assert.That(result.CornerSamples.Select(x => x.CompressionVelocityMetresPerSecond),
            Is.All.EqualTo(-1d).Within(1e-12));
    }

    [Test]
    public void Sample_RejectsMissingDuplicateInvalidAndUnsynchronizedCorners()
    {
        var sprung = Body("bogie:body", new Vector3d(0d, 0d, 1d));
        var leading = Body("wheelset:leading", Vector3d.Zero);
        var trailing = Body("wheelset:trailing", Vector3d.Zero);
        var all = Attachments(sprung, leading, trailing);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(all.Take(3), Frame()));
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(
                    all.Take(3).Append(all[0]), Frame()));
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(
                    all.Select((item, index) => index == 0
                        ? item with { UnsprungWheelsetBody = Body("wheelset:leading", Vector3d.Zero, step: 8) }
                        : item), Frame()));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(
                    all.Select((item, index) => index == 0
                        ? item with { UncompressedSeparationMetres = 0d }
                        : item), Frame()));
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(all,
                    new TrackLocalFrame(Vector3d.Zero, Vector3d.Zero, Vector3d.Zero, Vector3d.Zero)));
        });
    }

    [Test]
    public void Sample_ReportsDerivedVectorOverflowAsArithmeticException()
    {
        var sprung = Body("bogie:body", new Vector3d(double.MaxValue, 0d, 0d));
        var leading = Body("wheelset:leading", Vector3d.Zero);
        var trailing = Body("wheelset:trailing", Vector3d.Zero);
        var attachments = Attachments(sprung, leading, trailing,
            new Vector3d(double.MaxValue, 0d, 0d));

        Assert.Throws<ArithmeticException>(() =>
            BogieCornerSuspensionKinematicSampler.Sample(attachments, Frame()));
    }

    [Test]
    public void Sample_RejectsMismatchedWheelsetTopologyAndBodyIdentity()
    {
        var sprung = Body("bogie:body", new Vector3d(0d, 0d, 1d));
        var leading = Body("wheelset:leading", Vector3d.Zero);
        var trailing = Body("wheelset:trailing", Vector3d.Zero);
        var all = Attachments(sprung, leading, trailing);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(
                    all.Select((item, index) => index == 3
                        ? item with { UnsprungWheelsetBody = leading }
                        : item), Frame()));
            Assert.Throws<ArgumentException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(
                    all.Select((item, index) => index == 2
                        ? item with { SprungBody = Body("bogie:other", new Vector3d(0d, 0d, 1d)) }
                        : item), Frame()));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieCornerSuspensionKinematicSampler.Sample(
                    all.Select((item, index) => index == 0
                        ? item with { UncompressedSeparationMetres = double.NaN }
                        : item), Frame()));
        });
    }
}
