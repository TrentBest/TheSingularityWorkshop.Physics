using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class ContactFrictionImpulseResolverTests
{
    [Test]
    public void Resolve_WithinStaticLimit_RemovesTangentialSlip()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 1d, 0d));

        var result = Resolve(a, b, Friction(staticValue: 1d, dynamicValue: 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(result.FrictionRegime, Is.EqualTo(ContactFrictionRegime.Static));
            Assert.That(result.Contact.NormalImpulseNewtonSeconds, Is.EqualTo(0.5d).Within(1e-12));
            Assert.That(result.TangentialImpulseNewtonSeconds, Is.EqualTo(0.5d).Within(1e-12));
            Assert.That(result.Contact.RelativeVelocity.Y, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.Contact.RelativeVelocity.X, Is.EqualTo(0d).Within(1e-12));
        });
    }

    [Test]
    public void Resolve_AboveStaticLimit_CapsImpulseAtDynamicCoulombLimit()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 4d, 0d));

        var result = Resolve(a, b, Friction(staticValue: 1d, dynamicValue: 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(result.FrictionRegime, Is.EqualTo(ContactFrictionRegime.Dynamic));
            Assert.That(result.Contact.NormalImpulseNewtonSeconds, Is.EqualTo(0.5d).Within(1e-12));
            Assert.That(result.TangentialImpulseNewtonSeconds, Is.EqualTo(0.25d).Within(1e-12));
            Assert.That(result.Contact.RelativeVelocity.Y, Is.EqualTo(3.5d).Within(1e-12));
        });
    }

    [Test]
    public void Resolve_SeparatingBodies_DoesNotInventNormalSupportOrFriction()
    {
        var a = Body("a", new Vector3d(-1d, 0d, 0d));
        var b = Body("b", new Vector3d(1d, 4d, 0d));

        var result = Resolve(a, b, Friction(staticValue: 1d, dynamicValue: 0.5d));

        Assert.Multiple(() =>
        {
            Assert.That(result.FrictionRegime, Is.EqualTo(ContactFrictionRegime.None));
            Assert.That(result.TangentialImpulseNewtonSeconds, Is.EqualTo(0d));
            Assert.That(result.Contact.NormalImpulseNewtonSeconds, Is.EqualTo(0d));
            Assert.That(result.BodyA.LinearVelocity, Is.EqualTo(a.LinearVelocity));
            Assert.That(result.BodyB.LinearVelocity, Is.EqualTo(b.LinearVelocity));
        });
    }

    [Test]
    public void Resolve_ZeroDynamicCoefficient_AppliesNoDynamicFrictionImpulse()
    {
        var a = Body("a", new Vector3d(1d, 0d, 0d));
        var b = Body("b", new Vector3d(-1d, 4d, 0d));

        var result = Resolve(a, b, Friction(staticValue: 1d, dynamicValue: 0d));

        Assert.Multiple(() =>
        {
            Assert.That(result.FrictionRegime, Is.EqualTo(ContactFrictionRegime.Dynamic));
            Assert.That(result.TangentialImpulseNewtonSeconds, Is.EqualTo(0d));
            Assert.That(result.Contact.RelativeVelocity.Y, Is.EqualTo(4d));
        });
    }

    [Test]
    public void FrictionDefinition_RejectsMismatchedMaterialAndInvalidEvidence()
    {
        var staticCoefficient = Property(
            "material-a", ContactFrictionDefinition.StaticCoefficientPropertyId, 0.8d);
        var wrongMaterial = Property(
            "material-b", ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.4d);
        var wrongUnit = Property(
            "material-a", ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.4d, unit: "percent");

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentException>(() =>
                new ContactFrictionDefinition(staticCoefficient, wrongMaterial));
            Assert.Throws<ArgumentException>(() =>
                new ContactFrictionDefinition(staticCoefficient, wrongUnit));
            Assert.Throws<ArgumentException>(() =>
                new ContactFrictionDefinition(
                    staticCoefficient,
                    Property("material-a", ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.9d)));
        });
    }

    [Test]
    public void Resolve_OffCentreFrictionImpulse_PreservesTotalLinearAndAngularMomentum()
    {
        var inertia = new DiagonalInertia(2d, 3d, 4d);
        var bodyA = Body("a", new Vector3d(1d, 0d, 0d));
        var bodyB = Body("b", new Vector3d(-1d, 4d, 0d));
        var contact = new ContactObservation(
            "off-centre", "a", "b",
            new Vector3d(0d, 0d, 1d),
            new Vector3d(1d, 0d, 0d),
            new Vector3d(-2d, 4d, 0d),
            -0.1d, true, 3, 0.3d);

        var result = ContactFrictionImpulseResolver.Resolve(
            contact, bodyA, 2d, inertia, bodyB, 3d, inertia,
            Friction(staticValue: 1d, dynamicValue: 0.5d));

        var initialLinearMomentum = (bodyA.LinearVelocity * 2d) + (bodyB.LinearVelocity * 3d);
        var finalLinearMomentum =
            (result.BodyA.LinearVelocity * 2d) + (result.BodyB.LinearVelocity * 3d);
        var finalAngularMomentum = new Vector3d(
            inertia.Ixx * result.BodyA.AngularVelocity.X + inertia.Ixx * result.BodyB.AngularVelocity.X,
            inertia.Iyy * result.BodyA.AngularVelocity.Y + inertia.Iyy * result.BodyB.AngularVelocity.Y,
            inertia.Izz * result.BodyA.AngularVelocity.Z + inertia.Izz * result.BodyB.AngularVelocity.Z);

        Assert.Multiple(() =>
        {
            Assert.That(result.FrictionRegime, Is.EqualTo(ContactFrictionRegime.Dynamic));
            Assert.That(result.TangentialImpulseNewtonSeconds, Is.GreaterThan(0d));
            Assert.That(finalLinearMomentum.X, Is.EqualTo(initialLinearMomentum.X).Within(1e-12));
            Assert.That(finalLinearMomentum.Y, Is.EqualTo(initialLinearMomentum.Y).Within(1e-12));
            Assert.That(finalLinearMomentum.Z, Is.EqualTo(initialLinearMomentum.Z).Within(1e-12));
            Assert.That(finalAngularMomentum.X, Is.EqualTo(0d).Within(1e-12));
            Assert.That(finalAngularMomentum.Y, Is.EqualTo(0d).Within(1e-12));
            Assert.That(finalAngularMomentum.Z, Is.EqualTo(0d).Within(1e-12));
        });
    }

    private static ContactFrictionImpulseResolver.Result Resolve(
        RigidBodyState a,
        RigidBodyState b,
        ContactFrictionDefinition friction) =>
        ContactFrictionImpulseResolver.Resolve(
            Contact(), a, 1d, UnitInertia(), b, 1d, UnitInertia(), friction);

    private static ContactObservation Contact() =>
        new("a-b", "a", "b", new Vector3d(0d, 1d, 0d),
            new Vector3d(1d, 0d, 0d), new Vector3d(-2d, 1d, 0d),
            -0.1d, true, 3, 0.3d);

    private static RigidBodyState Body(string id, Vector3d velocity) =>
        new(id, new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            velocity, Vector3d.Zero, 2, 0.2d);

    private static DiagonalInertia UnitInertia() => new(1d, 1d, 1d);

    private static ContactFrictionDefinition Friction(double staticValue, double dynamicValue) =>
        new(
            Property("paint-film", ContactFrictionDefinition.StaticCoefficientPropertyId, staticValue),
            Property("paint-film", ContactFrictionDefinition.DynamicCoefficientPropertyId, dynamicValue));

    private static MaterialPropertyDefinition Property(
        string materialId,
        string propertyId,
        double value,
        string unit = "1") =>
        new(
            materialId, propertyId, value, unit, PropertyEvidenceStatus.Illustrative,
            "friction-fixture", "1", "declared-contact-domain", "1",
            0d, 2d, "Illustrative test fixture only; not measured material data.");
}
