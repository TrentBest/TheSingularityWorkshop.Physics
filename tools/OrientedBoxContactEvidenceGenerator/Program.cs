using System.Text.Json;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: OrientedBoxContactEvidenceGenerator <output.json>");
    return 2;
}
var unit = new Vector3d(0.5d, 0.5d, 0.5d);
var thin = new Vector3d(0.5d, 0.05d, 0.05d);
var angle = Math.PI / 4d;
var rotated = new Quaterniond(Math.Cos(angle / 2d), 0d, 0d, Math.Sin(angle / 2d));
var cases = new[]
{
    Evaluate("face-touch", "Face touching", Body("A", Vector3d.Zero, Quaterniond.Identity), unit, Body("B", new Vector3d(1d, 0d, 0d), Quaterniond.Identity), unit, 0d),
    Evaluate("tolerance-gap", "Gap inside tolerance", Body("A", Vector3d.Zero, Quaterniond.Identity), unit, Body("B", new Vector3d(1.05d, 0d, 0d), Quaterniond.Identity), unit, 0.1d),
    Evaluate("separated", "Separated beyond tolerance", Body("A", Vector3d.Zero, Quaterniond.Identity), unit, Body("B", new Vector3d(1.2d, 0d, 0d), Quaterniond.Identity), unit, 0.1d),
    Evaluate("rotated-thin", "Rotated thin boxes", Body("A", Vector3d.Zero, Quaterniond.Identity), thin, Body("B", new Vector3d(0.2d, 0.2d, 0d), rotated), thin, 0d)
};
var document = new
{
    schemaVersion = 1,
    status = "computed-from-physics-model",
    modelId = "physics.collision.oriented-box-sat.v1",
    modelSource = "Physics/Collision/OrientedBoxContactDetector.cs",
    sourceRevision = Environment.GetEnvironmentVariable("PHYSICS_SOURCE_REVISION") ?? "working-tree",
    axisOrder = "A face axes, B face axes, then A×B cross-product axes; first strict minimum wins ties",
    units = new { position = "m", halfExtents = "m", velocity = "m/s", separation = "m", time = "s", normal = "unitless" },
    cases,
    limitations = new[]
    {
        "A null result means at least one SAT axis separates the boxes by more than contact tolerance.",
        "A reported result is a narrowphase contact candidate, not a clipped face manifold.",
        "The point is the midpoint of two extreme support points along the selected axis.",
        "No impulse, friction, restitution, depenetration, persistent support, or body-state mutation is performed."
    }
};
var json = JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
var path = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
File.WriteAllText(path, json);
Console.WriteLine("Wrote oriented-box SAT evidence: " + path);
return 0;

static object Evaluate(string id, string title, RigidBodyState a, Vector3d halfA, RigidBodyState b, Vector3d halfB, double tolerance)
{
    const long step = 4;
    const double elapsed = 0.4d;
    var observation = OrientedBoxContactDetector.Detect(id + "-contact", a, halfA, b, halfB, step, elapsed, tolerance);
    return new
    {
        id, title,
        inputs = new
        {
            bodyA = BodyRecord(a, halfA),
            bodyB = BodyRecord(b, halfB),
            stepIndex = step,
            elapsedTimeSeconds = elapsed,
            contactToleranceMetres = tolerance
        },
        classification = observation is null ? "Separated" : observation.Value.SignedSeparation > 0d ? "WithinTolerance" : observation.Value.SignedSeparation == 0d ? "Touching" : "Overlapping",
        observation = observation is null ? null : new
        {
            contactId = observation.Value.ContactId,
            bodyAId = observation.Value.BodyAId,
            bodyBId = observation.Value.BodyBId,
            pointMetres = Vec(observation.Value.Point),
            normalFromAToB = Vec(observation.Value.NormalFromAToB),
            relativeVelocityMetresPerSecond = Vec(observation.Value.RelativeVelocity),
            signedSeparationMetres = observation.Value.SignedSeparation,
            isActive = observation.Value.IsActive,
            stepIndex = observation.Value.StepIndex,
            elapsedTimeSeconds = observation.Value.ElapsedTime,
            isValid = observation.Value.IsValid
        }
    };
}
static object BodyRecord(RigidBodyState body, Vector3d halfExtents) => new
{
    id = body.BodyId,
    positionMetres = Vec(body.Pose.Position),
    orientationWxyz = new[] { body.Pose.Orientation.W, body.Pose.Orientation.X, body.Pose.Orientation.Y, body.Pose.Orientation.Z },
    linearVelocityMetresPerSecond = Vec(body.LinearVelocity),
    halfExtentsMetres = Vec(halfExtents)
};
static RigidBodyState Body(string id, Vector3d position, Quaterniond orientation) =>
    new(id, new Pose3d(position, orientation), Vector3d.Zero, Vector3d.Zero, 4, 0.4d);
static object Vec(Vector3d value) => new { x = value.X, y = value.Y, z = value.Z };
