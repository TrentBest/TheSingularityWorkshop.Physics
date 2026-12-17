using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.World;

/// <summary>Immutable coupled-friction evidence for one resolved world contact.</summary>
/// <remarks>Impulse vectors are expressed in world coordinates; angular impulses are about each body's centre.</remarks>
public sealed record CpuWorldContactResponse(
    string ContactId,
    string MaterialId,
    CoupledContactFrictionRegime FrictionRegime,
    Vector3d ImpulseCoordinatesNewtonSeconds,
    Vector3d ImpulseOnBodyBWorldNewtonSeconds,
    Vector3d AngularImpulseOnBodyANewtonMetreSeconds,
    Vector3d AngularImpulseOnBodyBNewtonMetreSeconds,
    int Iterations,
    double Residual,
    double StaticCoefficient,
    double DynamicCoefficient);
