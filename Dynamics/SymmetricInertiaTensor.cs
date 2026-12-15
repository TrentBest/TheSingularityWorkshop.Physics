using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>
/// Immutable symmetric positive-definite rigid-body inertia tensor in body coordinates.
/// </summary>
/// <remarks>
/// Components are expressed in kg·m². Off-diagonal values are products of inertia
/// under the conventional symmetric tensor layout. Positive definiteness is checked
/// with a scaled Cholesky factorization; the factor is reused for angular-acceleration
/// solves. The tensor is constant in the body frame for the lifetime of this value.
/// </remarks>
public sealed class SymmetricInertiaTensor : IRigidBodyInertia
{
    private readonly double _scale;
    private readonly double _l11;
    private readonly double _l21;
    private readonly double _l31;
    private readonly double _l22;
    private readonly double _l32;
    private readonly double _l33;

    /// <summary>Gets the body-frame X-X moment, in kg·m².</summary>
    public double Ixx { get; }
    /// <summary>Gets the body-frame Y-Y moment, in kg·m².</summary>
    public double Iyy { get; }
    /// <summary>Gets the body-frame Z-Z moment, in kg·m².</summary>
    public double Izz { get; }
    /// <summary>Gets the symmetric X-Y product-of-inertia component, in kg·m².</summary>
    public double Ixy { get; }
    /// <summary>Gets the symmetric X-Z product-of-inertia component, in kg·m².</summary>
    public double Ixz { get; }
    /// <summary>Gets the symmetric Y-Z product-of-inertia component, in kg·m².</summary>
    public double Iyz { get; }

    /// <summary>Creates a finite symmetric positive-definite inertia tensor.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A component is non-finite or the tensor is not positive definite.</exception>
    public SymmetricInertiaTensor(
        double ixx, double iyy, double izz,
        double ixy, double ixz, double iyz)
    {
        Ixx = RequireFinite(ixx, nameof(ixx));
        Iyy = RequireFinite(iyy, nameof(iyy));
        Izz = RequireFinite(izz, nameof(izz));
        Ixy = RequireFinite(ixy, nameof(ixy));
        Ixz = RequireFinite(ixz, nameof(ixz));
        Iyz = RequireFinite(iyz, nameof(iyz));

        _scale = Math.Max(
            Math.Max(Math.Abs(ixx), Math.Abs(iyy)),
            Math.Max(Math.Max(Math.Abs(izz), Math.Abs(ixy)),
                Math.Max(Math.Abs(ixz), Math.Abs(iyz))));
        if (_scale == 0d)
            throw new ArgumentOutOfRangeException(nameof(ixx), "Inertia tensor must be positive definite.");

        var a = ixx / _scale;
        var b = ixy / _scale;
        var c = ixz / _scale;
        var d = iyy / _scale;
        var e = iyz / _scale;
        var f = izz / _scale;

        _l11 = Math.Sqrt(a);
        _l21 = b / _l11;
        _l31 = c / _l11;
        var diagonal2 = d - (_l21 * _l21);
        if (!double.IsFinite(diagonal2) || diagonal2 <= 0d)
            throw new ArgumentOutOfRangeException(nameof(iyy), "Inertia tensor must be positive definite.");
        _l22 = Math.Sqrt(diagonal2);
        _l32 = (e - (_l31 * _l21)) / _l22;
        var diagonal3 = f - (_l31 * _l31) - (_l32 * _l32);
        if (!double.IsFinite(diagonal3) || diagonal3 <= 0d)
            throw new ArgumentOutOfRangeException(nameof(izz), "Inertia tensor must be positive definite.");
        _l33 = Math.Sqrt(diagonal3);

        if (!double.IsFinite(_l11) || !double.IsFinite(_l21) ||
            !double.IsFinite(_l31) || !double.IsFinite(_l22) ||
            !double.IsFinite(_l32) || !double.IsFinite(_l33))
            throw new ArgumentOutOfRangeException(nameof(ixx), "Inertia tensor factorization is not finite.");
    }

    /// <summary>Multiplies the tensor by body-frame angular velocity to obtain angular momentum.</summary>
    public Vector3d Multiply(Vector3d angularVelocity)
    {
        var x = (Ixx * angularVelocity.X) + (Ixy * angularVelocity.Y) + (Ixz * angularVelocity.Z);
        var y = (Ixy * angularVelocity.X) + (Iyy * angularVelocity.Y) + (Iyz * angularVelocity.Z);
        var z = (Ixz * angularVelocity.X) + (Iyz * angularVelocity.Y) + (Izz * angularVelocity.Z);
        return new Vector3d(RequireFiniteResult(x), RequireFiniteResult(y), RequireFiniteResult(z));
    }

    /// <summary>Solves the full tensor equation for body-frame angular acceleration.</summary>
    /// <param name="angularMomentum">Right-hand side for the inertia linear system; for angular acceleration, supply torque in N·m.</param>
    public Vector3d Solve(Vector3d angularMomentum)
    {
        var rhsX = angularMomentum.X / _scale;
        var rhsY = angularMomentum.Y / _scale;
        var rhsZ = angularMomentum.Z / _scale;
        if (!double.IsFinite(rhsX) || !double.IsFinite(rhsY) || !double.IsFinite(rhsZ))
            throw new ArithmeticException("Inertia solve scaling produced a non-finite value.");

        var y1 = rhsX / _l11;
        var y2 = (rhsY - (_l21 * y1)) / _l22;
        var y3 = (rhsZ - (_l31 * y1) - (_l32 * y2)) / _l33;
        var z = y3 / _l33;
        var y = (y2 - (_l32 * z)) / _l22;
        var x = (y1 - (_l21 * y) - (_l31 * z)) / _l11;
        return new Vector3d(RequireFiniteResult(x), RequireFiniteResult(y), RequireFiniteResult(z));
    }

    private static double RequireFinite(double value, string name)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(name, "Inertia components must be finite.");
        return value;
    }

    private static double RequireFiniteResult(double value)
    {
        if (!double.IsFinite(value))
            throw new ArithmeticException("Inertia tensor operation produced a non-finite result.");
        return value;
    }
}
