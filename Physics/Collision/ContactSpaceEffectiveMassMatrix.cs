using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>
/// Symmetric effective-mass operator for the three-dimensional impulse at one rigid-body contact.
/// </summary>
/// <remarks>
/// Coordinates are ordered normal, tangent-1, tangent-2. The operator maps an impulse
/// expressed in that basis to the resulting change in relative contact-point velocity.
/// It includes translational inverse mass and rotational response from each body's
/// body-local `IRigidBodyInertia` operator, including diagonal principal inertia or a
/// full symmetric positive-definite tensor with products of inertia. It is a mathematical primitive only: it does
/// not choose a unilateral normal impulse, a friction cone, or a multi-contact solve.
/// </remarks>
public sealed class ContactSpaceEffectiveMassMatrix
{
    /// <summary>Gets the unit contact normal from body A toward body B.</summary>
    public Vector3d Normal { get; }

    /// <summary>Gets the first deterministic unit tangent axis.</summary>
    public Vector3d Tangent1 { get; }

    /// <summary>Gets the second deterministic unit tangent axis.</summary>
    public Vector3d Tangent2 { get; }

    /// <summary>Gets the normal-normal effective inverse-mass coefficient.</summary>
    public double K00 { get; }

    /// <summary>Gets the normal/tangent-1 coefficient.</summary>
    public double K01 { get; }

    /// <summary>Gets the normal/tangent-2 coefficient.</summary>
    public double K02 { get; }

    /// <summary>Gets the tangent-1/tangent-1 coefficient.</summary>
    public double K11 { get; }

    /// <summary>Gets the tangent-1/tangent-2 coefficient.</summary>
    public double K12 { get; }

    /// <summary>Gets the tangent-2/tangent-2 coefficient.</summary>
    public double K22 { get; }

    private ContactSpaceEffectiveMassMatrix(
        Vector3d normal, Vector3d tangent1, Vector3d tangent2,
        double k00, double k01, double k02, double k11, double k12, double k22)
    {
        Normal = normal;
        Tangent1 = tangent1;
        Tangent2 = tangent2;
        K00 = k00;
        K01 = k01;
        K02 = k02;
        K11 = k11;
        K12 = k12;
        K22 = k22;
    }

    /// <summary>
    /// Builds the contact-space operator for one contact point.
    /// </summary>
    /// <param name="bodyA">Body A state.</param>
    /// <param name="massA">Body A mass in kilograms.</param>
    /// <param name="inertiaA">Body A body-frame inertia operator in kg·m².</param>
    /// <param name="bodyB">Body B state.</param>
    /// <param name="massB">Body B mass in kilograms.</param>
    /// <param name="inertiaB">Body B body-frame inertia operator in kg·m².</param>
    /// <param name="contactPointWorld">Contact point in world coordinates, in metres.</param>
    /// <param name="normalFromAToB">Unit normal from body A toward body B.</param>
    /// <returns>A symmetric positive-definite contact-space effective inverse-mass matrix.</returns>
    public static ContactSpaceEffectiveMassMatrix Create(
        RigidBodyState bodyA,
        double massA,
        IRigidBodyInertia inertiaA,
        RigidBodyState bodyB,
        double massB,
        IRigidBodyInertia inertiaB,
        Vector3d contactPointWorld,
        Vector3d normalFromAToB)
    {
        ValidateBody(bodyA, massA, inertiaA, nameof(bodyA), nameof(massA), nameof(inertiaA));
        ValidateBody(bodyB, massB, inertiaB, nameof(bodyB), nameof(massB), nameof(inertiaB));

        if (!IsFinite(contactPointWorld))
            throw new ArgumentException("The world-frame contact point must be finite.", nameof(contactPointWorld));
        if (!IsFinite(normalFromAToB) || normalFromAToB.Magnitude <= 0d)
            throw new ArgumentException("The contact normal must be finite and non-zero.", nameof(normalFromAToB));

        var normal = normalFromAToB.Normalized();
        var reference = LeastAlignedAxis(normal);
        var tangent1 = reference.Cross(normal).Normalized();
        var tangent2 = normal.Cross(tangent1).Normalized();
        var offsetA = contactPointWorld - bodyA.Pose.Position;
        var offsetB = contactPointWorld - bodyB.Pose.Position;

        var k00 = EffectiveInverseMass(bodyA, massA, inertiaA, offsetA, bodyB, massB, inertiaB, offsetB, normal, normal);
        var k01 = EffectiveInverseMass(bodyA, massA, inertiaA, offsetA, bodyB, massB, inertiaB, offsetB, normal, tangent1);
        var k02 = EffectiveInverseMass(bodyA, massA, inertiaA, offsetA, bodyB, massB, inertiaB, offsetB, normal, tangent2);
        var k11 = EffectiveInverseMass(bodyA, massA, inertiaA, offsetA, bodyB, massB, inertiaB, offsetB, tangent1, tangent1);
        var k12 = EffectiveInverseMass(bodyA, massA, inertiaA, offsetA, bodyB, massB, inertiaB, offsetB, tangent1, tangent2);
        var k22 = EffectiveInverseMass(bodyA, massA, inertiaA, offsetA, bodyB, massB, inertiaB, offsetB, tangent2, tangent2);

        if (!double.IsFinite(k00) || !double.IsFinite(k01) || !double.IsFinite(k02) ||
            !double.IsFinite(k11) || !double.IsFinite(k12) || !double.IsFinite(k22) ||
            k00 <= 0d || k11 <= 0d || k22 <= 0d)
            throw new ArithmeticException("Contact-space effective inverse mass must be finite with positive diagonal entries.");

        var result = new ContactSpaceEffectiveMassMatrix(
            normal, tangent1, tangent2, k00, k01, k02, k11, k12, k22);

        // Positive masses and positive-definite body inertias imply a positive-definite
        // contact operator. Verify that floating-point arithmetic preserves that property.
        _ = result.Solve(new Vector3d(1d, 0d, 0d));
        return result;
    }

    /// <summary>Maps a contact-space impulse (N·s) to relative contact velocity change (m/s).</summary>
    public Vector3d Multiply(Vector3d impulseCoordinates)
    {
        if (!IsFinite(impulseCoordinates))
            throw new ArgumentException("Contact-space impulse coordinates must be finite.", nameof(impulseCoordinates));

        var result = new Vector3d(
            (K00 * impulseCoordinates.X) + (K01 * impulseCoordinates.Y) + (K02 * impulseCoordinates.Z),
            (K01 * impulseCoordinates.X) + (K11 * impulseCoordinates.Y) + (K12 * impulseCoordinates.Z),
            (K02 * impulseCoordinates.X) + (K12 * impulseCoordinates.Y) + (K22 * impulseCoordinates.Z));
        if (!IsFinite(result))
            throw new OverflowException("Contact-space impulse multiplication produced a non-finite velocity change.");
        return result;
    }

    /// <summary>Solves the symmetric positive-definite contact operator for an impulse.</summary>
    /// <param name="relativeVelocityChange">Desired relative contact velocity change in contact coordinates, m/s.</param>
    /// <returns>Contact-space impulse coordinates in N·s.</returns>
    public Vector3d Solve(Vector3d relativeVelocityChange)
    {
        if (!IsFinite(relativeVelocityChange))
            throw new ArgumentException("Relative contact velocity change must be finite.", nameof(relativeVelocityChange));

        // Cholesky factorization K = L·Lᵀ. The pivots are checked rather than
        // silently regularized, so singular/ill-conditioned inputs remain visible.
        var l00 = Math.Sqrt(K00);
        var l10 = K01 / l00;
        var l20 = K02 / l00;
        var d11 = K11 - (l10 * l10);
        if (!double.IsFinite(d11) || d11 <= 0d)
            throw new ArithmeticException("Contact-space effective inverse mass is not positive definite.");
        var l11 = Math.Sqrt(d11);
        var l21 = (K12 - (l20 * l10)) / l11;
        var d22 = K22 - (l20 * l20) - (l21 * l21);
        if (!double.IsFinite(d22) || d22 <= 0d)
            throw new ArithmeticException("Contact-space effective inverse mass is not positive definite.");
        var l22 = Math.Sqrt(d22);

        var y0 = relativeVelocityChange.X / l00;
        var y1 = (relativeVelocityChange.Y - (l10 * y0)) / l11;
        var y2 = (relativeVelocityChange.Z - (l20 * y0) - (l21 * y1)) / l22;
        var x2 = y2 / l22;
        var x1 = (y1 - (l21 * x2)) / l11;
        var x0 = (y0 - (l10 * x1) - (l20 * x2)) / l00;
        var result = new Vector3d(x0, x1, x2);
        if (!IsFinite(result))
            throw new OverflowException("Contact-space effective-mass solve produced a non-finite impulse.");
        return result;
    }

    private static double EffectiveInverseMass(
        RigidBodyState bodyA, double massA, IRigidBodyInertia inertiaA, Vector3d offsetA,
        RigidBodyState bodyB, double massB, IRigidBodyInertia inertiaB, Vector3d offsetB,
        Vector3d impulseAxis, Vector3d velocityAxis)
    {
        var angularA = offsetA.Cross(impulseAxis);
        var angularB = offsetB.Cross(impulseAxis);
        var responseA = ApplyInverseInertiaWorld(bodyA, inertiaA, angularA);
        var responseB = ApplyInverseInertiaWorld(bodyB, inertiaB, angularB);
        return ((1d / massA) + (1d / massB)) * impulseAxis.Dot(velocityAxis) +
            responseA.Dot(offsetA.Cross(velocityAxis)) +
            responseB.Dot(offsetB.Cross(velocityAxis));
    }

    private static Vector3d ApplyInverseInertiaWorld(
        RigidBodyState body, IRigidBodyInertia inertia, Vector3d angularImpulseWorld)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var bodyImpulse = orientation.Conjugate().Rotate(angularImpulseWorld);
        return orientation.Rotate(inertia.Solve(bodyImpulse));
    }

    private static Vector3d LeastAlignedAxis(Vector3d normal)
    {
        var x = Math.Abs(normal.X);
        var y = Math.Abs(normal.Y);
        var z = Math.Abs(normal.Z);
        if (x <= y && x <= z) return new Vector3d(1d, 0d, 0d);
        if (y <= z) return new Vector3d(0d, 1d, 0d);
        return new Vector3d(0d, 0d, 1d);
    }

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);

    private static void ValidateBody(
        RigidBodyState body, double mass, IRigidBodyInertia? inertia,
        string bodyParameter, string massParameter, string inertiaParameter)
    {
        if (!body.IsValid)
            throw new ArgumentException("A valid rigid-body state is required.", bodyParameter);
        if (!double.IsFinite(mass) || mass <= 0d)
            throw new ArgumentOutOfRangeException(massParameter, "Mass must be finite and positive.");
        ArgumentNullException.ThrowIfNull(inertia, inertiaParameter);
    }
}
