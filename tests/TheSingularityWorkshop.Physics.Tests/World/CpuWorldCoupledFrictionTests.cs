using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;
using TheSingularityWorkshop.Physics.World;

namespace TheSingularityWorkshop.Physics.Tests.World;

[TestFixture]
public sealed class CpuWorldCoupledFrictionTests
{
    [Test]
    public void Step_ExplicitMaterialAndTangentialSlip_ProducesSpinAndTypedDiagnostics()
    {
        var bodies = Pair(new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 1d, 0d), bodyBInitialY: -0.01d);
        var result = DeterministicCpuWorldStepper.Step(Configuration(), bodies, Policy());

        Assert.Multiple(() =>
        {
            Assert.That(result.UsesCoupledFriction, Is.True);
            Assert.That(result.ContactResponses, Has.Count.EqualTo(1));
            Assert.That(result.ContactResponses[0].FrictionRegime, Is.EqualTo(CoupledContactFrictionRegime.Static));
            Assert.That(result.ContactResponses[0].MaterialId, Is.EqualTo("fixture-solid"));
            Assert.That(result.ContactResponses[0].ImpulseOnBodyBWorldNewtonSeconds.Y,
                Is.EqualTo(-1d / 6.802d).Within(1e-10),
                "For the 0.49 m contact arms and I = 0.1 kg·m², the tangential effective mass is 6.802 kg.");
            var expectedSpin = 0.49d * (1d / 6.802d) / 0.1d;
            Assert.That(result.Bodies[0].AngularVelocity.Z, Is.EqualTo(expectedSpin).Within(1e-10));
            Assert.That(result.Bodies[1].AngularVelocity.Z, Is.EqualTo(expectedSpin).Within(1e-10));
            Assert.That(result.Diagnostics.RotationalKineticEnergyAfterJoules, Is.GreaterThan(0d));
            Assert.That(result.Diagnostics.AngularMomentumResidualKilogramMetreSquaredPerSecond!.Value.Magnitude, Is.LessThan(1e-10));
            Assert.That(result.Limitations, Does.Not.Contain(CpuWorldStepLimitation.FrictionlessTranslationalResponse));
            Assert.That(result.Limitations, Does.Not.Contain(CpuWorldStepLimitation.NoAngularContactResponse));
        });
    }

    [Test]
    public void Step_ExplicitMaterialAndPureNormalImpact_RemainsTorqueFree()
    {
        var bodies = Pair(new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 0d, 0d));
        var result = DeterministicCpuWorldStepper.Step(Configuration(), bodies, Policy());

        Assert.Multiple(() =>
        {
            Assert.That(result.ContactResponses, Has.Count.EqualTo(1));
            Assert.That(result.ContactResponses[0].FrictionRegime, Is.EqualTo(CoupledContactFrictionRegime.Static));
            Assert.That(result.ContactResponses[0].AngularImpulseOnBodyANewtonMetreSeconds.Magnitude, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.ContactResponses[0].AngularImpulseOnBodyBNewtonMetreSeconds.Magnitude, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Bodies[0].AngularVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(result.Bodies[1].AngularVelocity, Is.EqualTo(Vector3d.Zero));
        });
    }

    [Test]
    public void Step_ExplicitMaterialAndLargeTangentialSlip_UsesDynamicConeAndDoesNotAddKineticEnergy()
    {
        var bodies = Pair(new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 10d, 0d));
        var result = DeterministicCpuWorldStepper.Step(Configuration(), bodies, Policy());
        var response = result.ContactResponses.Single();
        var tangentImpulse = Math.Sqrt(
            response.ImpulseCoordinatesNewtonSeconds.Y * response.ImpulseCoordinatesNewtonSeconds.Y +
            response.ImpulseCoordinatesNewtonSeconds.Z * response.ImpulseCoordinatesNewtonSeconds.Z);
        var energyBefore = result.Diagnostics.KineticEnergyBeforeJoules + result.Diagnostics.RotationalKineticEnergyBeforeJoules!.Value;
        var energyAfter = result.Diagnostics.KineticEnergyAfterJoules + result.Diagnostics.RotationalKineticEnergyAfterJoules!.Value;

        Assert.Multiple(() =>
        {
            Assert.That(response.FrictionRegime, Is.EqualTo(CoupledContactFrictionRegime.Dynamic));
            Assert.That(tangentImpulse, Is.LessThanOrEqualTo(0.4d * response.ImpulseCoordinatesNewtonSeconds.X + 1e-8));
            Assert.That(energyAfter, Is.LessThanOrEqualTo(energyBefore + 1e-9));
            Assert.That(result.Diagnostics.AngularMomentumResidualKilogramMetreSquaredPerSecond!.Value.Magnitude, Is.LessThan(1e-8));
        });
    }

    [Test]
    public void Step_NonConvergedDynamicSolve_RejectsAtomicStep()
    {
        var bodies = Pair(new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 10d, 0d));
        var configuration = Configuration(maximumCoupledIterations: 1);

        Assert.Throws<InvalidOperationException>(() =>
            DeterministicCpuWorldStepper.Step(configuration, bodies, Policy()));
    }

    [Test]
    public void Step_FrictionEnabledWithoutActiveContactMaterial_RejectsWholeStep()
    {
        var bodies = Pair(new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 1d, 0d));
        var emptyPolicy = new CpuWorldContactMaterialPolicy([]);

        Assert.Throws<InvalidOperationException>(() =>
            DeterministicCpuWorldStepper.Step(Configuration(), bodies, emptyPolicy));
    }

    [Test]
    public void Step_PermutedBodiesWithExplicitPolicy_ProducesIdenticalSnapshotsAndContactEvidence()
    {
        var bodies = Pair(new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 1d, 0d));
        var first = DeterministicCpuWorldStepper.Step(Configuration(), bodies, Policy());
        var second = DeterministicCpuWorldStepper.Step(Configuration(), bodies.Reverse(), Policy());

        Assert.Multiple(() =>
        {
            Assert.That(second.Bodies, Is.EqualTo(first.Bodies));
            Assert.That(second.Contacts, Is.EqualTo(first.Contacts));
            Assert.That(second.ContactResponses, Is.EqualTo(first.ContactResponses));
        });
    }

    private static CpuWorldConfiguration Configuration(int maximumCoupledIterations = 100_000) =>
        new("coupled-sphere-world-v1", 0.01d, restitution: 0d,
            penetrationSlopMetres: 0d, correctionFraction: 0.8d, maximumCorrectionMetres: 0.2d,
            maximumCoupledContactIterations: maximumCoupledIterations);

    private static CpuWorldBody[] Pair(Vector3d velocityA, Vector3d velocityB, double bodyBInitialY = 0d) =>
    [
        Body("a", new Vector3d(-0.5d, 0d, 0d), velocityA),
        Body("b", new Vector3d(0.5d, bodyBInitialY, 0d), velocityB)
    ];

    private static CpuWorldBody Body(string id, Vector3d position, Vector3d velocity)
    {
        var definition = new CpuWorldBodyDefinition(id, 1d, 0.5d, Vector3d.Zero);
        var state = new RigidBodyState(id, new Pose3d(position, Quaterniond.Identity),
            velocity, Vector3d.Zero, 0, 0d);
        return new CpuWorldBody(definition, state);
    }

    private static CpuWorldContactMaterialPolicy Policy() =>
        new([new CpuWorldContactMaterialAssignment("a", "b", Friction())]);

    private static ContactFrictionDefinition Friction() =>
        new(Property(ContactFrictionDefinition.StaticCoefficientPropertyId, 0.8d),
            Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.4d));

    private static MaterialPropertyDefinition Property(string propertyId, double value) =>
        new("fixture-solid", propertyId, value, "1", PropertyEvidenceStatus.Illustrative,
            "cpu-world-coupled-friction-tests", "1", "test-condition", "1",
            0d, 2d, "Illustrative test fixture; not empirical material data.");
}
