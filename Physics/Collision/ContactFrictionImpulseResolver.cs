using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Classifies the tangential response selected by the Coulomb friction limit.</summary>
public enum ContactFrictionRegime
{
    /// <summary>No tangential impulse was applied.</summary>
    None,
    /// <summary>The required impulse remained within the static friction limit.</summary>
    Static,
    /// <summary>The required impulse exceeded the static limit and was capped by dynamic friction.</summary>
    Dynamic
}

/// <summary>Applies a sequential single-contact normal and tangential impulse response.</summary>
/// <remarks>
/// The normal impulse is resolved first by <see cref="ContactAngularImpulseResolver"/>.
/// A tangential impulse is then calculated along the current slip direction and
/// limited by the Coulomb static/dynamic coefficients. This split response does not
/// solve normal/tangent coupling as one constraint system, multiple contacts,
/// rolling resistance, torsional friction, or full-tensor inertia.
/// </remarks>
public static class ContactFrictionImpulseResolver
{
    /// <summary>Resolved contact, body snapshots, and the tangential friction decision.</summary>
    /// <summary>Result of one sequential normal and tangential contact response.</summary>
    /// <param name="Contact">Contact observation with achieved relative velocity and normal impulse.</param>
    /// <param name="BodyA">Body A state after both impulses.</param>
    /// <param name="BodyB">Body B state after both impulses.</param>
    /// <param name="FrictionRegime">Static, dynamic, or no-friction regime selected.</param>
    /// <param name="TangentialImpulseNewtonSeconds">Applied tangential impulse magnitude.</param>
    public sealed record Result(
        ContactObservation Contact,
        RigidBodyState BodyA,
        RigidBodyState BodyB,
        ContactFrictionRegime FrictionRegime,
        double TangentialImpulseNewtonSeconds);

    /// <summary>
    /// Resolves one active contact using a provenance-bearing Coulomb friction profile.
    /// The material profile is an explicit model input; no coefficient is inferred.
    /// </summary>
    /// <summary>Resolves one contact using the supplied provenance-bearing Coulomb coefficients.</summary>
    /// <param name="contact">Active contact observation with a world-frame unit normal and point.</param>
    /// <param name="bodyA">Body A state.</param>
    /// <param name="massA">Body A mass in kilograms.</param>
    /// <param name="inertiaA">Body A diagonal principal inertia in kg·m².</param>
    /// <param name="bodyB">Body B state.</param>
    /// <param name="massB">Body B mass in kilograms.</param>
    /// <param name="inertiaB">Body B diagonal principal inertia in kg·m².</param>
    /// <param name="friction">Static/dynamic friction definition with material provenance.</param>
    /// <param name="restitution">Normal restitution coefficient in [0, 1].</param>
    /// <returns>The resolved contact and body snapshots plus the selected friction regime.</returns>
    public static Result Resolve(
        ContactObservation contact,
        RigidBodyState bodyA,
        double massA,
        DiagonalInertia inertiaA,
        RigidBodyState bodyB,
        double massB,
        DiagonalInertia inertiaB,
        ContactFrictionDefinition friction,
        double restitution = 0d)
    {
        ArgumentNullException.ThrowIfNull(friction);

        var normal = ContactAngularImpulseResolver.Resolve(
            contact, bodyA, massA, inertiaA, bodyB, massB, inertiaB, restitution);

        var resolvedA = normal.BodyA;
        var resolvedB = normal.BodyB;
        var normalImpulse = normal.Contact.NormalImpulseNewtonSeconds ?? 0d;
        var offsetA = contact.Point - resolvedA.Pose.Position;
        var offsetB = contact.Point - resolvedB.Pose.Position;
        var relativeVelocity = ContactPointVelocity(resolvedB, offsetB) -
            ContactPointVelocity(resolvedA, offsetA);
        var normalSpeed = relativeVelocity.Dot(contact.NormalFromAToB);
        var tangentialVelocity = relativeVelocity - (contact.NormalFromAToB * normalSpeed);
        var tangentialSpeed = tangentialVelocity.Magnitude;

        if (!double.IsFinite(tangentialSpeed))
            throw new OverflowException("Tangential contact speed is not finite.");

        if (normalImpulse <= 0d || tangentialSpeed <= 0d)
            return new Result(normal.Contact, resolvedA, resolvedB, ContactFrictionRegime.None, 0d);

        var tangentDirection = tangentialVelocity / tangentialSpeed;
        var angularTangentA = offsetA.Cross(tangentDirection);
        var angularTangentB = offsetB.Cross(tangentDirection);
        var inverseTangentA = ApplyInverseInertiaWorld(resolvedA, inertiaA, angularTangentA);
        var inverseTangentB = ApplyInverseInertiaWorld(resolvedB, inertiaB, angularTangentB);
        var effectiveInverseMass =
            (1d / massA) +
            (1d / massB) +
            angularTangentA.Dot(inverseTangentA) +
            angularTangentB.Dot(inverseTangentB);

        if (!double.IsFinite(effectiveInverseMass) || effectiveInverseMass <= 0d)
            throw new ArithmeticException("Tangential effective inverse mass must be finite and positive.");

        var requiredImpulse = tangentialSpeed / effectiveInverseMass;
        var staticLimit = friction.StaticCoefficient.Value * normalImpulse;
        var dynamicLimit = friction.DynamicCoefficient.Value * normalImpulse;
        if (!double.IsFinite(requiredImpulse) || requiredImpulse < 0d ||
            !double.IsFinite(staticLimit) || !double.IsFinite(dynamicLimit))
            throw new OverflowException("The required or limiting tangential impulse is not finite.");

        ContactFrictionRegime regime;
        double impulseMagnitude;
        if (requiredImpulse <= staticLimit)
        {
            regime = ContactFrictionRegime.Static;
            impulseMagnitude = requiredImpulse;
        }
        else
        {
            regime = ContactFrictionRegime.Dynamic;
            impulseMagnitude = Math.Min(requiredImpulse, dynamicLimit);
        }

        if (impulseMagnitude <= 0d)
            return new Result(normal.Contact, resolvedA, resolvedB, ContactFrictionRegime.None, 0d);

        var impulseOnB = tangentDirection * -impulseMagnitude;
        var velocityA = resolvedA.LinearVelocity - (impulseOnB * (1d / massA));
        var velocityB = resolvedB.LinearVelocity + (impulseOnB * (1d / massB));
        var angularVelocityA = resolvedA.AngularVelocity -
            (ApplyInverseInertiaWorld(resolvedA, inertiaA, offsetA.Cross(impulseOnB)));
        var angularVelocityB = resolvedB.AngularVelocity +
            (ApplyInverseInertiaWorld(resolvedB, inertiaB, offsetB.Cross(impulseOnB)));

        if (!IsFinite(velocityA) || !IsFinite(velocityB) ||
            !IsFinite(angularVelocityA) || !IsFinite(angularVelocityB))
            throw new OverflowException("Tangential contact response produced a non-finite body velocity.");

        var achievedA = new RigidBodyState(
            resolvedA.BodyId, resolvedA.Pose, velocityA, angularVelocityA,
            contact.StepIndex, contact.ElapsedTime);
        var achievedB = new RigidBodyState(
            resolvedB.BodyId, resolvedB.Pose, velocityB, angularVelocityB,
            contact.StepIndex, contact.ElapsedTime);
        var achievedRelativeVelocity = ContactPointVelocity(achievedB, offsetB) -
            ContactPointVelocity(achievedA, offsetA);

        var achievedContact = new ContactObservation(
            contact.ContactId, contact.BodyAId, contact.BodyBId,
            contact.Point, contact.NormalFromAToB, achievedRelativeVelocity,
            contact.SignedSeparation, contact.IsActive, contact.StepIndex,
            contact.ElapsedTime, normal.Contact.NormalForceNewtons,
            normalImpulse);

        return new Result(achievedContact, achievedA, achievedB, regime, impulseMagnitude);
    }

    private static Vector3d ContactPointVelocity(RigidBodyState body, Vector3d offsetWorld) =>
        body.LinearVelocity + body.AngularVelocity.Cross(offsetWorld);

    private static Vector3d ApplyInverseInertiaWorld(
        RigidBodyState body,
        DiagonalInertia inertia,
        Vector3d worldAngularImpulse)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var bodyAngularImpulse = orientation.Conjugate().Rotate(worldAngularImpulse);
        return orientation.Rotate(inertia.Solve(bodyAngularImpulse));
    }

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
