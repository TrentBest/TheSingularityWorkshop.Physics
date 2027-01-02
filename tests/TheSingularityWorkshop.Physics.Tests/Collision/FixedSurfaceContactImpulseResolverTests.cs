using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class FixedSurfaceContactImpulseResolverTests
{
    [Test]
    public void Resolve_CentralImpact_UsesOnlyDynamicBodyMassAndReportsReaction()
    {
        var body = Body(new Vector3d(-2d, 0d, 0d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(), Friction(0.8d, 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
            Assert.That(result.FrictionRegime, Is.EqualTo(FixedSurfaceContactFrictionRegime.Static));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.X, Is.EqualTo(4d).Within(1e-10));
            Assert.That(result.Body!.Value.LinearVelocity.X, Is.EqualTo(0d).Within(1e-10));
            Assert.That(result.ImpulseOnBodyNewtonSeconds.X, Is.EqualTo(4d).Within(1e-10));
            Assert.That(result.ReactionOnSurfaceNewtonSeconds.X, Is.EqualTo(-4d).Within(1e-10));
            Assert.That(result.Contact!.Value.RelativeVelocity.X, Is.EqualTo(0d).Within(1e-10));
        });
    }

    [Test]
    public void Resolve_RestitutionChangesNormalTargetVelocity()
    {
        var body = Body(new Vector3d(-2d, 0d, 0d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(), Friction(0d, 0d), restitution: 0.5d);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.X, Is.EqualTo(6d).Within(1e-10));
            Assert.That(result.Body!.Value.LinearVelocity.X, Is.EqualTo(1d).Within(1e-10));
        });
    }

    [Test]
    public void Resolve_SeparatingContactPublishesNoBodyOrImpulse()
    {
        var body = Body(new Vector3d(2d, 0d, 0d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(), Friction(0.8d, 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.NoImpulse));
            Assert.That(result.Body, Is.Null);
            Assert.That(result.Contact, Is.Null);
            Assert.That(result.ImpulseOnBodyNewtonSeconds, Is.EqualTo(Vector3d.Zero));
            Assert.That(result.ReactionOnSurfaceNewtonSeconds, Is.EqualTo(Vector3d.Zero));
        });
    }


    [Test]
    public void Resolve_StaticFriction_EliminatesTangentialSlipAtCentralContact()
    {
        var body = Body(new Vector3d(-2d, -0.5d, 0d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(), Friction(1d, 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
            Assert.That(result.FrictionRegime, Is.EqualTo(FixedSurfaceContactFrictionRegime.Static));
            Assert.That(result.Body!.Value.LinearVelocity.X, Is.EqualTo(0d).Within(1e-10));
            Assert.That(result.Body.Value.LinearVelocity.Y, Is.EqualTo(0d).Within(1e-10));
        });
    }

    [Test]
    public void Resolve_DynamicFriction_UsesDynamicConeLimit()
    {
        var body = Body(new Vector3d(-2d, -4d, 0d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(), Friction(0.5d, 0.25d));

        Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
        Assert.That(result.FrictionRegime, Is.EqualTo(FixedSurfaceContactFrictionRegime.Dynamic));
        Assert.That(Math.Sqrt(
            result.ImpulseCoordinatesNewtonSeconds.Y * result.ImpulseCoordinatesNewtonSeconds.Y +
            result.ImpulseCoordinatesNewtonSeconds.Z * result.ImpulseCoordinatesNewtonSeconds.Z),
            Is.EqualTo(0.25d * result.ImpulseCoordinatesNewtonSeconds.X).Within(2e-7));
        Assert.That(result.Residual, Is.LessThan(1e-8));
    }

    [Test]
    public void Resolve_OffCentreFullTensorContact_ProducesAngularResponse()
    {
        var body = new RigidBodyState("truck",
            new Pose3d(Vector3d.Zero,
                new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d))),
            new Vector3d(-2d, -4d, 0.5d),
            new Vector3d(0.2d, 0.1d, -0.3d), 4, 0.4d);
        var contactPoint = new Vector3d(0.1d, 0.8d, 0.6d);
        var contactOffset = contactPoint - body.Pose.Position;
        var observedPointVelocity = body.LinearVelocity + body.AngularVelocity.Cross(contactOffset);
        var contact = new ContactObservation("ground-contact", "ground", body.BodyId,
            contactPoint, new Vector3d(1d, 0d, 0d),
            observedPointVelocity, -0.01d, true, body.StepIndex, body.ElapsedTime);
        var inertia = new SymmetricInertiaTensor(2d, 3d, 5d, 0.2d, 0.1d, -0.15d);

        var result = FixedSurfaceContactImpulseResolver.Resolve(
            contact, "ground", body, 2d, inertia, Friction(0.2d, 0.1d));

        Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
        Assert.That(result.Body, Is.Not.Null);
        Assert.That(Vector3d.Distance(result.Body!.Value.AngularVelocity, body.AngularVelocity),
            Is.GreaterThan(1e-8));
        Assert.That(result.Residual, Is.LessThan(1e-8));

        // The body's angular-momentum change must equal r x J. The fixed
        // environment receives the opposite angular impulse, so the pair balances.
        var orientation = body.Pose.Orientation.Normalized();
        var initialAngularMomentum = orientation.Rotate(
            inertia.Multiply(orientation.Conjugate().Rotate(body.AngularVelocity)));
        var achievedAngularMomentum = orientation.Rotate(
            inertia.Multiply(orientation.Conjugate().Rotate(result.Body.Value.AngularVelocity)));
        var bodyAngularImpulse = achievedAngularMomentum - initialAngularMomentum;
        var expectedBodyAngularImpulse = contactOffset.Cross(result.ImpulseOnBodyNewtonSeconds);
        var environmentAngularImpulse = contactOffset.Cross(result.ReactionOnSurfaceNewtonSeconds);

        Assert.Multiple(() =>
        {
            Assert.That(Vector3d.Distance(bodyAngularImpulse, expectedBodyAngularImpulse),
                Is.LessThan(1e-9));
            Assert.That(Vector3d.Distance(bodyAngularImpulse + environmentAngularImpulse, Vector3d.Zero),
                Is.LessThan(1e-9));
        });
    }

    [Test]
    public void Resolve_DynamicConeIterationCapPublishesNoPartialBody()
    {
        var body = Body(new Vector3d(-2d, -4d, 0d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(),
            Friction(0.1d, 0.05d), maximumIterations: 1);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.NonConverged));
            Assert.That(result.Body, Is.Null);
            Assert.That(result.Contact, Is.Null);
            Assert.That(result.ImpulseOnBodyNewtonSeconds, Is.EqualTo(Vector3d.Zero));
        });
    }


    [Test]
    public void Resolve_InactiveAndSeparatedContactsPublishNoImpulse()
    {
        var body = Body(new Vector3d(-2d, 0d, 0d));
        var active = Contact(body);
        var inactive = new ContactObservation(active.ContactId, active.BodyAId, active.BodyBId,
            active.Point, active.NormalFromAToB, active.RelativeVelocity,
            active.SignedSeparation, false, active.StepIndex, active.ElapsedTime);
        var separated = new ContactObservation(active.ContactId, active.BodyAId, active.BodyBId,
            active.Point, active.NormalFromAToB, active.RelativeVelocity,
            0.001d, true, active.StepIndex, active.ElapsedTime);

        var first = FixedSurfaceContactImpulseResolver.Resolve(
            inactive, "ground", body, 2d, Inertia(), Friction(0.8d, 0.5d));
        var second = FixedSurfaceContactImpulseResolver.Resolve(
            separated, "ground", body, 2d, Inertia(), Friction(0.8d, 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(first.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.NoImpulse));
            Assert.That(second.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.NoImpulse));
            Assert.That(first.Body, Is.Null);
            Assert.That(second.Body, Is.Null);
            Assert.That(first.ImpulseCoordinatesNewtonSeconds, Is.EqualTo(Vector3d.Zero));
            Assert.That(second.ImpulseCoordinatesNewtonSeconds, Is.EqualTo(Vector3d.Zero));
        });
    }

    [Test]
    public void Resolve_RepeatedInput_IsDeterministic()
    {
        var body = Body(new Vector3d(-2d, -4d, 0d));
        var contact = Contact(body);
        var friction = Friction(0.5d, 0.25d);

        var first = FixedSurfaceContactImpulseResolver.Resolve(
            contact, "ground", body, 2d, Inertia(), friction);
        var second = FixedSurfaceContactImpulseResolver.Resolve(
            contact, "ground", body, 2d, Inertia(), friction);

        Assert.Multiple(() =>
        {
            Assert.That(second.Status, Is.EqualTo(first.Status));
            Assert.That(second.FrictionRegime, Is.EqualTo(first.FrictionRegime));
            Assert.That(second.Iterations, Is.EqualTo(first.Iterations));
            Assert.That(second.Residual, Is.EqualTo(first.Residual));
            Assert.That(second.ImpulseCoordinatesNewtonSeconds, Is.EqualTo(first.ImpulseCoordinatesNewtonSeconds));
            Assert.That(second.Body, Is.EqualTo(first.Body));
            Assert.That(second.ReactionOnSurfaceNewtonSeconds, Is.EqualTo(first.ReactionOnSurfaceNewtonSeconds));
        });
    }

    [Test]
    public void Resolve_RejectsMismatchedFixedSurfaceIdentity()
    {
        var body = Body(new Vector3d(-2d, 0d, 0d));
        Assert.Throws<ArgumentException>(() =>
            FixedSurfaceContactImpulseResolver.Resolve(
                Contact(body), "another-ground", body, 2d, Inertia(), Friction(0.8d, 0.5d)));
    }



    [Test]
    public void Resolve_ZeroDynamicFriction_AppliesNoTangentialImpulse()
    {
        var body = Body(new Vector3d(-2d, -4d, 0.5d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(), Friction(0d, 0d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
            Assert.That(result.FrictionRegime, Is.EqualTo(FixedSurfaceContactFrictionRegime.Dynamic));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.Y, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.Z, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Body!.Value.LinearVelocity.Y, Is.EqualTo(-4d).Within(1e-12));
            Assert.That(result.Body.Value.LinearVelocity.Z, Is.EqualTo(0.5d).Within(1e-12));
        });
    }

    [Test]
    public void Resolve_UnitRestitution_ProducesEqualSpeedRebound()
    {
        var body = Body(new Vector3d(-2d, 0d, 0d));
        var result = FixedSurfaceContactImpulseResolver.Resolve(
            Contact(body), "ground", body, 2d, Inertia(), Friction(0d, 0d),
            restitution: 1d);

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.X, Is.EqualTo(8d).Within(1e-10));
            Assert.That(result.Body!.Value.LinearVelocity.X, Is.EqualTo(2d).Within(1e-10));
        });
    }




    [Test]
    public void Resolve_RollingWheelWithoutSlip_DoesNotApplyTangentialBrakingImpulse()
    {
        const double radius = 0.5d;
        var body = new RigidBodyState("wheel",
            new Pose3d(new Vector3d(0d, radius, 0d), Quaterniond.Identity),
            new Vector3d(3d, -1d, 0d), new Vector3d(0d, 0d, -6d), 4, 0.4d);
        var contactPoint = Vector3d.Zero;
        var offset = contactPoint - body.Pose.Position;
        var contactVelocity = body.LinearVelocity + body.AngularVelocity.Cross(offset);
        var contact = new ContactObservation("wheel-ground", "ground", body.BodyId,
            contactPoint, new Vector3d(0d, 1d, 0d), contactVelocity,
            -0.01d, true, body.StepIndex, body.ElapsedTime);

        var result = FixedSurfaceContactImpulseResolver.Resolve(
            contact, "ground", body, 2d, new DiagonalInertia(0.25d, 0.25d, 0.125d),
            Friction(0.8d, 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(FixedSurfaceContactSolveStatus.Success));
            Assert.That(result.FrictionRegime, Is.EqualTo(FixedSurfaceContactFrictionRegime.Static));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.Y, Is.EqualTo(0d).Within(1e-10));
            Assert.That(result.ImpulseCoordinatesNewtonSeconds.Z, Is.EqualTo(0d).Within(1e-10));
            Assert.That(result.Body!.Value.LinearVelocity.X, Is.EqualTo(3d).Within(1e-10));
            Assert.That(result.Body.Value.LinearVelocity.Y, Is.EqualTo(0d).Within(1e-10));
            Assert.That(result.Body.Value.AngularVelocity.Z, Is.EqualTo(-6d).Within(1e-10));
            Assert.That(result.Contact!.Value.RelativeVelocity.X, Is.EqualTo(0d).Within(1e-10));
        });
    }

    [Test]
    public void Resolve_RejectsBodyAndContactFromDifferentLogicalSteps()
    {
        var body = new RigidBodyState("truck",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            new Vector3d(-2d, 0d, 0d), Vector3d.Zero, 4, 0.4d);
        var contact = new ContactObservation("ground-contact", "ground", body.BodyId,
            Vector3d.Zero, new Vector3d(1d, 0d, 0d), body.LinearVelocity,
            -0.01d, true, body.StepIndex - 1, body.ElapsedTime);

        Assert.Throws<ArgumentException>(() =>
            FixedSurfaceContactImpulseResolver.Resolve(
                contact, "ground", body, 2d, Inertia(), Friction(0.8d, 0.5d)));
    }

    [Test]
    public void Resolve_RejectsInvalidMassAndRestitution()
    {
        var body = Body(new Vector3d(-2d, 0d, 0d));
        var contact = Contact(body);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FixedSurfaceContactImpulseResolver.Resolve(
                    contact, "ground", body, 0d, Inertia(), Friction(0.8d, 0.5d)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FixedSurfaceContactImpulseResolver.Resolve(
                    contact, "ground", body, 2d, Inertia(), Friction(0.8d, 0.5d),
                    restitution: 1.01d));
        });
    }

    [Test]
    public void Resolve_RejectsContactVelocityThatDisagreesWithBodyKinematics()
    {
        var body = new RigidBodyState("truck", new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            new Vector3d(-2d, 0d, 0d), new Vector3d(0d, 0d, 1d), 4, 0.4d);
        var contact = new ContactObservation("ground-contact", "ground", body.BodyId,
            new Vector3d(0d, 1d, 0d), new Vector3d(1d, 0d, 0d),
            body.LinearVelocity, -0.01d, true, body.StepIndex, body.ElapsedTime);

        Assert.Throws<ArgumentException>(() =>
            FixedSurfaceContactImpulseResolver.Resolve(
                contact, "ground", body, 2d, Inertia(), Friction(0.8d, 0.5d)));
    }

    private static ContactObservation Contact(RigidBodyState body) =>
        new("ground-contact", "ground", body.BodyId, Vector3d.Zero,
            new Vector3d(1d, 0d, 0d), body.LinearVelocity,
            -0.01d, true, body.StepIndex, body.ElapsedTime);

    private static RigidBodyState Body(Vector3d velocity) =>
        new("truck", new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            velocity, Vector3d.Zero, 4, 0.4d);

    private static DiagonalInertia Inertia() => new(1d, 1d, 1d);

    private static ContactFrictionDefinition Friction(double staticValue, double dynamicValue) =>
        new(Property(ContactFrictionDefinition.StaticCoefficientPropertyId, staticValue),
            Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, dynamicValue));

    private static MaterialPropertyDefinition Property(string id, double value) =>
        new("illustrative-ground", id, value, "1", PropertyEvidenceStatus.Illustrative,
            "fixed-surface-tests", "1", "declared-test-domain", "1",
            0d, 2d, "Illustrative test fixture; not measured material data.");
}