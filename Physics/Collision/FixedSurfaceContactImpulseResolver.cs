using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Outcome classification for a single dynamic body contacting a fixed surface.</summary>
public enum FixedSurfaceContactSolveStatus
{
    /// <summary>A resolved immutable dynamic-body snapshot is available.</summary>
    Success,
    /// <summary>The contact was inactive, separated, or not closing.</summary>
    NoImpulse,
    /// <summary>The bounded dynamic-friction iteration did not converge.</summary>
    NonConverged
}

/// <summary>Friction regime selected by a fixed-surface contact solve.</summary>
public enum FixedSurfaceContactFrictionRegime
{
    /// <summary>No impulse was applied.</summary>
    None,
    /// <summary>The unconstrained sticking impulse lies inside the static Coulomb cone.</summary>
    Static,
    /// <summary>The maximum-dissipation impulse lies on the dynamic Coulomb cone.</summary>
    Dynamic
}

/// <summary>
/// Resolves one observed contact between a dynamic rigid body and an explicitly
/// immovable surface using a coupled normal/tangent Coulomb impulse.
/// </summary>
/// <remarks>
/// The observation identifies the fixed surface as BodyA and the dynamic body as
/// BodyB; its normal points from the surface toward the body. The surface has zero
/// velocity and infinite inertia by definition, not by a numerical mass substitute.
/// Geometry detection, surface motion, contact manifolds, and body integration are
/// outside this resolver. Failed and no-impulse outcomes publish no achieved body.
/// </remarks>
public static class FixedSurfaceContactImpulseResolver
{
    private const int DefaultMaximumIterations = 100_000;
    private const double AbsoluteTolerance = 1e-11;
    private const double RelativeTolerance = 1e-10;

    /// <summary>Immutable result; achieved body is present only for a successful impulse solve.</summary>
    public sealed record Result(
        FixedSurfaceContactSolveStatus Status,
        FixedSurfaceContactFrictionRegime FrictionRegime,
        ContactObservation? Contact,
        RigidBodyState? Body,
        Vector3d ImpulseCoordinatesNewtonSeconds,
        Vector3d ImpulseOnBodyNewtonSeconds,
        Vector3d ReactionOnSurfaceNewtonSeconds,
        int Iterations,
        double Residual,
        MaterialPropertyDefinition StaticCoefficientEvidence,
        MaterialPropertyDefinition DynamicCoefficientEvidence)
    {
        /// <summary>Gets the stable identity of the friction material.</summary>
        public string MaterialId => StaticCoefficientEvidence.MaterialId;
        /// <summary>Gets whether an achieved body snapshot is available.</summary>
        public bool IsSuccess => Status == FixedSurfaceContactSolveStatus.Success;
    }

    /// <summary>Resolves one contact whose BodyA is the fixed surface and BodyB is the dynamic body.</summary>
    public static Result Resolve(
        ContactObservation contact,
        string fixedSurfaceId,
        RigidBodyState body,
        double mass,
        IRigidBodyInertia inertia,
        ContactFrictionDefinition friction,
        double restitution = 0d,
        int maximumIterations = DefaultMaximumIterations)
    {
        ArgumentNullException.ThrowIfNull(friction);
        if (string.IsNullOrWhiteSpace(fixedSurfaceId))
            throw new ArgumentException("A stable fixed-surface identity is required.", nameof(fixedSurfaceId));
        if (maximumIterations <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumIterations));
        ValidateInputs(contact, fixedSurfaceId, body, mass, inertia, restitution);

        if (!contact.IsActive || contact.SignedSeparation > 0d)
            return NoImpulse(friction);

        var offset = contact.Point - body.Pose.Position;
        var relativeWorld = PointVelocity(body, offset);
        if (!NearlyEqual(relativeWorld, contact.RelativeVelocity))
            throw new ArgumentException(
                "The observed relative velocity must agree with the dynamic body's contact-point velocity against a fixed surface.",
                nameof(contact));
        var normalSpeed = relativeWorld.Dot(contact.NormalFromAToB);
        if (normalSpeed >= 0d)
            return NoImpulse(friction);

        var matrix = FixedSurfaceContactSpaceEffectiveMassMatrix.Create(
            body, mass, inertia, contact.Point, contact.NormalFromAToB);
        var velocity = new Vector3d(
            normalSpeed,
            relativeWorld.Dot(matrix.Tangent1),
            relativeWorld.Dot(matrix.Tangent2));
        var q = velocity - new Vector3d(-restitution * normalSpeed, 0d, 0d);

        var sticking = matrix.Solve(-q);
        var tangentMagnitude = Math.Sqrt(sticking.Y * sticking.Y + sticking.Z * sticking.Z);
        if (sticking.X > 0d &&
            tangentMagnitude <= friction.StaticCoefficient.Value * sticking.X)
        {
            return Apply(contact, body, mass, inertia, matrix, sticking,
                FixedSurfaceContactFrictionRegime.Static, 0, 0d, friction);
        }

        var mu = friction.DynamicCoefficient.Value;
        Vector3d impulse;
        int iterations;
        double residual;
        if (mu == 0d)
        {
            impulse = new Vector3d(Math.Max(0d, -q.X / matrix.K00), 0d, 0d);
            iterations = 0;
            residual = 0d;
        }
        else
        {
            var solved = SolveDynamicCone(matrix, q, mu, maximumIterations);
            if (!solved.Converged)
                return new Result(FixedSurfaceContactSolveStatus.NonConverged,
                    FixedSurfaceContactFrictionRegime.Dynamic, null, null,
                    Vector3d.Zero, Vector3d.Zero, Vector3d.Zero,
                    solved.Iterations, solved.Residual,
                    friction.StaticCoefficient, friction.DynamicCoefficient);
            impulse = new Vector3d(solved.Impulse.X,
                mu * solved.Impulse.Y, mu * solved.Impulse.Z);
            iterations = solved.Iterations;
            residual = solved.Residual;
        }

        if (impulse.X <= 0d)
            return NoImpulse(friction);

        return Apply(contact, body, mass, inertia, matrix, impulse,
            FixedSurfaceContactFrictionRegime.Dynamic, iterations, residual, friction);
    }

    private static (bool Converged, Vector3d Impulse, int Iterations, double Residual)
        SolveDynamicCone(FixedSurfaceContactSpaceEffectiveMassMatrix matrix,
            Vector3d q, double mu, int maximumIterations)
    {
        var h00 = matrix.K00;
        var h01 = mu * matrix.K01;
        var h02 = mu * matrix.K02;
        var h11 = mu * mu * matrix.K11;
        var h12 = mu * mu * matrix.K12;
        var h22 = mu * mu * matrix.K22;
        var c = new Vector3d(q.X, mu * q.Y, mu * q.Z);
        var norm = Math.Sqrt(h00 * h00 + 2d * h01 * h01 + 2d * h02 * h02 +
            h11 * h11 + 2d * h12 * h12 + h22 * h22);
        if (!double.IsFinite(norm) || norm <= 0d)
            throw new ArithmeticException("The fixed-surface friction Hessian has no finite positive step bound.");

        var step = 1d / norm;
        var current = Vector3d.Zero;
        for (var iteration = 1; iteration <= maximumIterations; iteration++)
        {
            var gradient = new Vector3d(
                h00 * current.X + h01 * current.Y + h02 * current.Z + c.X,
                h01 * current.X + h11 * current.Y + h12 * current.Z + c.Y,
                h02 * current.X + h12 * current.Y + h22 * current.Z + c.Z);
            var next = ProjectCone(current - gradient * step);
            var residual = ((current - next) / step).Magnitude;
            var tolerance = AbsoluteTolerance + RelativeTolerance * Math.Max(1d, current.Magnitude);
            if (!IsFinite(next) || !double.IsFinite(residual))
                throw new OverflowException("Fixed-surface friction iteration produced non-finite values.");
            if (residual <= tolerance)
                return (true, next, iteration, residual);
            current = next;
        }

        var finalGradient = new Vector3d(
            h00 * current.X + h01 * current.Y + h02 * current.Z + c.X,
            h01 * current.X + h11 * current.Y + h12 * current.Z + c.Y,
            h02 * current.X + h12 * current.Y + h22 * current.Z + c.Z);
        var finalNext = ProjectCone(current - finalGradient * step);
        return (false, Vector3d.Zero, maximumIterations,
            ((current - finalNext) / step).Magnitude);
    }

    private static Vector3d ProjectCone(Vector3d value)
    {
        var tangent = Math.Sqrt(value.Y * value.Y + value.Z * value.Z);
        if (tangent <= value.X) return value;
        if (tangent <= -value.X) return Vector3d.Zero;
        var normal = 0.5d * (value.X + tangent);
        var scale = normal / tangent;
        return new Vector3d(normal, value.Y * scale, value.Z * scale);
    }

    private static Result Apply(
        ContactObservation contact, RigidBodyState body, double mass,
        IRigidBodyInertia inertia, FixedSurfaceContactSpaceEffectiveMassMatrix matrix,
        Vector3d coordinates, FixedSurfaceContactFrictionRegime regime,
        int iterations, double residual, ContactFrictionDefinition friction)
    {
        var impulse = matrix.Normal * coordinates.X +
            matrix.Tangent1 * coordinates.Y + matrix.Tangent2 * coordinates.Z;
        var offset = contact.Point - body.Pose.Position;
        var linear = body.LinearVelocity + impulse / mass;
        var angular = body.AngularVelocity + ApplyInverseInertiaWorld(
            body, inertia, offset.Cross(impulse));
        if (!IsFinite(linear) || !IsFinite(angular))
            throw new OverflowException("Fixed-surface impulse produced non-finite body velocities.");

        var achieved = new RigidBodyState(body.BodyId, body.Pose, linear, angular,
            contact.StepIndex, contact.ElapsedTime);
        var achievedRelative = PointVelocity(achieved, offset);
        var achievedContact = new ContactObservation(
            contact.ContactId, contact.BodyAId, contact.BodyBId, contact.Point,
            contact.NormalFromAToB, achievedRelative, contact.SignedSeparation,
            contact.IsActive, contact.StepIndex, contact.ElapsedTime,
            contact.NormalForceNewtons, coordinates.X);

        return new Result(FixedSurfaceContactSolveStatus.Success, regime,
            achievedContact, achieved, coordinates, impulse, -impulse,
            iterations, residual, friction.StaticCoefficient, friction.DynamicCoefficient);
    }

    private static Result NoImpulse(ContactFrictionDefinition friction) =>
        new(FixedSurfaceContactSolveStatus.NoImpulse, FixedSurfaceContactFrictionRegime.None,
            null, null, Vector3d.Zero, Vector3d.Zero, Vector3d.Zero, 0, 0d,
            friction.StaticCoefficient, friction.DynamicCoefficient);

    private static void ValidateInputs(
        ContactObservation contact, string fixedSurfaceId, RigidBodyState body,
        double mass, IRigidBodyInertia inertia, double restitution)
    {
        if (!contact.IsValid)
            throw new ArgumentException("A valid contact observation is required.", nameof(contact));
        if (!body.IsValid || !IsFinite(body.LinearVelocity) || !IsFinite(body.AngularVelocity))
            throw new ArgumentException("A valid dynamic-body state with finite velocities is required.", nameof(body));
        if (!string.Equals(contact.BodyAId, fixedSurfaceId, StringComparison.Ordinal))
            throw new ArgumentException("Contact BodyA must identify the fixed surface.", nameof(fixedSurfaceId));
        if (!string.Equals(contact.BodyBId, body.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("Contact BodyB must identify the dynamic body.", nameof(body));
        if (string.Equals(fixedSurfaceId, body.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("Fixed surface and dynamic body identities must differ.", nameof(fixedSurfaceId));
        if (body.StepIndex != contact.StepIndex || body.ElapsedTime != contact.ElapsedTime)
            throw new ArgumentException("The body and contact observation must share the same logical step and elapsed time.", nameof(body));
        if (!double.IsFinite(mass) || mass <= 0d)
            throw new ArgumentOutOfRangeException(nameof(mass), "Mass must be finite and positive.");
        ArgumentNullException.ThrowIfNull(inertia);
        if (!double.IsFinite(restitution) || restitution < 0d || restitution > 1d)
            throw new ArgumentOutOfRangeException(nameof(restitution));
    }

    private static Vector3d PointVelocity(RigidBodyState body, Vector3d offset) =>
        body.LinearVelocity + body.AngularVelocity.Cross(offset);

    private static Vector3d ApplyInverseInertiaWorld(
        RigidBodyState body, IRigidBodyInertia inertia, Vector3d angularImpulse)
    {
        var orientation = body.Pose.Orientation.Normalized();
        return orientation.Rotate(inertia.Solve(
            orientation.Conjugate().Rotate(angularImpulse)));
    }

    private static bool NearlyEqual(Vector3d left, Vector3d right)
    {
        var difference = left - right;
        var scale = Math.Max(1d, Math.Max(left.Magnitude, right.Magnitude));
        return difference.Magnitude <= 1e-9 * scale;
    }

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}