using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class CoupledContactImpulseResolverTests
{
    [Test]
    public void Resolve_CentralIsotropicContact_MatchesSequentialStaticResponse()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 1d, 0d));
        var friction = Friction(1d, 0.5d);

        var coupled = CoupledContactImpulseResolver.Resolve(
            Contact(), a, 1d, UnitInertia(), b, 1d, UnitInertia(), friction);
        var sequential = ContactFrictionImpulseResolver.Resolve(
            Contact(), a, 1d, UnitInertia(), b, 1d, UnitInertia(), friction);

        Assert.Multiple(() =>
        {
            Assert.That(coupled.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
            Assert.That(coupled.FrictionRegime, Is.EqualTo(CoupledContactFrictionRegime.Static));
            Assert.That(coupled.MaterialId, Is.EqualTo("illustrative-contact"));
            Assert.That(coupled.StaticCoefficientEvidence.SourceId, Is.EqualTo("coupled-friction-tests"));
            Assert.That(coupled.DynamicCoefficientEvidence.Value, Is.EqualTo(0.5d));
            Assert.That(coupled.ImpulseCoordinatesNewtonSeconds.X, Is.EqualTo(1d).Within(1e-10));
            Assert.That(coupled.ImpulseCoordinatesNewtonSeconds.Y, Is.EqualTo(0d).Within(1e-10));
            Assert.That(coupled.ImpulseCoordinatesNewtonSeconds.Z, Is.EqualTo(-0.5d).Within(1e-10));
            Assert.That(coupled.Contact!.Value.RelativeVelocity.Magnitude, Is.EqualTo(0d).Within(1e-10));
            Assert.That(coupled.BodyA!.Value.LinearVelocity.X, Is.EqualTo(sequential.BodyA.LinearVelocity.X).Within(1e-10));
            Assert.That(coupled.BodyA.Value.LinearVelocity.Y, Is.EqualTo(sequential.BodyA.LinearVelocity.Y).Within(1e-10));
            Assert.That(coupled.BodyA.Value.LinearVelocity.Z, Is.EqualTo(sequential.BodyA.LinearVelocity.Z).Within(1e-10));
            Assert.That(coupled.BodyB!.Value.LinearVelocity.X, Is.EqualTo(sequential.BodyB.LinearVelocity.X).Within(1e-10));
            Assert.That(coupled.BodyB.Value.LinearVelocity.Y, Is.EqualTo(sequential.BodyB.LinearVelocity.Y).Within(1e-10));
            Assert.That(coupled.BodyB.Value.LinearVelocity.Z, Is.EqualTo(sequential.BodyB.LinearVelocity.Z).Within(1e-10));
        });
    }

    [Test]
    public void Resolve_OffCentreAnisotropicContact_UsesCoupledAxesAndPreservesMomentum()
    {
        var inertiaA = new DiagonalInertia(2d, 3d, 5d);
        var inertiaB = new DiagonalInertia(7d, 11d, 13d);
        var a = new RigidBodyState("a",
            new Pose3d(new Vector3d(-0.5d, 0.1d, -0.2d),
                new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d))),
            new Vector3d(0.8d, -0.7d, 0.4d), new Vector3d(0.2d, 0.1d, -0.3d), 3, 0.3d);
        var b = new RigidBodyState("b",
            new Pose3d(new Vector3d(0.5d, -0.2d, 0.3d),
                new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d)),
            new Vector3d(-2.216496580927726d, -0.732993161855452d, 0.616496580927726d), new Vector3d(-0.1d, 0.3d, 0.2d), 3, 0.3d);
        var point = new Vector3d(0.1d, 0.8d, 0.6d);
        var normal = new Vector3d(1d, 2d, -1d).Normalized();
        var relative = (b.LinearVelocity + b.AngularVelocity.Cross(point - b.Pose.Position)) -
            (a.LinearVelocity + a.AngularVelocity.Cross(point - a.Pose.Position));
        var contact = new ContactObservation("anisotropic", "a", "b", point, normal,
            relative, -0.01d, true, 3, 0.3d);
        var massA = 2d;
        var massB = 4d;
        var friction = Friction(0.2d, 0.1d);

        var result = CoupledContactImpulseResolver.Resolve(
            contact, a, massA, inertiaA, b, massB, inertiaB, friction);

        Assert.That(result.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
        var impulse = result.ImpulseCoordinatesNewtonSeconds;
        Assert.That(impulse.X, Is.GreaterThan(0d));
        Assert.That(Math.Sqrt(impulse.Y * impulse.Y + impulse.Z * impulse.Z),
            Is.EqualTo(0.1d * impulse.X).Within(2e-7));

        var finalA = result.BodyA!.Value;
        var finalB = result.BodyB!.Value;
        var initialMomentum = a.LinearVelocity * massA + b.LinearVelocity * massB;
        var finalMomentum = finalA.LinearVelocity * massA + finalB.LinearVelocity * massB;
        Assert.Multiple(() =>
        {
            Assert.That(finalMomentum.X, Is.EqualTo(initialMomentum.X).Within(1e-11));
            Assert.That(finalMomentum.Y, Is.EqualTo(initialMomentum.Y).Within(1e-11));
            Assert.That(finalMomentum.Z, Is.EqualTo(initialMomentum.Z).Within(1e-11));
            Assert.That(result.Iterations, Is.GreaterThan(0));
            Assert.That(result.Residual, Is.LessThan(1e-8));
        });
    }


    [Test]
    public void SolveDynamicCone_IterationCapReturnsNonConvergedWithoutImpulse()
    {
        var bodyA = Body("a", new Vector3d(1d, 0d, 0d));
        var bodyB = Body("b", new Vector3d(-1d, 1d, 0d));
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            bodyA, 1d, UnitInertia(), bodyB, 1d, UnitInertia(),
            Vector3d.Zero, new Vector3d(1d, 0d, 0d));

        var result = CoupledContactImpulseResolver.SolveDynamicCone(
            matrix, new Vector3d(-2d, 1d, 0d), 0.5d, maximumIterations: 1);

        Assert.Multiple(() =>
        {
            Assert.That(result.Converged, Is.False);
            Assert.That(result.Iterations, Is.EqualTo(1));
            Assert.That(result.Residual, Is.GreaterThan(1e-11));
            Assert.That(result.Impulse, Is.EqualTo(Vector3d.Zero));
        });
    }

    [Test]
    public void Resolve_ZeroDynamicFriction_ProducesExactlyZeroTangentialImpulse()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 4d, 0d));

        var result = CoupledContactImpulseResolver.Resolve(
            Contact(), a, 1d, UnitInertia(), b, 1d, UnitInertia(), Friction(1d, 0d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
            Assert.That(result.FrictionRegime, Is.EqualTo(CoupledContactFrictionRegime.Dynamic));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.Y, Is.EqualTo(0d));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.Z, Is.EqualTo(0d));
        });
    }

    [Test]
    public void Resolve_SeparatingOrInactiveContact_PublishesNoImpulseOrBodySnapshots()
    {
        var a = Body("a", new Vector3d(-1d, 0d, 0d));
        var b = Body("b", new Vector3d(1d, 4d, 0d));
        var separating = Contact();
        var inactive = new ContactObservation("a-b", "a", "b", Vector3d.Zero,
            new Vector3d(1d, 0d, 0d), new Vector3d(2d, 4d, 0d),
            -0.1d, false, 3, 0.3d);

        var first = CoupledContactImpulseResolver.Resolve(
            separating, a, 1d, UnitInertia(), b, 1d, UnitInertia(), Friction(1d, 0.5d));
        var second = CoupledContactImpulseResolver.Resolve(
            inactive, a, 1d, UnitInertia(), b, 1d, UnitInertia(), Friction(1d, 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(first.Status, Is.EqualTo(CoupledContactSolveStatus.NoImpulse));
            Assert.That(second.Status, Is.EqualTo(CoupledContactSolveStatus.NoImpulse));
            Assert.That(first.BodyA, Is.Null);
            Assert.That(first.BodyB, Is.Null);
            Assert.That(first.ImpulseCoordinatesNewtonSeconds, Is.EqualTo(Vector3d.Zero));
            Assert.That(second.ImpulseCoordinatesNewtonSeconds, Is.EqualTo(Vector3d.Zero));
        });
    }

    [Test]
    public void Resolve_RepeatedInput_IsDeterministic()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 4d, 0d));
        var contact = Contact();

        var first = CoupledContactImpulseResolver.Resolve(
            contact, a, 1d, UnitInertia(), b, 1d, UnitInertia(), Friction(1d, 0.5d));
        var second = CoupledContactImpulseResolver.Resolve(
            contact, a, 1d, UnitInertia(), b, 1d, UnitInertia(), Friction(1d, 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(second.Status, Is.EqualTo(first.Status));
            Assert.That(second.FrictionRegime, Is.EqualTo(first.FrictionRegime));
            Assert.That(second.Iterations, Is.EqualTo(first.Iterations));
            Assert.That(second.Residual, Is.EqualTo(first.Residual));
            Assert.That(second.ImpulseCoordinatesNewtonSeconds, Is.EqualTo(first.ImpulseCoordinatesNewtonSeconds));
            Assert.That(second.BodyA, Is.EqualTo(first.BodyA));
            Assert.That(second.BodyB, Is.EqualTo(first.BodyB));
        });
    }

    [Test]
    public void Resolve_FullSymmetricInertia_UsesProductsOfInertiaForContactResponse()
    {
        var inertiaA = new SymmetricInertiaTensor(2d, 3d, 5d, 0.2d, 0.1d, -0.15d);
        var inertiaB = new SymmetricInertiaTensor(7d, 11d, 13d, -0.3d, 0.2d, 0.1d);
        var a = new RigidBodyState("a",
            new Pose3d(new Vector3d(-0.5d, 0.1d, -0.2d),
                new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d))),
            new Vector3d(0.8d, -0.7d, 0.4d), new Vector3d(0.2d, 0.1d, -0.3d), 3, 0.3d);
        var b = new RigidBodyState("b",
            new Pose3d(new Vector3d(0.5d, -0.2d, 0.3d),
                new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d)),
            new Vector3d(-2.216496580927726d, -0.732993161855452d, 0.616496580927726d),
            new Vector3d(-0.1d, 0.3d, 0.2d), 3, 0.3d);
        var point = new Vector3d(0.1d, 0.8d, 0.6d);
        var normal = new Vector3d(1d, 2d, -1d).Normalized();
        var relative = (b.LinearVelocity + b.AngularVelocity.Cross(point - b.Pose.Position)) -
            (a.LinearVelocity + a.AngularVelocity.Cross(point - a.Pose.Position));
        var contact = new ContactObservation("full-tensor", "a", "b", point, normal,
            relative, -0.01d, true, 3, 0.3d);

        var result = CoupledContactImpulseResolver.Resolve(
            contact, a, 2d, inertiaA, b, 4d, inertiaB, Friction(0.2d, 0.1d));

        Assert.That(result.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
        var impulse = result.ImpulseCoordinatesNewtonSeconds;
        Assert.That(impulse.X, Is.GreaterThan(0d));
        Assert.That(Math.Sqrt(impulse.Y * impulse.Y + impulse.Z * impulse.Z),
            Is.EqualTo(0.1d * impulse.X).Within(2e-7));
        Assert.That(result.BodyA, Is.Not.Null);
        Assert.That(result.BodyB, Is.Not.Null);

        var finalA = result.BodyA!.Value;
        var finalB = result.BodyB!.Value;
        var initialAngularMomentum =
            TotalAngularMomentum(a, 2d, inertiaA) + TotalAngularMomentum(b, 4d, inertiaB);
        var finalAngularMomentum =
            TotalAngularMomentum(finalA, 2d, inertiaA) + TotalAngularMomentum(finalB, 4d, inertiaB);
        Assert.Multiple(() =>
        {
            Assert.That(finalAngularMomentum.X, Is.EqualTo(initialAngularMomentum.X).Within(2e-10));
            Assert.That(finalAngularMomentum.Y, Is.EqualTo(initialAngularMomentum.Y).Within(2e-10));
            Assert.That(finalAngularMomentum.Z, Is.EqualTo(initialAngularMomentum.Z).Within(2e-10));
        });
    }

    private static Vector3d TotalAngularMomentum(
        RigidBodyState body, double mass, SymmetricInertiaTensor inertia)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var spin = orientation.Rotate(inertia.Multiply(
            orientation.Conjugate().Rotate(body.AngularVelocity)));
        return body.Pose.Position.Cross(body.LinearVelocity * mass) + spin;
    }

    private static ContactObservation Contact() =>
        new("a-b", "a", "b", Vector3d.Zero,
            new Vector3d(1d, 0d, 0d), new Vector3d(-2d, 1d, 0d),
            -0.1d, true, 3, 0.3d);

    private static RigidBodyState Body(string id, Vector3d velocity) =>
        new(id, new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            velocity, Vector3d.Zero, 3, 0.3d);

    private static DiagonalInertia UnitInertia() => new(1d, 1d, 1d);

    private static ContactFrictionDefinition Friction(double staticValue, double dynamicValue) =>
        new(
            Property(ContactFrictionDefinition.StaticCoefficientPropertyId, staticValue),
            Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, dynamicValue));

    private static MaterialPropertyDefinition Property(string propertyId, double value) =>
        new("illustrative-contact", propertyId, value, "1", PropertyEvidenceStatus.Illustrative,
            "coupled-friction-tests", "1", "declared-test-domain", "1",
            0d, 2d, "Illustrative fixture; not measured material data.");
}
