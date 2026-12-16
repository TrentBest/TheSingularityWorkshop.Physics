using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Applies an inertia-aware, frictionless normal impulse at one active contact point.</summary>
/// <remarks>
/// This single-contact response includes the angular contribution of a body-frame
/// symmetric positive-definite inertia operator. Contact-point velocity includes both
/// linear and angular motion. Diagonal principal moments and full symmetric tensors with
/// products of inertia are supported; friction, positional correction, and coupled
/// contacts are not modeled.
/// The operation is instantaneous and does not advance logical time.
/// </remarks>
public static class ContactAngularImpulseResolver
{
    /// <summary>Resolved contact and immutable body snapshots after the normal impulse.</summary>
    public sealed record Result(
        ContactObservation Contact,
        RigidBodyState BodyA,
        RigidBodyState BodyB);

    /// <summary>
    /// Resolves one active contact using linear mass and a body-local inertia operator.
    /// The contact normal points from body A toward body B. The impulse is equal and
    /// opposite, and its moment arms are measured from each body origin to the
    /// supplied world-frame contact point.
    /// </summary>
    public static Result Resolve(
        ContactObservation contact,
        RigidBodyState bodyA,
        double massA,
        IRigidBodyInertia inertiaA,
        RigidBodyState bodyB,
        double massB,
        IRigidBodyInertia inertiaB,
        double restitution = 0d)
    {
        if (!contact.IsValid)
            throw new ArgumentException("A valid contact observation is required.", nameof(contact));
        if (!contact.IsActive)
            throw new ArgumentException("Only an active contact can be resolved.", nameof(contact));
        ValidateBody(bodyA, massA, inertiaA, nameof(bodyA), nameof(massA), nameof(inertiaA));
        ValidateBody(bodyB, massB, inertiaB, nameof(bodyB), nameof(massB), nameof(inertiaB));
        if (!string.Equals(contact.BodyAId, bodyA.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("Body A does not match the contact identity.", nameof(bodyA));
        if (!string.Equals(contact.BodyBId, bodyB.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("Body B does not match the contact identity.", nameof(bodyB));
        if (!double.IsFinite(restitution) || restitution < 0d || restitution > 1d)
            throw new ArgumentOutOfRangeException(nameof(restitution), "Restitution must be finite and within [0, 1].");

        var inverseMassA = 1d / massA;
        var inverseMassB = 1d / massB;
        var offsetA = contact.Point - bodyA.Pose.Position;
        var offsetB = contact.Point - bodyB.Pose.Position;
        var normal = contact.NormalFromAToB;

        var relativeContactVelocity = ContactPointVelocity(bodyB, offsetB) -
            ContactPointVelocity(bodyA, offsetA);
        var normalSpeed = relativeContactVelocity.Dot(normal);

        var angularNormalA = offsetA.Cross(normal);
        var angularNormalB = offsetB.Cross(normal);
        var inverseInertiaNormalA = ApplyInverseInertiaWorld(bodyA, inertiaA, angularNormalA);
        var inverseInertiaNormalB = ApplyInverseInertiaWorld(bodyB, inertiaB, angularNormalB);

        var effectiveInverseMass =
            inverseMassA +
            inverseMassB +
            angularNormalA.Dot(inverseInertiaNormalA) +
            angularNormalB.Dot(inverseInertiaNormalB);

        if (!double.IsFinite(effectiveInverseMass) || effectiveInverseMass <= 0d)
            throw new ArithmeticException("The effective inverse mass must be finite and positive.");

        var impulseMagnitude = 0d;
        if (contact.SignedSeparation <= 0d && normalSpeed < 0d)
        {
            impulseMagnitude = -((1d + restitution) * normalSpeed) / effectiveInverseMass;
            if (!double.IsFinite(impulseMagnitude) || impulseMagnitude < 0d)
                throw new OverflowException("The angular contact impulse is not finite and non-negative.");
        }

        var impulse = normal * impulseMagnitude;
        var velocityA = bodyA.LinearVelocity - (impulse * inverseMassA);
        var velocityB = bodyB.LinearVelocity + (impulse * inverseMassB);
        var angularVelocityA = bodyA.AngularVelocity -
            (ApplyInverseInertiaWorld(bodyA, inertiaA, angularNormalA) * impulseMagnitude);
        var angularVelocityB = bodyB.AngularVelocity +
            (ApplyInverseInertiaWorld(bodyB, inertiaB, angularNormalB) * impulseMagnitude);

        if (!IsFinite(velocityA) || !IsFinite(velocityB) ||
            !IsFinite(angularVelocityA) || !IsFinite(angularVelocityB))
            throw new OverflowException("Contact response produced a non-finite body velocity.");

        var achievedA = new RigidBodyState(
            bodyA.BodyId, bodyA.Pose, velocityA, angularVelocityA,
            contact.StepIndex, contact.ElapsedTime);
        var achievedB = new RigidBodyState(
            bodyB.BodyId, bodyB.Pose, velocityB, angularVelocityB,
            contact.StepIndex, contact.ElapsedTime);

        var achievedRelativeContactVelocity =
            ContactPointVelocity(achievedB, offsetB) -
            ContactPointVelocity(achievedA, offsetA);

        var resolvedContact = new ContactObservation(
            contact.ContactId,
            contact.BodyAId,
            contact.BodyBId,
            contact.Point,
            contact.NormalFromAToB,
            achievedRelativeContactVelocity,
            contact.SignedSeparation,
            contact.IsActive,
            contact.StepIndex,
            contact.ElapsedTime,
            contact.NormalForceNewtons,
            impulseMagnitude);

        return new Result(resolvedContact, achievedA, achievedB);
    }

    private static Vector3d ContactPointVelocity(RigidBodyState body, Vector3d offsetWorld) =>
        body.LinearVelocity + body.AngularVelocity.Cross(offsetWorld);

    private static Vector3d ApplyInverseInertiaWorld(
        RigidBodyState body,
        IRigidBodyInertia inertia,
        Vector3d worldAngularImpulse)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var bodyAngularImpulse = orientation.Conjugate().Rotate(worldAngularImpulse);
        var bodyAngularVelocityChange = inertia.Solve(bodyAngularImpulse);
        return orientation.Rotate(bodyAngularVelocityChange);
    }

    private static void ValidateBody(
        RigidBodyState body,
        double mass,
        IRigidBodyInertia? inertia,
        string bodyParameter,
        string massParameter,
        string inertiaParameter)
    {
        if (!body.IsValid)
            throw new ArgumentException("A valid body state is required.", bodyParameter);
        if (!IsFinite(body.LinearVelocity) || !IsFinite(body.AngularVelocity))
            throw new ArgumentException("Body velocities must be finite.", bodyParameter);
        if (!double.IsFinite(mass) || mass <= 0d)
            throw new ArgumentOutOfRangeException(massParameter, "Mass must be positive and finite.");
        ArgumentNullException.ThrowIfNull(inertia, inertiaParameter);
    }

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
