using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Dynamics;

/// <summary>
/// Body-frame inertia operator used to map angular velocity to angular momentum
/// and angular impulse to angular-velocity change.
/// </summary>
/// <remarks>
/// Implementations represent a finite, symmetric positive-definite inertia tensor
/// in kg·m². This contract does not imply that every consumer supports every
/// inertia representation; each consuming solver must state its own scope.
/// </remarks>
public interface IRigidBodyInertia
{
    /// <summary>Multiplies body-frame angular velocity by inertia to obtain angular momentum.</summary>
    Vector3d Multiply(Vector3d angularVelocity);

    /// <summary>Solves inertia times the unknown vector equals the supplied right-hand side.</summary>
    Vector3d Solve(Vector3d rightHandSide);
}
