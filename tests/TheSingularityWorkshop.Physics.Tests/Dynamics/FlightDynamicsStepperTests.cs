using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Dynamics;

[TestFixture]
public sealed class FlightDynamicsStepperTests
{
    [Test]
    public void Advance_AppliesBodyFixedThrustAndWorldGravity()
    {
        var definition = Model(mass: 1000d, thrust: 20000d);
        var state = Body();

        var result = FlightDynamicsStepper.Advance(
            definition,
            state,
            new FlightDynamicsInput(1d, new Vector3d(0d, -10d, 0d), Vector3d.Zero, 0d),
            0.5d);

        Assert.Multiple(() =>
        {
            Assert.That(result.ThrustForceNewtons, Is.EqualTo(new Vector3d(0d, 0d, 20000d)));
            Assert.That(result.GravityForceNewtons, Is.EqualTo(new Vector3d(0d, -10000d, 0d)));
            Assert.That(result.LinearAccelerationMetersPerSecondSquared, Is.EqualTo(new Vector3d(0d, -10d, 20d)));
            Assert.That(result.State.LinearVelocity, Is.EqualTo(new Vector3d(0d, -5d, 10d)));
            Assert.That(result.State.Pose.Position, Is.EqualTo(new Vector3d(0d, -2.5d, 5d)));
            Assert.That(result.State.StepIndex, Is.EqualTo(1));
        });
    }

    [Test]
    public void Advance_RotatesThrustWithAchievedBodyOrientation()
    {
        var orientation = new Quaterniond(Math.Sqrt(0.5d), 0d, Math.Sqrt(0.5d), 0d);
        var state = Body(orientation: orientation);

        var result = FlightDynamicsStepper.Advance(
            Model(mass: 10d, thrust: 100d),
            state,
            new FlightDynamicsInput(1d, Vector3d.Zero, Vector3d.Zero, 0d),
            0.1d);

        Assert.Multiple(() =>
        {
            Assert.That(result.ThrustForceNewtons.X, Is.EqualTo(100d).Within(1e-10));
            Assert.That(result.ThrustForceNewtons.Z, Is.EqualTo(0d).Within(1e-10));
        });
    }

    [Test]
    public void Advance_DragOpposesRelativeAirflowAndWindCanDriveBody()
    {
        var definition = Model(mass: 10d, thrust: 0d, drag: 1d, area: 2d);
        var state = Body(velocity: new Vector3d(10d, 0d, 0d));
        var stillAir = FlightDynamicsStepper.Advance(
            definition, state,
            new FlightDynamicsInput(0d, Vector3d.Zero, Vector3d.Zero, 1d), 0.1d);
        var tailWind = FlightDynamicsStepper.Advance(
            definition, Body(),
            new FlightDynamicsInput(0d, Vector3d.Zero, new Vector3d(10d, 0d, 0d), 1d), 0.1d);

        Assert.Multiple(() =>
        {
            Assert.That(stillAir.AerodynamicDragForceNewtons.X, Is.LessThan(0d));
            Assert.That(tailWind.AerodynamicDragForceNewtons.X, Is.GreaterThan(0d));
            Assert.That(tailWind.State.LinearVelocity.X, Is.GreaterThan(0d));
        });
    }

    [Test]
    public void Advance_IsDeterministicAndDoesNotMutateInputSnapshot()
    {
        var model = Model();
        var initial = Body(velocity: new Vector3d(3d, 4d, 5d));
        var input = new FlightDynamicsInput(0.4d, new Vector3d(0d, -9.81d, 0d), Vector3d.Zero, 1.2d);
        var first = initial;
        var second = initial;

        for (var i = 0; i < 120; i++)
        {
            first = FlightDynamicsStepper.Advance(model, first, input, 1d / 120d).State;
            second = FlightDynamicsStepper.Advance(model, second, input, 1d / 120d).State;
        }

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.EqualTo(second));
            Assert.That(initial.StepIndex, Is.Zero);
            Assert.That(initial.LinearVelocity, Is.EqualTo(new Vector3d(3d, 4d, 5d)));
        });
    }

    [Test]
    public void Advance_RejectsInvalidInputAndState()
    {
        var model = Model();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() => FlightDynamicsStepper.Advance(model, default, default, 0.01d));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlightDynamicsStepper.Advance(
                model, Body(), new FlightDynamicsInput(1.1d, Vector3d.Zero, Vector3d.Zero, 0d), 0.01d));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlightDynamicsStepper.Advance(
                model, Body(), new FlightDynamicsInput(0d, Vector3d.Zero, Vector3d.Zero, -1d), 0.01d));
            Assert.Throws<ArgumentOutOfRangeException>(() => FlightDynamicsStepper.Advance(
                model, Body(), new FlightDynamicsInput(0d, Vector3d.Zero, Vector3d.Zero, 0d), 0d));
        });
    }

    private static FlightDynamicsDefinition Model(
        double mass = 1000d,
        double thrust = 20000d,
        double drag = 0d,
        double area = 0d) =>
        new(mass, thrust, drag, area, new Vector3d(0d, 0d, 1d));

    private static RigidBodyState Body(
        Vector3d? velocity = null,
        Quaterniond? orientation = null) =>
        new("rawwar:flight-test", new Pose3d(Vector3d.Zero, orientation ?? Quaterniond.Identity),
            velocity ?? Vector3d.Zero, Vector3d.Zero, 0, 0d);
}
