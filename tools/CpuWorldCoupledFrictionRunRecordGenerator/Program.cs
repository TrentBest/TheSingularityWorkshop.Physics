using System.Text.Json;
using System.Text.Json.Nodes;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Materials;
using TheSingularityWorkshop.Physics.Spatial;
using TheSingularityWorkshop.Physics.World;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--check"))
{
    Console.Error.WriteLine("Usage: CpuWorldCoupledFrictionRunRecordGenerator <output.json> [--check]");
    return 2;
}

var record = new
{
    schema = "the-singularity-workshop.physics.cpu-world-coupled-friction.v1",
    model = new
    {
        modelId = "coupled-sphere-world-v1",
        integrator = "semi-implicit-euler",
        timestepSeconds = 0.01d,
        restitution = 0d,
        inertiaModel = "homogeneous-solid-sphere",
        inertiaFormula = "I = 2/5 m r^2",
        angularMomentumReferenceOriginWorldMetres = Vec(Vector3d.Zero),
        contactPolicy = "explicit-unordered-body-pair-assignment",
        solver = "coupled-normal-tangent-coulomb-single-contact"
    },
    material = new
    {
        materialId = "fixture-solid",
        evidenceStatus = PropertyEvidenceStatus.Illustrative.ToString(),
        sourceId = "cpu-world-coupled-friction-run-record-generator",
        sourceVersion = "1",
        validityConditions = "Illustrative deterministic fixture; not empirical material data.",
        staticCoefficient = 0.8d,
        dynamicCoefficient = 0.4d,
        unit = "1"
    },
    scenarios = new[]
    {
        RunScenario("static-sticking-tangential-slip",
            new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 1d, 0d), -0.01d),
        RunScenario("dynamic-sliding",
            new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 10d, 0d), 0d),
        RunScenario("pure-normal-impact",
            new Vector3d(1d, 0d, 0d), new Vector3d(-1d, 0d, 0d), 0d)
    },
    limitations = new[]
    {
        "sphere-only-contact-geometry",
        "one-isolated-contact-per-body",
        "discrete-endpoint-narrowphase",
        "linear-swept-bounds-only",
        "no-persistent-contact-cache",
        "no-static-or-kinematic-body-kind",
        "no-rolling-or-torsional-friction",
        "homogeneous-solid-sphere-inertia-assumption",
        "illustrative-friction-coefficients-not-measured-material-data"
    }
};

var json = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
var path = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
if (args.Length == 2 && args[1] == "--check")
{
    if (!File.Exists(path))
    {
        Console.Error.WriteLine($"Committed coupled-friction world run record is missing: {path}");
        return 1;
    }

    var committed = JsonNode.Parse(File.ReadAllText(path));
    var generated = JsonNode.Parse(json);
    if (!JsonNode.DeepEquals(committed, generated))
    {
        Console.Error.WriteLine("Coupled-friction world run record differs from current Physics output.");
        return 1;
    }

    Console.WriteLine("Coupled-friction world run record matches current Physics output.");
    return 0;
}

File.WriteAllText(path, json);
Console.WriteLine($"Wrote coupled-friction world run record: {path}");
return 0;

static object RunScenario(string scenarioId, Vector3d velocityA, Vector3d velocityB, double bodyBInitialY)
{
    var bodies = new[]
    {
        Body("a", new Vector3d(-0.5d, 0d, 0d), velocityA),
        Body("b", new Vector3d(0.5d, bodyBInitialY, 0d), velocityB)
    };
    var result = DeterministicCpuWorldStepper.Step(
        new CpuWorldConfiguration(
            "coupled-sphere-world-v1", 0.01d, restitution: 0d,
            penetrationSlopMetres: 0d, correctionFraction: 0.8d,
            maximumCorrectionMetres: 0.2d),
        bodies,
        Policy());

    return new
    {
        scenarioId,
        inputBodies = bodies.Select(body => new
        {
            bodyId = body.Definition.BodyId,
            massKilograms = body.Definition.MassKilograms,
            sphereRadiusMetres = body.Definition.SphereRadiusMetres,
            constantAccelerationMetresPerSecondSquared = Vec(body.Definition.ConstantAccelerationMetresPerSecondSquared),
            stepIndex = body.State.StepIndex,
            elapsedTimeSeconds = body.State.ElapsedTime,
            positionMetres = Vec(body.State.Pose.Position),
            linearVelocityMetresPerSecond = Vec(body.State.LinearVelocity),
            angularVelocityRadiansPerSecond = Vec(body.State.AngularVelocity),
            orientationWxyz = Quat(body.State.Pose.Orientation)
        }),
        outputBodies = result.Bodies.Select(body => new
        {
            bodyId = body.BodyId,
            stepIndex = body.StepIndex,
            elapsedTimeSeconds = body.ElapsedTime,
            positionMetres = Vec(body.Pose.Position),
            linearVelocityMetresPerSecond = Vec(body.LinearVelocity),
            angularVelocityRadiansPerSecond = Vec(body.AngularVelocity),
            orientationWxyz = Quat(body.Pose.Orientation)
        }),
        contacts = result.Contacts.Select(contact => new
        {
            contactId = contact.ContactId,
            bodyAId = contact.BodyAId,
            bodyBId = contact.BodyBId,
            pointMetres = Vec(contact.Point),
            normalFromAToB = Vec(contact.NormalFromAToB),
            relativeVelocityMetresPerSecond = Vec(contact.RelativeVelocity),
            signedSeparationMetres = contact.SignedSeparation,
            normalImpulseNewtonSeconds = contact.NormalImpulseNewtonSeconds,
            normalForceNewtons = contact.NormalForceNewtons,
            stepIndex = contact.StepIndex,
            elapsedTimeSeconds = contact.ElapsedTime
        }),
        contactResponses = result.ContactResponses.Select(response => new
        {
            contactId = response.ContactId,
            materialId = response.MaterialId,
            frictionRegime = response.FrictionRegime.ToString(),
            impulseCoordinatesNewtonSeconds = Vec(response.ImpulseCoordinatesNewtonSeconds),
            impulseOnBodyBWorldNewtonSeconds = Vec(response.ImpulseOnBodyBWorldNewtonSeconds),
            angularImpulseOnBodyANewtonMetreSeconds = Vec(response.AngularImpulseOnBodyANewtonMetreSeconds),
            angularImpulseOnBodyBNewtonMetreSeconds = Vec(response.AngularImpulseOnBodyBNewtonMetreSeconds),
            iterations = response.Iterations,
            residual = response.Residual,
            staticCoefficient = response.StaticCoefficient,
            dynamicCoefficient = response.DynamicCoefficient
        }),
        diagnostics = new
        {
            broadphaseCandidateCount = result.Diagnostics.BroadphaseCandidateCount,
            endpointContactCount = result.Diagnostics.EndpointContactCount,
            resolvedContactCount = result.Diagnostics.ResolvedContactCount,
            totalPositionCorrectionMetres = result.Diagnostics.TotalPositionCorrectionMetres,
            momentumResidualKilogramMetresPerSecond = Vec(result.Diagnostics.MomentumResidualKilogramMetresPerSecond),
            kineticEnergyBeforeJoules = result.Diagnostics.KineticEnergyBeforeJoules,
            kineticEnergyAfterJoules = result.Diagnostics.KineticEnergyAfterJoules,
            kineticEnergyChangeJoules = result.Diagnostics.KineticEnergyChangeJoules,
            rotationalKineticEnergyBeforeJoules = result.Diagnostics.RotationalKineticEnergyBeforeJoules,
            rotationalKineticEnergyAfterJoules = result.Diagnostics.RotationalKineticEnergyAfterJoules,
            rotationalKineticEnergyChangeJoules = result.Diagnostics.RotationalKineticEnergyChangeJoules,
            angularMomentumReferenceOriginWorldMetres = Vec(result.Diagnostics.AngularMomentumReferenceOriginWorldMetres),
            angularMomentumResidualKilogramMetreSquaredPerSecond = Vec(result.Diagnostics.AngularMomentumResidualKilogramMetreSquaredPerSecond!.Value),
            externalAngularImpulseKilogramMetreSquaredPerSecond = Vec(result.Diagnostics.ExternalAngularImpulseKilogramMetreSquaredPerSecond!.Value),
            positionCorrectionAngularMomentumChangeKilogramMetreSquaredPerSecond = Vec(result.Diagnostics.PositionCorrectionAngularMomentumChangeKilogramMetreSquaredPerSecond!.Value)
        },
        limitations = result.Limitations.Select(limitation => limitation.ToString())
    };
}

static CpuWorldBody Body(string id, Vector3d position, Vector3d velocity)
{
    var definition = new CpuWorldBodyDefinition(id, 1d, 0.5d, Vector3d.Zero);
    var state = new RigidBodyState(id, new Pose3d(position, Quaterniond.Identity),
        velocity, Vector3d.Zero, 0, 0d);
    return new CpuWorldBody(definition, state);
}

static CpuWorldContactMaterialPolicy Policy() =>
    new([new CpuWorldContactMaterialAssignment("a", "b", Friction())]);

static ContactFrictionDefinition Friction() =>
    new(Property(ContactFrictionDefinition.StaticCoefficientPropertyId, 0.8d),
        Property(ContactFrictionDefinition.DynamicCoefficientPropertyId, 0.4d));

static MaterialPropertyDefinition Property(string propertyId, double value) =>
    new("fixture-solid", propertyId, value, "1", PropertyEvidenceStatus.Illustrative,
        "cpu-world-coupled-friction-run-record-generator", "1", "test-condition", "1",
        0d, 2d, "Illustrative deterministic fixture; not empirical material data.");

static object Vec(Vector3d value) => new { x = value.X, y = value.Y, z = value.Z };
static object Quat(Quaterniond value) => new { w = value.W, x = value.X, y = value.Y, z = value.Z };
