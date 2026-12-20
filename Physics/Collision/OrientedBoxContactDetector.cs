using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Collision;

/// <summary>Reports contact candidates between two oriented boxes using the 15-axis separating-axis test.</summary>
/// <remarks>
/// This is a deterministic narrowphase geometry observation only. It does not apply
/// impulses, generate a clipped face manifold, establish persistent support, or mutate
/// body state. The reported point is the midpoint of the two extreme support points
/// along the selected minimum-overlap axis; it is a single representative point, not
/// a complete face-contact manifold. Axes are tested in a fixed A-face, B-face,
/// then cross-product order so ties are deterministic.
/// </remarks>
public static class OrientedBoxContactDetector
{
    private const double AxisLengthSquaredTolerance = 1e-20;

    /// <summary>
    /// Detects overlap or a gap within the explicit contact tolerance for two
    /// oriented boxes whose half-extents are expressed in their body-local frames.
    /// </summary>
    public static ContactObservation? Detect(
        string contactId,
        RigidBodyState bodyA,
        Vector3d halfExtentsA,
        RigidBodyState bodyB,
        Vector3d halfExtentsB,
        long stepIndex,
        double elapsedTime,
        double contactTolerance = 0d)
    {
        if (string.IsNullOrWhiteSpace(contactId))
            throw new ArgumentException("A stable contact identity is required.", nameof(contactId));
        if (!bodyA.IsValid)
            throw new ArgumentException("Body A must have a valid state.", nameof(bodyA));
        if (!bodyB.IsValid)
            throw new ArgumentException("Body B must have a valid state.", nameof(bodyB));
        if (string.Equals(bodyA.BodyId, bodyB.BodyId, StringComparison.Ordinal))
            throw new ArgumentException("A contact requires two distinct body identities.", nameof(bodyB));
        ValidateHalfExtents(halfExtentsA, nameof(halfExtentsA));
        ValidateHalfExtents(halfExtentsB, nameof(halfExtentsB));
        if (stepIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(stepIndex), "Step index must be non-negative.");
        if (!double.IsFinite(elapsedTime) || elapsedTime < 0d)
            throw new ArgumentOutOfRangeException(nameof(elapsedTime), "Elapsed time must be finite and non-negative.");
        if (!double.IsFinite(contactTolerance) || contactTolerance < 0d)
            throw new ArgumentOutOfRangeException(nameof(contactTolerance), "Contact tolerance must be finite and non-negative.");

        var axesA = GetAxes(bodyA.Pose.Orientation);
        var axesB = GetAxes(bodyB.Pose.Orientation);
        var centreDelta = bodyB.Pose.Position - bodyA.Pose.Position;
        var bestOverlap = double.PositiveInfinity;
        var bestNormal = Vector3d.Zero;

        bool TestAxis(Vector3d candidate)
        {
            var lengthSquared = candidate.MagnitudeSquared;
            if (lengthSquared <= AxisLengthSquaredTolerance)
                return true;

            var axis = candidate / Math.Sqrt(lengthSquared);
            var radiusA = ProjectedRadius(axesA, halfExtentsA, axis);
            var radiusB = ProjectedRadius(axesB, halfExtentsB, axis);
            var signedCentreDistance = centreDelta.Dot(axis);
            var overlap = radiusA + radiusB - Math.Abs(signedCentreDistance);
            if (overlap < -contactTolerance)
                return false;

            if (overlap < bestOverlap)
            {
                bestOverlap = overlap;
                bestNormal = signedCentreDistance < 0d ? -axis : axis;
            }

            return true;
        }

        foreach (var axis in axesA)
            if (!TestAxis(axis))
                return null;
        foreach (var axis in axesB)
            if (!TestAxis(axis))
                return null;
        for (var i = 0; i < 3; i++)
        for (var j = 0; j < 3; j++)
            if (!TestAxis(axesA[i].Cross(axesB[j])))
                return null;

        // Distinct finite boxes always have at least one non-degenerate face axis.
        if (bestNormal == Vector3d.Zero || !double.IsFinite(bestOverlap))
            throw new ArithmeticException("The oriented-box SAT did not produce a finite separating axis.");

        var pointA = SupportPoint(bodyA.Pose.Position, axesA, halfExtentsA, bestNormal);
        var pointB = SupportPoint(bodyB.Pose.Position, axesB, halfExtentsB, -bestNormal);
        var point = (pointA + pointB) * 0.5d;

        return new ContactObservation(
            contactId,
            bodyA.BodyId,
            bodyB.BodyId,
            point,
            bestNormal,
            bodyB.LinearVelocity - bodyA.LinearVelocity,
            -bestOverlap,
            isActive: true,
            stepIndex,
            elapsedTime);
    }

    private static Vector3d[] GetAxes(Quaterniond orientation) =>
    [
        orientation.Rotate(new Vector3d(1d, 0d, 0d)),
        orientation.Rotate(new Vector3d(0d, 1d, 0d)),
        orientation.Rotate(new Vector3d(0d, 0d, 1d))
    ];

    private static double ProjectedRadius(Vector3d[] axes, Vector3d halfExtents, Vector3d direction) =>
        Math.Abs(axes[0].Dot(direction)) * halfExtents.X +
        Math.Abs(axes[1].Dot(direction)) * halfExtents.Y +
        Math.Abs(axes[2].Dot(direction)) * halfExtents.Z;

    private static Vector3d SupportPoint(
        Vector3d centre,
        Vector3d[] axes,
        Vector3d halfExtents,
        Vector3d direction)
    {
        var point = centre;
        point += axes[0] * (axes[0].Dot(direction) >= 0d ? halfExtents.X : -halfExtents.X);
        point += axes[1] * (axes[1].Dot(direction) >= 0d ? halfExtents.Y : -halfExtents.Y);
        point += axes[2] * (axes[2].Dot(direction) >= 0d ? halfExtents.Z : -halfExtents.Z);
        return point;
    }

    private static void ValidateHalfExtents(Vector3d value, string parameterName)
    {
        if (!double.IsFinite(value.X) || value.X <= 0d ||
            !double.IsFinite(value.Y) || value.Y <= 0d ||
            !double.IsFinite(value.Z) || value.Z <= 0d)
            throw new ArgumentOutOfRangeException(parameterName, "Box half-extents must be finite and strictly positive.");
    }
}
