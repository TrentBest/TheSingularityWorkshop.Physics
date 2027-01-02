using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>
/// Contact-space effective inverse-mass operator for one dynamic rigid body
/// interacting with an explicitly immovable surface.
/// </summary>
/// <remarks>
/// Coordinates are ordered normal, tangent-1, tangent-2. Unlike the two-body
/// operator, this matrix includes only the supplied body's translational and
/// rotational response. The fixed surface contributes no inverse mass or
/// rotational response. The normal points from the fixed surface toward the
/// dynamic body. This is a single-contact mathematical primitive, not a
/// contact detector or a multi-contact solver.
/// </remarks>
public sealed class FixedSurfaceContactSpaceEffectiveMassMatrix
{
    /// <summary>Unit contact normal from the fixed surface toward the dynamic body.</summary>
    public Vector3d Normal { get; }
    /// <summary>First deterministic unit tangent axis.</summary>
    public Vector3d Tangent1 { get; }
    /// <summary>Second deterministic unit tangent axis.</summary>
    public Vector3d Tangent2 { get; }
    /// <summary>Normal-normal effective inverse-mass coefficient.</summary>
    public double K00 { get; }
    /// <summary>Normal/tangent-1 effective inverse-mass coefficient.</summary>
    public double K01 { get; }
    /// <summary>Normal/tangent-2 effective inverse-mass coefficient.</summary>
    public double K02 { get; }
    /// <summary>Tangent-1/tangent-1 effective inverse-mass coefficient.</summary>
    public double K11 { get; }
    /// <summary>Tangent-1/tangent-2 effective inverse-mass coefficient.</summary>
    public double K12 { get; }
    /// <summary>Tangent-2/tangent-2 effective inverse-mass coefficient.</summary>
    public double K22 { get; }

    private FixedSurfaceContactSpaceEffectiveMassMatrix(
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

    /// <summary>Builds the one-body contact operator against an immovable surface.</summary>
    public static FixedSurfaceContactSpaceEffectiveMassMatrix Create(
        RigidBodyState body,
        double mass,
        IRigidBodyInertia inertia,
        Vector3d contactPointWorld,
        Vector3d normalFromSurfaceToBody)
    {
        if (!body.IsValid || !IsFinite(body.LinearVelocity) || !IsFinite(body.AngularVelocity))
            throw new ArgumentException("A valid rigid-body state with finite velocities is required.", nameof(body));
        if (!double.IsFinite(mass) || mass <= 0d)
            throw new ArgumentOutOfRangeException(nameof(mass), "Mass must be finite and positive.");
        ArgumentNullException.ThrowIfNull(inertia);
        if (!IsFinite(contactPointWorld))
            throw new ArgumentException("The contact point must be finite.", nameof(contactPointWorld));
        if (!IsFinite(normalFromSurfaceToBody) ||
            Math.Abs(normalFromSurfaceToBody.Magnitude - 1d) > 1e-9)
            throw new ArgumentException("The surface-to-body normal must be a finite unit vector.", nameof(normalFromSurfaceToBody));

        var normal = normalFromSurfaceToBody;
        var reference = LeastAlignedAxis(normal);
        var tangent1 = reference.Cross(normal).Normalized();
        var tangent2 = normal.Cross(tangent1).Normalized();
        var offset = contactPointWorld - body.Pose.Position;

        var k00 = EffectiveInverseMass(body, mass, inertia, offset, normal, normal);
        var k01 = EffectiveInverseMass(body, mass, inertia, offset, normal, tangent1);
        var k02 = EffectiveInverseMass(body, mass, inertia, offset, normal, tangent2);
        var k11 = EffectiveInverseMass(body, mass, inertia, offset, tangent1, tangent1);
        var k12 = EffectiveInverseMass(body, mass, inertia, offset, tangent1, tangent2);
        var k22 = EffectiveInverseMass(body, mass, inertia, offset, tangent2, tangent2);

        if (!double.IsFinite(k00) || !double.IsFinite(k01) || !double.IsFinite(k02) ||
            !double.IsFinite(k11) || !double.IsFinite(k12) || !double.IsFinite(k22) ||
            k00 <= 0d || k11 <= 0d || k22 <= 0d)
            throw new ArithmeticException("Fixed-surface effective inverse mass must be finite with positive diagonal entries.");

        var result = new FixedSurfaceContactSpaceEffectiveMassMatrix(
            normal, tangent1, tangent2, k00, k01, k02, k11, k12, k22);
        _ = result.Solve(new Vector3d(1d, 0d, 0d));
        return result;
    }

    /// <summary>Maps contact-space impulse to relative contact-point velocity change.</summary>
    public Vector3d Multiply(Vector3d impulseCoordinates)
    {
        if (!IsFinite(impulseCoordinates))
            throw new ArgumentException("Impulse coordinates must be finite.", nameof(impulseCoordinates));
        var result = new Vector3d(
            K00 * impulseCoordinates.X + K01 * impulseCoordinates.Y + K02 * impulseCoordinates.Z,
            K01 * impulseCoordinates.X + K11 * impulseCoordinates.Y + K12 * impulseCoordinates.Z,
            K02 * impulseCoordinates.X + K12 * impulseCoordinates.Y + K22 * impulseCoordinates.Z);
        if (!IsFinite(result))
            throw new OverflowException("Fixed-surface matrix multiplication produced a non-finite result.");
        return result;
    }

    /// <summary>Solves the symmetric positive-definite operator for contact impulse coordinates.</summary>
    public Vector3d Solve(Vector3d velocityChange)
    {
        if (!IsFinite(velocityChange))
            throw new ArgumentException("Velocity change must be finite.", nameof(velocityChange));

        var l00 = Math.Sqrt(K00);
        var l10 = K01 / l00;
        var l20 = K02 / l00;
        var d11 = K11 - l10 * l10;
        if (!double.IsFinite(d11) || d11 <= 0d)
            throw new ArithmeticException("Fixed-surface effective inverse mass is not positive definite.");
        var l11 = Math.Sqrt(d11);
        var l21 = (K12 - l20 * l10) / l11;
        var d22 = K22 - l20 * l20 - l21 * l21;
        if (!double.IsFinite(d22) || d22 <= 0d)
            throw new ArithmeticException("Fixed-surface effective inverse mass is not positive definite.");
        var l22 = Math.Sqrt(d22);

        var y0 = velocityChange.X / l00;
        var y1 = (velocityChange.Y - l10 * y0) / l11;
        var y2 = (velocityChange.Z - l20 * y0 - l21 * y1) / l22;
        var x2 = y2 / l22;
        var x1 = (y1 - l21 * x2) / l11;
        var x0 = (y0 - l10 * x1 - l20 * x2) / l00;
        var result = new Vector3d(x0, x1, x2);
        if (!IsFinite(result))
            throw new OverflowException("Fixed-surface effective-mass solve produced a non-finite result.");
        return result;
    }

    private static double EffectiveInverseMass(
        RigidBodyState body, double mass, IRigidBodyInertia inertia,
        Vector3d offset, Vector3d impulseAxis, Vector3d velocityAxis)
    {
        var angularImpulse = offset.Cross(impulseAxis);
        var orientation = body.Pose.Orientation.Normalized();
        var localImpulse = orientation.Conjugate().Rotate(angularImpulse);
        var angularResponse = orientation.Rotate(inertia.Solve(localImpulse));
        return (impulseAxis.Dot(velocityAxis) / mass) +
            angularResponse.Dot(offset.Cross(velocityAxis));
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
}