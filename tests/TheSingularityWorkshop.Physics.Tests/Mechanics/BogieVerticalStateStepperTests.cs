using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class BogieVerticalStateStepperTests
{
    private static TrackLocalFrame Frame() => new(
        Vector3d.Zero,
        new Vector3d(1d, 0d, 0d),
        new Vector3d(0d, 0d, 1d),
        new Vector3d(0d, -1d, 0d));

    private static BogieVerticalForceBalance.Result Balance(double acceleration = 2d) =>
        new(1200d, 1000d, 0d, 200d, acceleration);

    private static RigidBodyState Body() => new(
        "bogie:sprung-body",
        new Pose3d(new Vector3d(4d, 5d, 6d), Quaterniond.Identity),
        new Vector3d(1d, 2d, 3d),
        new Vector3d(0.1d, 0.2d, 0.3d),
        12,
        1.25d);

    [Test]
    public void Advance_UsesTrackNormalAndExistingSemiImplicitIntegrator()
    {
        var initial = Body();
        var result = BogieVerticalStateStepper.Advance(initial, Balance(), Frame(), 0.5d);
        var expected = RigidBodyIntegrator.Advance(
            initial, result.WorldAccelerationMetresPerSecondSquared, 0.5d);

        Assert.Multiple(() =>
        {
            Assert.That(result.WorldAccelerationMetresPerSecondSquared,
                Is.EqualTo(new Vector3d(0d, 0d, 2d)));
            Assert.That(result.State.StepIndex, Is.EqualTo(13));
            Assert.That(result.State.ElapsedTime, Is.EqualTo(1.75d).Within(1e-14));
            Assert.That(result.State.LinearVelocity, Is.EqualTo(expected.LinearVelocity));
            Assert.That(result.State.Pose.Position, Is.EqualTo(expected.Pose.Position));
            Assert.That(result.State.AngularVelocity, Is.EqualTo(expected.AngularVelocity));
            Assert.That(result.State.Pose.Orientation, Is.EqualTo(expected.Pose.Orientation));
            Assert.That(result.State.Pose.Orientation, Is.Not.EqualTo(initial.Pose.Orientation));
            Assert.That(initial.StepIndex, Is.EqualTo(12));
            Assert.That(initial.Pose.Position, Is.EqualTo(new Vector3d(4d, 5d, 6d)));
        });
    }

    [Test]
    public void Advance_ZeroAccelerationPreservesLinearMotionButCommitsStep()
    {
        var initial = Body();
        var result = BogieVerticalStateStepper.Advance(initial, Balance(0d), Frame(), 0.25d);

        Assert.Multiple(() =>
        {
            Assert.That(result.State.LinearVelocity, Is.EqualTo(initial.LinearVelocity));
            Assert.That(result.State.Pose.Position,
                Is.EqualTo(new Vector3d(4.25d, 5.5d, 6.75d)));
            Assert.That(result.State.StepIndex, Is.EqualTo(13));
        });
    }

    [Test]
    public void Advance_RejectsInvalidInputs()
    {
        var body = Body();
        var frame = Frame();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                BogieVerticalStateStepper.Advance(default, Balance(), frame, 0.1d));
            Assert.Throws<ArgumentNullException>(() =>
                BogieVerticalStateStepper.Advance(body, null!, frame, 0.1d));
            Assert.Throws<ArgumentNullException>(() =>
                BogieVerticalStateStepper.Advance(body, Balance(), null!, 0.1d));
            Assert.Throws<ArgumentException>(() =>
                BogieVerticalStateStepper.Advance(body, Balance(),
                    new TrackLocalFrame(Vector3d.Zero, Vector3d.Zero, Vector3d.Zero, Vector3d.Zero), 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieVerticalStateStepper.Advance(body, Balance(), frame, 0d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieVerticalStateStepper.Advance(body, Balance(), frame, double.NaN));
            Assert.Throws<ArithmeticException>(() =>
                BogieVerticalStateStepper.Advance(body, Balance(double.NaN), frame, 0.1d));
        });
    }
}
