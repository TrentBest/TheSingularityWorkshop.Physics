using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Dynamics;

[TestFixture]
public sealed class LinearImpulseApplierTests
{
    [Test]
    public void Apply_UsesImpulseMomentumRelationAndPreservesNonVelocityState()
    {
        var pose = new Pose3d(new Vector3d(3d, 4d, 5d), Quaterniond.Identity);
        var initial = new RigidBodyState(
            "instrument-01", pose,
            new Vector3d(1d, -2d, 0.5d),
            new Vector3d(0.1d, 0.2d, 0.3d),
            7, 1.25d);

        var result = LinearImpulseApplier.Apply(
            initial, 2d, new Vector3d(4d, 0d, -2d));

        Assert.Multiple(() =>
        {
            Assert.That(result.BodyId, Is.EqualTo(initial.BodyId));
            Assert.That(result.Pose, Is.EqualTo(initial.Pose));
            Assert.That(result.AngularVelocity, Is.EqualTo(initial.AngularVelocity));
            Assert.That(result.StepIndex, Is.EqualTo(initial.StepIndex));
            Assert.That(result.ElapsedTime, Is.EqualTo(initial.ElapsedTime));
            Assert.That(result.LinearVelocity, Is.EqualTo(new Vector3d(3d, -2d, -0.5d)));
            Assert.That((result.LinearVelocity - initial.LinearVelocity) * 2d,
                Is.EqualTo(new Vector3d(4d, 0d, -2d)));
        });
    }

    [Test]
    public void Apply_ZeroImpulsePreservesLinearVelocity()
    {
        var initial = new RigidBodyState(
            "instrument-02",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            new Vector3d(1d, 2d, 3d),
            Vector3d.Zero,
            0, 0d);

        var result = LinearImpulseApplier.Apply(initial, 1d, Vector3d.Zero);

        Assert.That(result, Is.EqualTo(initial));
    }

    [Test]
    public void Apply_RejectsInvalidBodyAndMass()
    {
        var valid = new RigidBodyState(
            "instrument-03",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            Vector3d.Zero,
            Vector3d.Zero,
            0, 0d);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                LinearImpulseApplier.Apply(default, 1d, Vector3d.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LinearImpulseApplier.Apply(valid, 0d, Vector3d.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                LinearImpulseApplier.Apply(valid, double.NaN, Vector3d.Zero));
        });
    }
}
