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