using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Dynamics;

[TestFixture]
public sealed class FlightDynamicsWrenchStepperTests
{
    [Test]
    public void Advance_AppliesControlTorqueAndPreservesForceAudit()
    {
        var definition = new FlightDynamicsDefinition(
            1000d, 20000d, 0d, 0d, new Vector3d(0d, 0d, 1d));
        var state = new RigidBodyState(
            "rawwar:rotational-flight-test",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            Vector3d.Zero,
            Vector3d.Zero,
            0,
            0d);

        var result = FlightDynamicsWrenchStepper.Advance(
            definition,
            state,
            new FlightDynamicsInput(1d, new Vector3d(0d, -10d, 0d), Vector3d.Zero, 0d),
            new DiagonalInertia(100d, 200d, 300d),
            new Vector3d(0d, 0d, 60d),
            0.5d);

        Assert.Multiple(() =>
        {
            Assert.That(result.ThrustForceNewtons, Is.EqualTo(new Vector3d(0d, 0d, 20000d)));
            Assert.That(result.GravityForceNewtons, Is.EqualTo(new Vector3d(0d, -10000d, 0d)));
            Assert.That(result.NetForceNewtons, Is.EqualTo(new Vector3d(0d, -10000d, 20000d)));
            Assert.That(result.ControlTorqueBodyNewtonMeters, Is.EqualTo(new Vector3d(0d, 0d, 60d)));
            Assert.That(result.State.LinearVelocity, Is.EqualTo(new Vector3d(0d, -5d, 10d)));
            Assert.That(result.State.AngularVelocity.Z, Is.EqualTo(0.1d).Within(1e-12));
            Assert.That(result.State.StepIndex, Is.EqualTo(1));
            Assert.That(result.AngularVelocityWorldRadiansPerSecond, Is.EqualTo(result.State.AngularVelocity));
        });
    }

    [Test]
    public void Advance_ZeroTorquePreservesAngularVelocity()
    {
        var definition = new FlightDynamicsDefinition(
            10d, 0d, 0d, 0d, new Vector3d(0d, 0d, 1d));
        var initialAngularVelocity = new Vector3d(0.2d, 0d, 0d);
        var state = new RigidBodyState(
            "rawwar:zero-torque-test",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            Vector3d.Zero,
            initialAngularVelocity,
            0,
            0d);

        var result = FlightDynamicsWrenchStepper.Advance(
            definition, state,
            new FlightDynamicsInput(0d, Vector3d.Zero, Vector3d.Zero, 0d),
            new DiagonalInertia(1d, 2d, 3d),
            Vector3d.Zero, 0.1d);

        Assert.That(result.State.AngularVelocity, Is.EqualTo(initialAngularVelocity));
    }
}
