using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class CoupledContactConservationTests
{
    [Test]
    public void Resolve_OffCentreAnisotropicContact_PreservesTotalAngularMomentumAndDoesNotAddKineticEnergy()
    {
        var inertiaA = (X: 2d, Y: 3d, Z: 5d);
        var inertiaB = (X: 7d, Y: 11d, Z: 13d);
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
        var contact = new ContactObservation("anisotropic", "a", "b", point, normal,
            relative, -0.01d, true, 3, 0.3d);
        const double massA = 2d;
        const double massB = 4d;
        var friction = new ContactFrictionDefinition(
            Property(ContactFrictionDefinition.StaticCoefficientPropertyId, 0.2d),
            Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.1d));

        var result = CoupledContactImpulseResolver.Resolve(
            contact, a, massA, new DiagonalInertia(inertiaA.X, inertiaA.Y, inertiaA.Z),
            b, massB, new DiagonalInertia(inertiaB.X, inertiaB.Y, inertiaB.Z), friction);

        Assert.That(result.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
        var finalA = result.BodyA!.Value;
        var finalB = result.BodyB!.Value;
        var initialAngularMomentum = AngularMomentum(a, massA, inertiaA) + AngularMomentum(b, massB, inertiaB);
        var finalAngularMomentum = AngularMomentum(finalA, massA, inertiaA) + AngularMomentum(finalB, massB, inertiaB);
        var initialEnergy = KineticEnergy(a, massA, inertiaA) + KineticEnergy(b, massB, inertiaB);
        var finalEnergy = KineticEnergy(finalA, massA, inertiaA) + KineticEnergy(finalB, massB, inertiaB);

        Assert.Multiple(() =>
        {
            Assert.That(finalAngularMomentum.X, Is.EqualTo(initialAngularMomentum.X).Within(2e-9));
            Assert.That(finalAngularMomentum.Y, Is.EqualTo(initialAngularMomentum.Y).Within(2e-9));
            Assert.That(finalAngularMomentum.Z, Is.EqualTo(initialAngularMomentum.Z).Within(2e-9));
            Assert.That(finalEnergy, Is.LessThanOrEqualTo(initialEnergy + 2e-9));
        });
    }

    [Test]
    public void Resolve_CentralIsotropicRestitution_MeetsNormalTargetWithoutIncreasingKineticEnergy()
    {
        var a = new RigidBodyState("a",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            new Vector3d(1d, 0d, 0d), Vector3d.Zero, 3, 0.3d);
        var b = new RigidBodyState("b",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            new Vector3d(-1d, 0.2d, 0d), Vector3d.Zero, 3, 0.3d);
        var contact = new ContactObservation("restitution", "a", "b",
            Vector3d.Zero, new Vector3d(1d, 0d, 0d),
            new Vector3d(-2d, 0.2d, 0d), -0.01d, true, 3, 0.3d);
        var friction = new ContactFrictionDefinition(
            Property(ContactFrictionDefinition.StaticCoefficientPropertyId, 1d),
            Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.5d));

        var result = CoupledContactImpulseResolver.Resolve(
            contact, a, 1d, new DiagonalInertia(1d, 1d, 1d),
            b, 1d, new DiagonalInertia(1d, 1d, 1d), friction, restitution: 0.5d);

        var finalA = result.BodyA!.Value;
        var finalB = result.BodyB!.Value;
        var initialEnergy = KineticEnergy(a, 1d, (1d, 1d, 1d)) +
            KineticEnergy(b, 1d, (1d, 1d, 1d));
        var finalEnergy = KineticEnergy(finalA, 1d, (1d, 1d, 1d)) +
            KineticEnergy(finalB, 1d, (1d, 1d, 1d));
        var finalRelative = finalB.LinearVelocity - finalA.LinearVelocity;

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
            Assert.That(result.FrictionRegime, Is.EqualTo(CoupledContactFrictionRegime.Static));
            Assert.That(finalRelative.X, Is.EqualTo(1d).Within(1e-10));
            Assert.That(finalRelative.Y, Is.EqualTo(0d).Within(1e-10));
            Assert.That(finalEnergy, Is.LessThanOrEqualTo(initialEnergy + 1e-10));
        });
    }

    [Test]
    public void Resolve_CentralIsotropicDynamicRestitution_MeetsNormalTargetWithoutIncreasingKineticEnergy()
    {
        var a = new RigidBodyState("a",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            new Vector3d(1d, 0d, 0d), Vector3d.Zero, 3, 0.3d);
        var b = new RigidBodyState("b",
            new Pose3d(Vector3d.Zero, Quaterniond.Identity),
            new Vector3d(-1d, 4d, 0d), Vector3d.Zero, 3, 0.3d);
        var contact = new ContactObservation("dynamic-restitution", "a", "b",
            Vector3d.Zero, new Vector3d(1d, 0d, 0d),
            new Vector3d(-2d, 4d, 0d), -0.01d, true, 3, 0.3d);
        var friction = new ContactFrictionDefinition(
            Property(ContactFrictionDefinition.StaticCoefficientPropertyId, 0.2d),
            Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.1d));

        var result = CoupledContactImpulseResolver.Resolve(
            contact, a, 1d, new DiagonalInertia(1d, 1d, 1d),
            b, 1d, new DiagonalInertia(1d, 1d, 1d), friction, restitution: 0.5d);

        var finalA = result.BodyA!.Value;
        var finalB = result.BodyB!.Value;
        var initialEnergy = KineticEnergy(a, 1d, (1d, 1d, 1d)) +
            KineticEnergy(b, 1d, (1d, 1d, 1d));
        var finalEnergy = KineticEnergy(finalA, 1d, (1d, 1d, 1d)) +
            KineticEnergy(finalB, 1d, (1d, 1d, 1d));
        var finalRelative = finalB.LinearVelocity - finalA.LinearVelocity;
        var impulse = result.ImpulseCoordinatesNewtonSeconds;

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
            Assert.That(result.FrictionRegime, Is.EqualTo(CoupledContactFrictionRegime.Dynamic));
            // The cone-constrained maximum-dissipation solution may exceed the
            // restitution target when sliding friction couples into the normal solve.
            Assert.That(finalRelative.X, Is.GreaterThanOrEqualTo(1d - 1e-9));
            Assert.That(Math.Sqrt(impulse.Y * impulse.Y + impulse.Z * impulse.Z),
                Is.EqualTo(0.1d * impulse.X).Within(1e-8));
            Assert.That(finalEnergy, Is.LessThanOrEqualTo(initialEnergy + 1e-9));
        });
    }

    private static Vector3d AngularMomentum(
        RigidBodyState body, double mass, (double X, double Y, double Z) inertia)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var localOmega = orientation.Conjugate().Rotate(body.AngularVelocity);
        var localSpin = new Vector3d(
            inertia.X * localOmega.X,
            inertia.Y * localOmega.Y,
            inertia.Z * localOmega.Z);
        return body.Pose.Position.Cross(body.LinearVelocity * mass) + orientation.Rotate(localSpin);
    }

    private static double KineticEnergy(
        RigidBodyState body, double mass, (double X, double Y, double Z) inertia)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var localOmega = orientation.Conjugate().Rotate(body.AngularVelocity);
        var spin = new Vector3d(
            inertia.X * localOmega.X,
            inertia.Y * localOmega.Y,
            inertia.Z * localOmega.Z);
        return 0.5d * mass * body.LinearVelocity.Dot(body.LinearVelocity) +
            0.5d * body.AngularVelocity.Dot(orientation.Rotate(spin));
    }

    private static MaterialPropertyDefinition Property(string propertyId, double value) =>
        new("illustrative-contact", propertyId, value, "1", PropertyEvidenceStatus.Illustrative,
            "coupled-friction-conservation-tests", "1", "declared-test-domain", "1",
            0d, 2d, "Illustrative fixture; not measured material data.");
}
