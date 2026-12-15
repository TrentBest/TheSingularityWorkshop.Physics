using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Dynamics;

[TestFixture]
public sealed class SymmetricInertiaTensorTests
{
    [Test]
    public void MultiplyAndSolve_HandleOffDiagonalProductsOfInertia()
    {
        var inertia = new SymmetricInertiaTensor(
            4d, 3d, 2d,
            1d, 0d, 0d);
        var angularVelocity = new Vector3d(1d, 2d, 3d);

        var momentum = inertia.Multiply(angularVelocity);
        var recovered = inertia.Solve(momentum);

        Assert.Multiple(() =>
        {
            Assert.That(momentum, Is.EqualTo(new Vector3d(6d, 7d, 6d)));
            Assert.That(recovered.X, Is.EqualTo(angularVelocity.X).Within(1e-12));
            Assert.That(recovered.Y, Is.EqualTo(angularVelocity.Y).Within(1e-12));
            Assert.That(recovered.Z, Is.EqualTo(angularVelocity.Z).Within(1e-12));
        });
    }

    [TestCase(1d, 1d, 1d, 2d, 0d, 0d)]
    [TestCase(1d, 1d, 1d, 0d, 0d, 2d)]
    [TestCase(0d, 1d, 1d, 0d, 0d, 0d)]
    public void Constructor_RejectsNonPositiveDefiniteTensor(
        double ixx, double iyy, double izz,
        double ixy, double ixz, double iyz)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new SymmetricInertiaTensor(ixx, iyy, izz, ixy, ixz, iyz));
    }

    [Test]
    public void WrenchIntegrator_UsesOffDiagonalTensorForAngularAcceleration()
    {
        var state = new RigidBodyState(
            "full-inertia-test",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            Vector3d.Zero,
            Vector3d.Zero,
            0,
            0d);

        var next = RigidBodyWrenchIntegrator.Advance(
            state,
            2d,
            new SymmetricInertiaTensor(4d, 3d, 2d, 1d, 0d, 0d),
            Vector3d.Zero,
            new Vector3d(1d, 0d, 0d),
            0.5d);

        Assert.Multiple(() =>
        {
            Assert.That(next.AngularVelocity.X, Is.EqualTo(3d / 22d).Within(1e-12));
            Assert.That(next.AngularVelocity.Y, Is.EqualTo(-1d / 22d).Within(1e-12));
            Assert.That(next.AngularVelocity.Z, Is.EqualTo(0d).Within(1e-12));
            Assert.That(next.StepIndex, Is.EqualTo(1));
            Assert.That(next.ElapsedTime, Is.EqualTo(0.5d));
        });
    }
}
