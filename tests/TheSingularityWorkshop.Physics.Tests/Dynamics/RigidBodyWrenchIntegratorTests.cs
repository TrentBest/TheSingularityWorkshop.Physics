using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Dynamics;

[TestFixture]
public sealed class RigidBodyWrenchIntegratorTests
{
    [Test]
    public void Advance_TorqueProducesAngularAccelerationAndOrientationChange()
    {
        var initial = Body();
        var next = RigidBodyWrenchIntegrator.Advance(
            initial, 10d, new DiagonalInertia(2d, 4d, 8d),
            Vector3d.Zero, new Vector3d(4d, 0d, 0d), 0.5d);

        Assert.Multiple(() =>
        {
            Assert.That(next.AngularVelocity.X, Is.EqualTo(1d).Within(1e-12));
            Assert.That(next.AngularVelocity.Y, Is.Zero.Within(1e-12));
            Assert.That(next.Pose.Orientation.X, Is.Not.EqualTo(0d));
            Assert.That(next.StepIndex, Is.EqualTo(1));
        });
    }

    [Test]
    public void Advance_UsesBodyPrincipalInertiaForEachTorqueAxis()
    {
        var next = RigidBodyWrenchIntegrator.Advance(
            Body(), 10d, new DiagonalInertia(2d, 4d, 8d),
            Vector3d.Zero, new Vector3d(4d, 8d, 16d), 0.25d);

        Assert.That(next.AngularVelocity, Is.EqualTo(new Vector3d(0.5d, 0.5d, 0.5d)));
    }

    [Test]
    public void Advance_ConservesTorqueFreeAngularMomentumForPrincipalAxisSpin()
    {
        var initial = new RigidBodyState(
            "physics:spin", new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            Vector3d.Zero, new Vector3d(0d, 2d, 0d), 0, 0d);
        var next = RigidBodyWrenchIntegrator.Advance(
            initial, 10d, new DiagonalInertia(2d, 4d, 8d),
            Vector3d.Zero, Vector3d.Zero, 0.1d);

        Assert.That(next.AngularVelocity, Is.EqualTo(initial.AngularVelocity));
    }

    [Test]
    public void Advance_RejectsInvalidMassAndTimestep()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => RigidBodyWrenchIntegrator.Advance(
                Body(), 0d, new DiagonalInertia(1d, 1d, 1d), Vector3d.Zero, Vector3d.Zero, 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => RigidBodyWrenchIntegrator.Advance(
                Body(), 1d, new DiagonalInertia(1d, 1d, 1d), Vector3d.Zero, Vector3d.Zero, 0d));
        });
    }

    private static RigidBodyState Body() =>
        new("physics:wrench-test", new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            Vector3d.Zero, Vector3d.Zero, 0, 0d);
}
