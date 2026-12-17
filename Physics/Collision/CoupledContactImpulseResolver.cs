using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Outcome classification for a coupled single-contact friction solve.</summary>
public enum CoupledContactSolveStatus
{
    /// <summary>A resolved immutable pair of body snapshots is available.</summary>
    Success,
    /// <summary>The contact was inactive, separated, or not closing; no impulse was applied.</summary>
    NoImpulse,
    /// <summary>The bounded dynamic-cone iteration did not meet its convergence tolerance.</summary>
    NonConverged
}

/// <summary>Identifies the friction regime selected by the coupled contact solve.</summary>
public enum CoupledContactFrictionRegime
{
    /// <summary>No impulse was required or permitted.</summary>
    None,
    /// <summary>The unconstrained sticking impulse lies within the static Coulomb cone.</summary>
    Static,
    /// <summary>The dynamic maximum-dissipation solution lies on the dynamic Coulomb cone.</summary>
    Dynamic
}

/// <summary>
/// Solves one active rigid-body contact as a coupled normal/tangent impulse problem.
/// </summary>
/// <remarks>
/// The dynamic regime minimizes a strictly convex quadratic over a circular Coulomb
/// cone using deterministic projected-gradient iterations. This is a bounded
/// single-contact reference solver, not a manifold or multi-contact constraint solver.
/// Input states are immutable; unsuccessful numerical solves publish no body snapshots.
/// </remarks>
public static class CoupledContactImpulseResolver
{
    private const int MaximumIterations = 100_000;
    private const double AbsoluteTolerance = 1e-11;
    private const double RelativeTolerance = 1e-10;

    /// <summary>Result of a coupled contact solve. Body snapshots are null unless status is successful.</summary>
    public sealed record Result(
        CoupledContactSolveStatus Status,
        CoupledContactFrictionRegime FrictionRegime,
        ContactObservation? Contact,
        RigidBodyState? BodyA,
        RigidBodyState? BodyB,
        Vector3d ImpulseCoordinatesNewtonSeconds,
        int Iterations,
        double Residual,
        MaterialPropertyDefinition StaticCoefficientEvidence,
        MaterialPropertyDefinition DynamicCoefficientEvidence)
    {
        /// <summary>Gets the stable identity of the friction material.</summary>
        public string MaterialId => StaticCoefficientEvidence.MaterialId;

        /// <summary>Gets whether resolved immutable body snapshots are available.</summary>
        public bool IsSuccess => Status == CoupledContactSolveStatus.Success;
    }

    /// <summary>
    /// Resolves one active contact using a provenance-bearing static/dynamic friction profile.
    /// </summary>
    public static Result Resolve(
        ContactObservation contact,
        RigidBodyState bodyA,
        double massA,
        IRigidBodyInertia inertiaA,
        RigidBodyState bodyB,
        double massB,
        IRigidBodyInertia inertiaB,
        ContactFrictionDefinition friction,
        double restitution = 0d,
        int maximumIterations = MaximumIterations)
    {
        ArgumentNullException.ThrowIfNull(friction);
        if (maximumIterations <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumIterations));
        ValidateInputs(contact, bodyA, massA, inertiaA, bodyB, massB, inertiaB, restitution);

        if (!contact.IsActive || contact.SignedSeparation > 0d)
            return NoImpulse(friction);

        var offsetA = contact.Point - bodyA.Pose.Position;
        var offsetB = contact.Point - bodyB.Pose.Position;
        var relativeWorld = ContactPointVelocity(bodyB, offsetB) -
            ContactPointVelocity(bodyA, offsetA);
        var normal = contact.NormalFromAToB;
        var normalSpeed = relativeWorld.Dot(normal);
        if (normalSpeed >= 0d)
            return NoImpulse(friction);

        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            bodyA, massA, inertiaA, bodyB, massB, inertiaB, contact.Point, normal);
        var velocity = new Vector3d(
            normalSpeed,
            relativeWorld.Dot(matrix.Tangent1),
            relativeWorld.Dot(matrix.Tangent2));
        var target = new Vector3d(-restitution * normalSpeed, 0d, 0d);
        var q = velocity - target;

        // The unconstrained sticking candidate accounts for all normal/tangent
        // coupling. Static and dynamic coefficients remain distinct material inputs.
        var stickingImpulse = matrix.Solve(-q);
        var stickingTangentMagnitude = Math.Sqrt(
            (stickingImpulse.Y * stickingImpulse.Y) +
            (stickingImpulse.Z * stickingImpulse.Z));
        var staticLimit = friction.StaticCoefficient.Value * stickingImpulse.X;
        if (stickingImpulse.X > 0d &&
            stickingTangentMagnitude <= staticLimit)
        {
            return ApplyImpulse(
                contact, bodyA, massA, inertiaA, bodyB, massB, inertiaB,
                matrix, stickingImpulse, CoupledContactFrictionRegime.Static,
                0, 0d, friction.StaticCoefficient, friction.DynamicCoefficient);
        }

        var dynamicCoefficient = friction.DynamicCoefficient.Value;
        Vector3d dynamicImpulse;
        int iterations;
        double residual;
        if (dynamicCoefficient == 0d)
        {
            var normalImpulse = Math.Max(0d, -q.X / matrix.K00);
            dynamicImpulse = new Vector3d(normalImpulse, 0d, 0d);
            iterations = 0;
            residual = 0d;
        }
        else
        {
            var solved = SolveDynamicCone(matrix, q, dynamicCoefficient, maximumIterations);
            if (!solved.Converged)
            {
                return new Result(
                    CoupledContactSolveStatus.NonConverged,
                    CoupledContactFrictionRegime.Dynamic,
                    null, null, null, Vector3d.Zero,
                    solved.Iterations, solved.Residual,
                    friction.StaticCoefficient, friction.DynamicCoefficient);
            }
            dynamicImpulse = new Vector3d(
                solved.Impulse.X,
                dynamicCoefficient * solved.Impulse.Y,
                dynamicCoefficient * solved.Impulse.Z);
            iterations = solved.Iterations;
            residual = solved.Residual;
        }

        if (dynamicImpulse.X <= 0d)
            return NoImpulse(friction);

        return ApplyImpulse(
            contact, bodyA, massA, inertiaA, bodyB, massB, inertiaB,
            matrix, dynamicImpulse, CoupledContactFrictionRegime.Dynamic,
            iterations, residual, friction.StaticCoefficient, friction.DynamicCoefficient);
    }

    internal static (bool Converged, Vector3d Impulse, int Iterations, double Residual)
        SolveDynamicCone(ContactSpaceEffectiveMassMatrix matrix, Vector3d q, double mu, int maximumIterations)
    {
        if (maximumIterations <= 0)
            throw new ArgumentOutOfRangeException(nameof(maximumIterations));
        // j = L y, L = diag(1, mu, mu), so y lies in the standard SOC.
        var h00 = matrix.K00;
        var h01 = mu * matrix.K01;
        var h02 = mu * matrix.K02;
        var h11 = mu * mu * matrix.K11;
        var h12 = mu * mu * matrix.K12;
        var h22 = mu * mu * matrix.K22;
        var c = new Vector3d(q.X, mu * q.Y, mu * q.Z);
        var frobenius = Math.Sqrt(
            (h00 * h00) + (2d * h01 * h01) + (2d * h02 * h02) +
            (h11 * h11) + (2d * h12 * h12) + (h22 * h22));
        if (!double.IsFinite(frobenius) || frobenius <= 0d)
            throw new ArithmeticException("The scaled contact Hessian has no finite positive step bound.");

        var step = 1d / frobenius;
        var current = Vector3d.Zero;
        var residualLimit = AbsoluteTolerance;
        for (var iteration = 1; iteration <= maximumIterations; iteration++)
        {
            var gradient = new Vector3d(
                (h00 * current.X) + (h01 * current.Y) + (h02 * current.Z) + c.X,
                (h01 * current.X) + (h11 * current.Y) + (h12 * current.Z) + c.Y,
                (h02 * current.X) + (h12 * current.Y) + (h22 * current.Z) + c.Z);
            var next = ProjectOntoSecondOrderCone(current - (gradient * step));
            var mapping = (current - next) / step;
            var residual = mapping.Magnitude;
            var tolerance = residualLimit + RelativeTolerance * Math.Max(1d, current.Magnitude);
            if (!double.IsFinite(residual) || !IsFinite(next))
                throw new OverflowException("The dynamic friction iteration produced non-finite values.");
            if (residual <= tolerance)
                return (true, next, iteration, residual);
            current = next;
        }

        var finalGradient = new Vector3d(
            (h00 * current.X) + (h01 * current.Y) + (h02 * current.Z) + c.X,
            (h01 * current.X) + (h11 * current.Y) + (h12 * current.Z) + c.Y,
            (h02 * current.X) + (h12 * current.Y) + (h22 * current.Z) + c.Z);
        var finalNext = ProjectOntoSecondOrderCone(current - (finalGradient * step));
        var finalResidual = ((current - finalNext) / step).Magnitude;
        return (false, Vector3d.Zero, maximumIterations, finalResidual);
    }

    private static Vector3d ProjectOntoSecondOrderCone(Vector3d value)
    {
        var tangentMagnitude = Math.Sqrt((value.Y * value.Y) + (value.Z * value.Z));
        if (tangentMagnitude <= value.X)
            return value;
        if (tangentMagnitude <= -value.X)
            return Vector3d.Zero;

        var projectedNormal = 0.5d * (value.X + tangentMagnitude);
        var scale = projectedNormal / tangentMagnitude;
        return new Vector3d(projectedNormal, value.Y * scale, value.Z * scale);
    }

    private static Result ApplyImpulse(
        ContactObservation contact,
        RigidBodyState bodyA,
        double massA,
        IRigidBodyInertia inertiaA,
        RigidBodyState bodyB,
        double massB,
        IRigidBodyInertia inertiaB,
        ContactSpaceEffectiveMassMatrix matrix,
        Vector3d impulseCoordinates,
        CoupledContactFrictionRegime regime,
        int iterations,
        double residual,
        MaterialPropertyDefinition staticCoefficientEvidence,
        MaterialPropertyDefinition dynamicCoefficientEvidence)
    {
        var impulseOnB =
            (matrix.Normal * impulseCoordinates.X) +
            (matrix.Tangent1 * impulseCoordinates.Y) +
            (matrix.Tangent2 * impulseCoordinates.Z);
        var offsetA = contact.Point - bodyA.Pose.Position;
        var offsetB = contact.Point - bodyB.Pose.Position;

        var linearA = bodyA.LinearVelocity - (impulseOnB * (1d / massA));
        var linearB = bodyB.LinearVelocity + (impulseOnB * (1d / massB));
        var angularA = bodyA.AngularVelocity -
            ApplyInverseInertiaWorld(bodyA, inertiaA, offsetA.Cross(impulseOnB));
        var angularB = bodyB.AngularVelocity +
            ApplyInverseInertiaWorld(bodyB, inertiaB, offsetB.Cross(impulseOnB));

        if (!IsFinite(linearA) || !IsFinite(linearB) ||
            !IsFinite(angularA) || !IsFinite(angularB))
            throw new OverflowException("The coupled contact impulse produced non-finite body velocities.");

        var achievedA = new RigidBodyState(
            bodyA.BodyId, bodyA.Pose, linearA, angularA, contact.StepIndex, contact.ElapsedTime);
        var achievedB = new RigidBodyState(
            bodyB.BodyId, bodyB.Pose, linearB, angularB, contact.StepIndex, contact.ElapsedTime);
        var achievedRelative = ContactPointVelocity(achievedB, offsetB) -
            ContactPointVelocity(achievedA, offsetA);
        var achievedContact = new ContactObservation(
            contact.ContactId, contact.BodyAId, contact.BodyBId,
            contact.Point, contact.NormalFromAToB, achievedRelative,
            contact.SignedSeparation, contact.IsActive, contact.StepIndex,
            contact.ElapsedTime, contact.NormalForceNewtons, impulseCoordinates.X);

        return new Result(
            CoupledContactSolveStatus.Success, regime, achievedContact,
            achievedA, achievedB, impulseCoordinates, iterations, residual,
            staticCoefficientEvidence, dynamicCoefficientEvidence);
    }

    private static Result NoImpulse(ContactFrictionDefinition friction) =>
        new(CoupledContactSolveStatus.NoImpulse, CoupledContactFrictionRegime.None,
            null, null, null, Vector3d.Zero, 0, 0d,
            friction.StaticCoefficient, friction.DynamicCoefficient);

    private static void ValidateInputs(
        ContactObservation contact,
        RigidBodyState bodyA, double massA, IRigidBodyInertia inertiaA,
        RigidBodyState bodyB, double massB, IRigidBodyInertia inertiaB,
        double restitution)
    {
        if (!contact.IsValid)
            throw new ArgumentException("A valid contact observation is required.", nameof(contact));
        if (!bodyA.IsValid || !IsFinite(bodyA.LinearVelocity) || !IsFinite(bodyA.AngularVelocity))
            throw new ArgumentException("Body A must have a valid state and finite velocities.", nameof(bodyA));
        if (!bodyB.IsValid || !IsFinite(bodyB.LinearVelocity) || !IsFinite(bodyB.AngularVelocity))
            throw new ArgumentException("Body B must have a valid state and finite velocities.", nameof(bodyB));
        if (!string.Equals(contact.BodyAId, bodyA.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("Body A does not match the contact identity.", nameof(bodyA));
        if (!string.Equals(contact.BodyBId, bodyB.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("Body B does not match the contact identity.", nameof(bodyB));
        if (!double.IsFinite(massA) || massA <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massA));
        if (!double.IsFinite(massB) || massB <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massB));
        ArgumentNullException.ThrowIfNull(inertiaA);
        ArgumentNullException.ThrowIfNull(inertiaB);
        if (!double.IsFinite(restitution) || restitution < 0d || restitution > 1d)
            throw new ArgumentOutOfRangeException(nameof(restitution));
    }

    private static Vector3d ContactPointVelocity(RigidBodyState body, Vector3d offset) =>
        body.LinearVelocity + body.AngularVelocity.Cross(offset);

    private static Vector3d ApplyInverseInertiaWorld(
        RigidBodyState body, IRigidBodyInertia inertia, Vector3d angularImpulse)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var localImpulse = orientation.Conjugate().Rotate(angularImpulse);
        return orientation.Rotate(inertia.Solve(localImpulse));
    }

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}
