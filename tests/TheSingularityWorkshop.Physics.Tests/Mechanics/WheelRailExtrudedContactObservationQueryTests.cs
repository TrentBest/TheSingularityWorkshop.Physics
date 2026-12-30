using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class WheelRailExtrudedContactObservationQueryTests
{
    private static Vector2d P(double x, double y) => new(x, y);

    private static WheelRailClosedMaterialRegion2D Rectangle(double left, double bottom, double right, double top) =>
        new([P(left, bottom), P(right, bottom), P(right, top), P(left, top)],
            P((left + right) / 2d, (bottom + top) / 2d));

    private static WheelRailExtrudedMaterialRegion3D Prism(WheelRailClosedMaterialRegion2D region) =>
        new(region, new WheelRailLongitudinalExtent(0d, 2d));

    private static TrackLocalFrame Frame() => new(
        new Vector3d(0d, 0d, 0d),
        new Vector3d(1d, 0d, 0d),
        new Vector3d(0d, 0d, 1d),
        new Vector3d(0d, -1d, 0d));

    private static RigidBodyState Body(
        string id,
        Vector3d position,
        Vector3d linearVelocity,
        Vector3d angularVelocity,
        long step = 4,
        double time = 0.4d) =>
        new(id, new Pose3d(position, Quaterniond.Identity),
            linearVelocity, angularVelocity, step, time);

    [Test]
    public void Evaluate_TransformsWitnessAndBuildsContactPointRelativeVelocity()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d));
        var rail = Prism(Rectangle(1d, 0d, 2d, 1d));
        var wheelBody = Body("wheel", new Vector3d(0d, -1d, 0.5d),
            new Vector3d(1d, 0d, 0d), new Vector3d(0d, 0d, 1d));
        var railBody = Body("rail", new Vector3d(1d, -1d, 0.5d),
            Vector3d.Zero, Vector3d.Zero);

        var result = WheelRailExtrudedContactObservationQuery.Evaluate(
            "wheel-rail-side", wheel, 1, rail, 3, P(1d, 0.5d), 1d,
            Frame(), wheelBody, railBody);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedContactObservationStatus.Valid));
        Assert.That(result.Geometry.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.Valid));
        Assert.That(result.Contact, Is.Not.Null);
        var contact = result.Contact!.Value;
        Assert.Multiple(() =>
        {
            Assert.That(contact.IsValid, Is.True);
            Assert.That(contact.ContactId, Is.EqualTo("wheel-rail-side"));
            Assert.That(contact.BodyAId, Is.EqualTo("wheel"));
            Assert.That(contact.BodyBId, Is.EqualTo("rail"));
            Assert.That(contact.Point, Is.EqualTo(new Vector3d(1d, -1d, 0.5d)));
            Assert.That(contact.NormalFromAToB, Is.EqualTo(new Vector3d(0d, -1d, 0d)));
            Assert.That(contact.RelativeVelocity, Is.EqualTo(new Vector3d(-1d, -1d, 0d)));
            Assert.That(contact.SignedSeparation, Is.EqualTo(0d));
            Assert.That(contact.IsActive, Is.True);
            Assert.That(contact.StepIndex, Is.EqualTo(4));
            Assert.That(contact.ElapsedTime, Is.EqualTo(0.4d));
            Assert.That(contact.NormalForceNewtons, Is.Null);
            Assert.That(contact.NormalImpulseNewtonSeconds, Is.Null);
        });
    }

    [Test]
    public void Evaluate_ReturnsNoObservationWhenSelectedGeometryIsUnavailable()
    {
        var wheel = Prism(Rectangle(0d, 0d, 1d, 1d));
        var separatedRail = Prism(Rectangle(1.1d, 0d, 2.1d, 1d));
        var wheelBody = Body("wheel", Vector3d.Zero, Vector3d.Zero, Vector3d.Zero);
        var railBody = Body("rail", Vector3d.Zero, Vector3d.Zero, Vector3d.Zero);

        var result = WheelRailExtrudedContactObservationQuery.Evaluate(
            "not-touching", wheel, 1, separatedRail, 3, P(1d, 0.5d), 1d,
            Frame(), wheelBody, railBody);

        Assert.That(result.Status, Is.EqualTo(WheelRailExtrudedContactObservationStatus.GeometryUnavailable));
        Assert.That(result.Geometry.Status, Is.EqualTo(WheelRailExtrudedMaterialContactNormalStatus.CrossSectionsNotBoundaryTouching));
        Assert.That(result.Contact, Is.Null);
    }

    [Test]
    public void Evaluate_RejectsBodySnapshotsFromDifferentLogicalStepsOrTimes()
    {
        var wheel = Body("wheel", Vector3d.Zero, Vector3d.Zero, Vector3d.Zero);
        var wrongStep = Body("rail", Vector3d.Zero, Vector3d.Zero, Vector3d.Zero, step: 5);

        Assert.Throws<ArgumentException>(() =>
            WheelRailExtrudedContactObservationQuery.Evaluate(
                "time-mismatch", Prism(Rectangle(0d, 0d, 1d, 1d)), 1,
                Prism(Rectangle(1d, 0d, 2d, 1d)), 3, P(1d, 0.5d), 1d,
                Frame(), wheel, wrongStep));
    }

    [Test]
    public void Evaluate_RejectsNonFiniteBodyVelocity()
    {
        var wheel = Body("wheel", Vector3d.Zero,
            new Vector3d(double.NaN, 0d, 0d), Vector3d.Zero);
        var rail = Body("rail", Vector3d.Zero, Vector3d.Zero, Vector3d.Zero);

        Assert.Throws<ArgumentException>(() =>
            WheelRailExtrudedContactObservationQuery.Evaluate(
                "invalid-state", Prism(Rectangle(0d, 0d, 1d, 1d)), 1,
                Prism(Rectangle(1d, 0d, 2d, 1d)), 3, P(1d, 0.5d), 1d,
                Frame(), wheel, rail));
    }

    [Test]
    public void Evaluate_ProducesObservationAcceptedByExistingInertiaAwareSingleContactSolver()
    {
        var wheelBody = Body("wheel", new Vector3d(0d, -1d, 0.5d),
            new Vector3d(0d, -2d, 0d), new Vector3d(0d, 0d, 1d));
        var railBody = Body("rail", new Vector3d(1d, -1d, 0.5d),
            Vector3d.Zero, Vector3d.Zero);
        var observation = WheelRailExtrudedContactObservationQuery.Evaluate(
            "wheel-rail-side",
            Prism(Rectangle(0d, 0d, 1d, 1d)), 1,
            Prism(Rectangle(1d, 0d, 2d, 1d)), 3,
            P(1d, 0.5d), 1d, Frame(), wheelBody, railBody);

        Assert.That(observation.Contact, Is.Not.Null);
        var friction = new ContactFrictionDefinition(
            Property(ContactFrictionDefinition.StaticCoefficientPropertyId, 0.5d),
            Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.3d));

        var response = CoupledContactImpulseResolver.Resolve(
            observation.Contact!.Value,
            wheelBody, 2d, new DiagonalInertia(1d, 1d, 1d),
            railBody, 10d, new DiagonalInertia(1d, 1d, 1d),
            friction);

        Assert.Multiple(() =>
        {
            Assert.That(response.Status, Is.EqualTo(CoupledContactSolveStatus.Success));
            Assert.That(response.ImpulseCoordinatesNewtonSeconds.X, Is.GreaterThan(0d));
            Assert.That(response.BodyA, Is.Not.Null);
            Assert.That(response.BodyB, Is.Not.Null);
            Assert.That(response.Contact!.Value.NormalImpulseNewtonSeconds, Is.GreaterThan(0d));
        });
    }

    private static MaterialPropertyDefinition Property(string propertyId, double value) =>
        new("illustrative-wheel-rail", propertyId, value, "1",
            PropertyEvidenceStatus.Illustrative, "wheel-rail-contact-observation-tests",
            "1", "declared-test-domain", "1", 0d, 2d,
            "Illustrative test coefficient; not measured wheel/rail material data.");

}
