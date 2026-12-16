using NUnit.Framework;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;
using TheSingularityWorkshop.Physics.World;

namespace TheSingularityWorkshop.Physics.Tests.World;

[TestFixture]
public sealed class DeterministicCpuWorldStepperTests
{
    [Test]
    public void Step_OneBodyGravity_UsesSemiImplicitReferenceIntegration()
    {
        var result = DeterministicCpuWorldStepper.Step(
            new CpuWorldConfiguration("gravity-v1", 0.1d),
            [Body("falling", Vector3d.Zero, Vector3d.Zero, mass: 1d, radius: 0.1d,
                acceleration: new Vector3d(0d, -9.81d, 0d))]);

        Assert.Multiple(() =>
        {
            Assert.That(result.ModelId, Is.EqualTo("gravity-v1"));
            Assert.That(result.StepIndex, Is.EqualTo(1));
            Assert.That(result.ElapsedTimeSeconds, Is.EqualTo(0.1d).Within(1e-12));
            Assert.That(result.Bodies, Has.Count.EqualTo(1));
            Assert.That(result.Bodies[0].LinearVelocity.Y, Is.EqualTo(-0.981d).Within(1e-12));
            Assert.That(result.Bodies[0].Pose.Position.Y, Is.EqualTo(-0.0981d).Within(1e-12));
            Assert.That(result.Contacts, Is.Empty);
            Assert.That(result.Limitations, Does.Contain(CpuWorldStepLimitation.DiscreteEndpointNarrowphase));
        });
    }

    [Test]
    public void Step_FreeAngularVelocity_IntegratesWorldOrientationWithoutContactTorque()
    {
        var definition = Definition("spinning", 2d, 0.25d, Vector3d.Zero);
        var initial = new RigidBodyState(
            "spinning",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            Vector3d.Zero,
            new Vector3d(0d, 0d, Math.PI / 2d),
            0,
            0d);

        var result = DeterministicCpuWorldStepper.Step(
            new CpuWorldConfiguration("free-spin-v1", 1d),
            [new CpuWorldBody(definition, initial)]);

        var rotatedXAxis = result.Bodies[0].Pose.Orientation.Rotate(new Vector3d(1d, 0d, 0d));
        Assert.Multiple(() =>
        {
            Assert.That(rotatedXAxis.X, Is.EqualTo(0d).Within(1e-12));
            Assert.That(rotatedXAxis.Y, Is.EqualTo(1d).Within(1e-12));
            Assert.That(rotatedXAxis.Z, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Bodies[0].AngularVelocity.Z, Is.EqualTo(Math.PI / 2d).Within(1e-12));
            Assert.That(result.Contacts, Is.Empty);
        });
    }

    [Test]
    public void Step_EqualMassSphereImpact_ResolvesNormalVelocityAndReportsFinalGeometry()
    {
        var result = DeterministicCpuWorldStepper.Step(
            new CpuWorldConfiguration("two-sphere-impact-v1", 0.5d, restitution: 0d),
            [
                Body("a", new Vector3d(-1d, 0d, 0d), new Vector3d(1d, 0d, 0d)),
                Body("b", new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 0d, 0d))
            ]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Bodies[0].BodyId, Is.EqualTo("a"));
            Assert.That(result.Bodies[1].BodyId, Is.EqualTo("b"));
            Assert.That(result.Bodies[0].LinearVelocity.X, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Bodies[1].LinearVelocity.X, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Contacts, Has.Count.EqualTo(1));
            Assert.That(result.Contacts[0].SignedSeparation, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Contacts[0].NormalImpulseNewtonSeconds, Is.EqualTo(1d).Within(1e-12));
            Assert.That(result.Contacts[0].NormalForceNewtons, Is.Null);
            Assert.That(result.Diagnostics.BroadphaseCandidateCount, Is.EqualTo(1));
            Assert.That(result.Diagnostics.EndpointContactCount, Is.EqualTo(1));
            Assert.That(result.Diagnostics.ResolvedContactCount, Is.EqualTo(1));
            Assert.That(result.Diagnostics.MomentumResidualKilogramMetresPerSecond.Magnitude, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Diagnostics.KineticEnergyBeforeJoules, Is.EqualTo(1d).Within(1e-12));
            Assert.That(result.Diagnostics.KineticEnergyAfterJoules, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Diagnostics.KineticEnergyChangeJoules, Is.EqualTo(-1d).Within(1e-12));
        });
    }

    [Test]
    public void Step_UnequalMassImpact_PreservesLinearMomentumAndReportsDissipation()
    {
        var result = DeterministicCpuWorldStepper.Step(
            new CpuWorldConfiguration("unequal-mass-impact-v1", 0.5d, restitution: 0d),
            [
                Body("a", new Vector3d(-1d, 0d, 0d), new Vector3d(2d, 0d, 0d), mass: 1d, radius: 0.25d),
                Body("b", new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 0d, 0d), mass: 3d, radius: 0.25d)
            ]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Bodies[0].LinearVelocity.X, Is.EqualTo(-0.25d).Within(1e-12));
            Assert.That(result.Bodies[1].LinearVelocity.X, Is.EqualTo(-0.25d).Within(1e-12));
            Assert.That(result.Diagnostics.MomentumResidualKilogramMetresPerSecond.Magnitude, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Diagnostics.KineticEnergyBeforeJoules, Is.EqualTo(3.5d).Within(1e-12));
            Assert.That(result.Diagnostics.KineticEnergyAfterJoules, Is.EqualTo(0.125d).Within(1e-12));
        });
    }

    [Test]
    public void Step_PenetratingPair_RecomputesContactAfterPositionCorrection()
    {
        var result = DeterministicCpuWorldStepper.Step(
            new CpuWorldConfiguration("penetration-v1", 0.2d, penetrationSlopMetres: 0d,
                correctionFraction: 0.8d, maximumCorrectionMetres: 1d),
            [
                Body("a", new Vector3d(-0.6d, 0d, 0d), new Vector3d(1d, 0d, 0d)),
                Body("b", new Vector3d(0.6d, 0d, 0d), new Vector3d(-1d, 0d, 0d))
            ]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Contacts, Has.Count.EqualTo(1));
            Assert.That(result.Contacts[0].SignedSeparation, Is.EqualTo(-0.04d).Within(1e-12));
            Assert.That(result.Bodies[0].Pose.Position.X, Is.EqualTo(-0.48d).Within(1e-12));
            Assert.That(result.Bodies[1].Pose.Position.X, Is.EqualTo(0.48d).Within(1e-12));
            Assert.That(result.Contacts[0].RelativeVelocity.X, Is.EqualTo(0d).Within(1e-12));
        });
    }

    [Test]
    public void Step_PermutedInputEnumeration_ProducesIdenticalOrderedResults()
    {
        var configuration = new CpuWorldConfiguration("repeat-v1", 0.01d);
        var a = Body("a", new Vector3d(-2d, 0d, 0d), Vector3d.Zero);
        var b = Body("b", new Vector3d(2d, 0d, 0d), Vector3d.Zero);
        var c = Body("c", new Vector3d(0d, 4d, 0d), Vector3d.Zero);

        var first = DeterministicCpuWorldStepper.Step(configuration, [a, b, c]);
        var second = DeterministicCpuWorldStepper.Step(configuration, [c, a, b]);

        Assert.Multiple(() =>
        {
            Assert.That(second.Bodies, Is.EqualTo(first.Bodies));
            Assert.That(second.Contacts, Is.EqualTo(first.Contacts));
            Assert.That(second.StepIndex, Is.EqualTo(first.StepIndex));
            Assert.That(second.ElapsedTimeSeconds, Is.EqualTo(first.ElapsedTimeSeconds));
        });
    }

    [Test]
    public void Step_RejectsDuplicateIdentityAndMismatchedInputClocks()
    {
        var duplicate = Body("same", Vector3d.Zero, Vector3d.Zero);
        var other = Body("same", new Vector3d(2d, 0d, 0d), Vector3d.Zero);
        var mismatchedClock = new CpuWorldBody(
            Definition("later", 1d, 0.5d, Vector3d.Zero),
            new RigidBodyState("later", new Pose3d(new Vector3d(3d, 0d, 0d), Quaterniond.Identity),
                Vector3d.Zero, Vector3d.Zero, 1, 0.1d));

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                DeterministicCpuWorldStepper.Step(new CpuWorldConfiguration("invalid", 0.01d), [duplicate, other]));
            Assert.Throws<ArgumentException>(() =>
                DeterministicCpuWorldStepper.Step(new CpuWorldConfiguration("invalid", 0.01d),
                    [Body("first", Vector3d.Zero, Vector3d.Zero), mismatchedClock]));
        });
    }

    [Test]
    public void Step_RejectsNewContactIntroducedByPositionCorrection()
    {
        var bodies = new[]
        {
            Body("a", new Vector3d(-0.4d, 0d, 0d), Vector3d.Zero),
            Body("b", new Vector3d(0.4d, 0d, 0d), Vector3d.Zero),
            Body("c", new Vector3d(1.45d, 0d, 0d), Vector3d.Zero)
        };

        Assert.Throws<NotSupportedException>(() =>
            DeterministicCpuWorldStepper.Step(new CpuWorldConfiguration("correction-cascade", 0.01d), bodies));
    }

    [Test]
    public void Step_RejectsMultiContactGraphInsteadOfApplyingOrderDependentImpulses()
    {
        var bodies = new[]
        {
            Body("centre", Vector3d.Zero, Vector3d.Zero),
            Body("left", new Vector3d(-0.8d, 0d, 0d), Vector3d.Zero),
            Body("right", new Vector3d(0.8d, 0d, 0d), Vector3d.Zero)
        };

        Assert.Throws<NotSupportedException>(() =>
            DeterministicCpuWorldStepper.Step(new CpuWorldConfiguration("multi-contact", 0.01d), bodies));
    }

    [Test]
    public void Step_RejectsInvalidMassRadiusAndTimestep()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Definition("bad-mass", 0d, 0.5d, Vector3d.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => Definition("bad-radius", 1d, 0d, Vector3d.Zero));
            Assert.Throws<ArgumentOutOfRangeException>(() => new CpuWorldConfiguration("bad-dt", double.NaN));
        });
    }

    [Test]
    public void Step_ContactToleranceExpandsBroadphaseAndReportsNearGapWithoutImpulse()
    {
        var result = DeterministicCpuWorldStepper.Step(
            new CpuWorldConfiguration("contact-tolerance-v1", 0.01d, contactToleranceMetres: 0.1d),
            [
                Body("a", Vector3d.Zero, Vector3d.Zero),
                Body("b", new Vector3d(1.09d, 0d, 0d), Vector3d.Zero)
            ]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Diagnostics.BroadphaseCandidateCount, Is.EqualTo(1));
            Assert.That(result.Contacts, Has.Count.EqualTo(1));
            Assert.That(result.Contacts[0].SignedSeparation, Is.EqualTo(0.09d).Within(1e-12));
            Assert.That(result.Contacts[0].NormalImpulseNewtonSeconds, Is.EqualTo(0d));
            Assert.That(result.Bodies[0].Pose.Position, Is.EqualTo(Vector3d.Zero));
            Assert.That(result.Bodies[1].Pose.Position.X, Is.EqualTo(1.09d));
        });
    }

    [Test]
    public void Step_SeparatedSweptCandidateDoesNotInventEndpointContact()
    {
        var result = DeterministicCpuWorldStepper.Step(
            new CpuWorldConfiguration("separated-endpoints", 1d),
            [
                Body("a", new Vector3d(-2d, 0d, 0d), new Vector3d(4d, 0d, 0d)),
                Body("b", new Vector3d(2d, 0d, 0d), new Vector3d(-4d, 0d, 0d))
            ]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Contacts, Is.Empty);
            Assert.That(result.Diagnostics.BroadphaseCandidateCount, Is.EqualTo(1));
            Assert.That(result.Diagnostics.EndpointContactCount, Is.Zero);
        });
    }

    [Test]
    public void Step_RejectsDefaultInvalidStateAndStateTypesRejectNonFiniteValues()
    {
        var invalidState = new CpuWorldBody(
            Definition("invalid-state", 1d, 0.5d, Vector3d.Zero),
            default);
        var configuration = new CpuWorldConfiguration("invalid-state", 0.01d);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                DeterministicCpuWorldStepper.Step(configuration, [invalidState]));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Vector3d(double.NaN, 0d, 0d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new Vector3d(0d, double.PositiveInfinity, 0d));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new RigidBodyState("bad-time",
                    new Pose3d(Vector3d.Zero, Quaterniond.Identity),
                    Vector3d.Zero, Vector3d.Zero, 0, double.NaN));
        });
    }

    private static CpuWorldBody Body(
        string id,
        Vector3d position,
        Vector3d velocity,
        double mass = 1d,
        double radius = 0.5d,
        Vector3d? acceleration = null)
    {
        var definition = Definition(id, mass, radius, acceleration ?? Vector3d.Zero);
        var state = new RigidBodyState(id, new Pose3d(position, Quaterniond.Identity),
            velocity, Vector3d.Zero, 0, 0d);
        return new CpuWorldBody(definition, state);
    }

    private static CpuWorldBodyDefinition Definition(
        string id, double mass, double radius, Vector3d acceleration) =>
        new(id, mass, radius, acceleration);
}
