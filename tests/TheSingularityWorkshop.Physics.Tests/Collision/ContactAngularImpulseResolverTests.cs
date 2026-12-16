using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class ContactAngularImpulseResolverTests
{
    [Test]
    public void Resolve_OffCentreImpact_ChangesAngularVelocityAndRemovesClosingPointVelocity()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 0d, 0d));
        var contact = Contact();

        var result = ContactAngularImpulseResolver.Resolve(
            contact, a, 1d, UnitInertia(), b, 1d, UnitInertia());

        Assert.Multiple(() =>
        {
            Assert.That(result.Contact.NormalImpulseNewtonSeconds, Is.EqualTo(0.5d).Within(1e-12));
            Assert.That(result.BodyA.LinearVelocity.X, Is.EqualTo(0.5d).Within(1e-12));
            Assert.That(result.BodyB.LinearVelocity.X, Is.EqualTo(-0.5d).Within(1e-12));
            Assert.That(result.BodyA.AngularVelocity.Z, Is.EqualTo(0.5d).Within(1e-12));
            Assert.That(result.BodyB.AngularVelocity.Z, Is.EqualTo(-0.5d).Within(1e-12));
            Assert.That(result.Contact.RelativeVelocity.X, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Contact.RelativeVelocity.Y, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Contact.RelativeVelocity.Z, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.BodyA.Pose, Is.EqualTo(a.Pose));
            Assert.That(result.BodyB.Pose, Is.EqualTo(b.Pose));
            Assert.That(result.BodyA.StepIndex, Is.EqualTo(contact.StepIndex));
            Assert.That(result.BodyA.ElapsedTime, Is.EqualTo(contact.ElapsedTime));
        });
    }

    [Test]
    public void Resolve_CentralImpact_HasNoAngularResponseAndMatchesTranslationalImpulse()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 0d, 0d));
        var contact = new ContactObservation(
            "a-b", "a", "b", Vector3d.Zero, new Vector3d(1d, 0d, 0d),
            new Vector3d(-2d, 0d, 0d), -0.1d, true, 3, 0.3d);

        var result = ContactAngularImpulseResolver.Resolve(
            contact, a, 1d, UnitInertia(), b, 1d, UnitInertia());

        Assert.Multiple(() =>
        {
            Assert.That(result.Contact.NormalImpulseNewtonSeconds, Is.EqualTo(1d).Within(1e-12));
            Assert.That(result.BodyA.LinearVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(result.BodyB.LinearVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(result.BodyA.AngularVelocity, Is.EqualTo(Vector3d.Zero));
            Assert.That(result.BodyB.AngularVelocity, Is.EqualTo(Vector3d.Zero));
        });
    }


    [Test]
    public void Resolve_RotatedAnisotropicBodies_UsesBodyLocalPrincipalInertia()
    {
        var quarterTurn = new Quaterniond(Math.Sqrt(0.5d), 0d, 0d, Math.Sqrt(0.5d));
        var a = new RigidBodyState("a",
            new Pose3d(Vector3d.Zero, quarterTurn),
            new Vector3d(1d, 0d, 0d), Vector3d.Zero, 2, 0.2d);
        var b = new RigidBodyState("b",
            new Pose3d(Vector3d.Zero, quarterTurn),
            new Vector3d(-1d, 0d, 0d), Vector3d.Zero, 2, 0.2d);
        var contact = new ContactObservation(
            "a-b", "a", "b", new Vector3d(0d, 0d, 1d),
            new Vector3d(1d, 0d, 0d), new Vector3d(-2d, 0d, 0d),
            -0.1d, true, 3, 0.3d);

        var anisotropic = new DiagonalInertia(2d, 1d, 1d);
        var result = ContactAngularImpulseResolver.Resolve(
            contact, a, 1d, anisotropic, b, 1d, anisotropic);

        Assert.Multiple(() =>
        {
            Assert.That(result.Contact.NormalImpulseNewtonSeconds, Is.EqualTo(2d / 3d).Within(1e-12));
            Assert.That(result.BodyA.AngularVelocity.Y, Is.EqualTo(-1d / 3d).Within(1e-12));
            Assert.That(result.BodyB.AngularVelocity.Y, Is.EqualTo(1d / 3d).Within(1e-12));
            Assert.That(result.Contact.RelativeVelocity.X, Is.EqualTo(0d).Within(1e-12));
        });
    }


    [Test]
    public void Resolve_FullSymmetricInertia_UsesProductsOfInertiaForAngularContactResponse()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 0d, 0d));
        var contact = Contact();
        var full = new SymmetricInertiaTensor(2d, 3d, 4d, 0.2d, 0.3d, 0.4d);
        var diagonal = new DiagonalInertia(2d, 3d, 4d);

        var result = ContactAngularImpulseResolver.Resolve(
            contact, a, 1d, full, b, 1d, full);
        var diagonalResult = ContactAngularImpulseResolver.Resolve(
            contact, a, 1d, diagonal, b, 1d, diagonal);

        var angularChangeA = result.BodyA.AngularVelocity - a.AngularVelocity;
        var angularChangeB = result.BodyB.AngularVelocity - b.AngularVelocity;
        var normalImpulse = result.Contact.NormalImpulseNewtonSeconds
            ?? throw new InvalidOperationException("The resolver must report the applied normal impulse.");
        var expectedTorqueA = (contact.Point - a.Pose.Position).Cross(
            new Vector3d(-normalImpulse, 0d, 0d));
        var expectedTorqueB = (contact.Point - b.Pose.Position).Cross(
            new Vector3d(normalImpulse, 0d, 0d));
        var observedTorqueA = full.Multiply(angularChangeA);
        var observedTorqueB = full.Multiply(angularChangeB);
        var relativeVelocity = result.Contact.RelativeVelocity
            ?? throw new InvalidOperationException("The resolver must report relative contact velocity.");

        Assert.Multiple(() =>
        {
            Assert.That(normalImpulse, Is.GreaterThan(0d));
            Assert.That(relativeVelocity.X, Is.EqualTo(0d).Within(1e-10));
            Assert.That(angularChangeA.X, Is.Not.EqualTo(0d).Within(1e-10));
            Assert.That(angularChangeA.Y, Is.Not.EqualTo(0d).Within(1e-10));
            Assert.That(result.BodyA.AngularVelocity, Is.Not.EqualTo(diagonalResult.BodyA.AngularVelocity));
            Assert.That(observedTorqueA.X, Is.EqualTo(expectedTorqueA.X).Within(1e-10));
            Assert.That(observedTorqueA.Y, Is.EqualTo(expectedTorqueA.Y).Within(1e-10));
            Assert.That(observedTorqueA.Z, Is.EqualTo(expectedTorqueA.Z).Within(1e-10));
            Assert.That(observedTorqueB.X, Is.EqualTo(expectedTorqueB.X).Within(1e-10));
            Assert.That(observedTorqueB.Y, Is.EqualTo(expectedTorqueB.Y).Within(1e-10));
            Assert.That(observedTorqueB.Z, Is.EqualTo(expectedTorqueB.Z).Within(1e-10));
        });
    }

    [Test]
    public void Resolve_RotatedFullSymmetricInertia_MapsContactTorqueThroughBodyFrames()
    {
        var orientationA = new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d));
        var orientationB = new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d);
        var positionA = new Vector3d(-0.5d, 0.1d, -0.2d);
        var positionB = new Vector3d(0.5d, -0.2d, 0.3d);
        var a = new RigidBodyState("a",
            new Pose3d(positionA, orientationA), Vector3d.Zero, Vector3d.Zero, 3, 0.3d);
        var b = new RigidBodyState("b",
            new Pose3d(positionB, orientationB), new Vector3d(-2d, 0d, 0d), Vector3d.Zero, 3, 0.3d);
        var point = new Vector3d(0.1d, 0.8d, 0.6d);
        var normal = new Vector3d(1d, 0d, 0d);
        var contact = new ContactObservation("rotated-full-tensor", "a", "b", point,
            normal, new Vector3d(-2d, 0d, 0d), -0.01d, true, 3, 0.3d);
        var inertiaA = new SymmetricInertiaTensor(2d, 3d, 5d, 0.2d, 0.1d, -0.15d);
        var inertiaB = new SymmetricInertiaTensor(7d, 11d, 13d, -0.3d, 0.2d, 0.1d);

        var result = ContactAngularImpulseResolver.Resolve(
            contact, a, 2d, inertiaA, b, 4d, inertiaB);
        var normalImpulse = result.Contact.NormalImpulseNewtonSeconds
            ?? throw new InvalidOperationException("The resolver must report the applied normal impulse.");
        var relativeVelocity = result.Contact.RelativeVelocity
            ?? throw new InvalidOperationException("The resolver must report relative contact velocity.");

        var angularChangeAWorld = result.BodyA.AngularVelocity - a.AngularVelocity;
        var angularChangeBWorld = result.BodyB.AngularVelocity - b.AngularVelocity;
        var angularChangeABody = orientationA.Conjugate().Rotate(angularChangeAWorld);
        var angularChangeBBody = orientationB.Conjugate().Rotate(angularChangeBWorld);
        var impulseWorld = normal * normalImpulse;
        var expectedTorqueABody = orientationA.Conjugate().Rotate(
            (point - positionA).Cross(-impulseWorld));
        var expectedTorqueBBody = orientationB.Conjugate().Rotate(
            (point - positionB).Cross(impulseWorld));

        Assert.Multiple(() =>
        {
            Assert.That(normalImpulse, Is.GreaterThan(0d));
            Assert.That(relativeVelocity.Dot(normal),
                Is.EqualTo(0d).Within(1e-10));
            var observedTorqueABody = inertiaA.Multiply(angularChangeABody);
            var observedTorqueBBody = inertiaB.Multiply(angularChangeBBody);
            Assert.That(observedTorqueABody.X, Is.EqualTo(expectedTorqueABody.X).Within(1e-10));
            Assert.That(observedTorqueABody.Y, Is.EqualTo(expectedTorqueABody.Y).Within(1e-10));
            Assert.That(observedTorqueABody.Z, Is.EqualTo(expectedTorqueABody.Z).Within(1e-10));
            Assert.That(observedTorqueBBody.X, Is.EqualTo(expectedTorqueBBody.X).Within(1e-10));
            Assert.That(observedTorqueBBody.Y, Is.EqualTo(expectedTorqueBBody.Y).Within(1e-10));
            Assert.That(observedTorqueBBody.Z, Is.EqualTo(expectedTorqueBBody.Z).Within(1e-10));
        });
    }

    [Test]
    public void Resolve_SeparatingBodies_DoesNotApplyImpulse()
    {
        var a = Body("a", new Vector3d(-1d, 0d, 0d));
        var b = Body("b", new Vector3d(1d, 0d, 0d));

        var result = ContactAngularImpulseResolver.Resolve(
            Contact(), a, 1d, UnitInertia(), b, 1d, UnitInertia());

        Assert.That(result.Contact.NormalImpulseNewtonSeconds, Is.EqualTo(0d));
        Assert.That(result.BodyA.AngularVelocity, Is.EqualTo(a.AngularVelocity));
        Assert.That(result.BodyB.AngularVelocity, Is.EqualTo(b.AngularVelocity));
    }

    [Test]
    public void Resolve_RejectsInvalidMassAndMismatchedIdentity()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 0d, 0d));
        var wrong = Body("wrong", Vector3d.Zero);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ContactAngularImpulseResolver.Resolve(Contact(), a, 0d, UnitInertia(), b, 1d, UnitInertia()));
            Assert.Throws<ArgumentException>(() =>
                ContactAngularImpulseResolver.Resolve(Contact(), wrong, 1d, UnitInertia(), b, 1d, UnitInertia()));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ContactAngularImpulseResolver.Resolve(Contact(), a, 1d, UnitInertia(), b, 1d, UnitInertia(), restitution: 1.1d));
        });
    }

    private static ContactObservation Contact() =>
        new("a-b", "a", "b", new Vector3d(0d, 1d, 0d),
            new Vector3d(1d, 0d, 0d), new Vector3d(-2d, 0d, 0d),
            -0.1d, true, 3, 0.3d);

    private static RigidBodyState Body(string id, Vector3d velocity) =>
        new(id, new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            velocity, Vector3d.Zero, 2, 0.2d);

    private static DiagonalInertia UnitInertia() => new(1d, 1d, 1d);
}
