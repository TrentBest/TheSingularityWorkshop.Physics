using System.Text.Json;
using TheSingularityWorkshop.Physics.Experiments;
using TheSingularityWorkshop.Physics.Spatial;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--check"))
{
    Console.Error.WriteLine("Usage: SoldierFieldRunRecordGenerator <output.json> [--check]");
    return 2;
}

var configuration = new SoldierFieldExperimentConfiguration(
    "soldier-field-line-formation-v1",
    entityCount: 5,
    formationOriginMetres: Vector3d.Zero,
    spacingMetres: 2d,
    massKilograms: 2d,
    sphereRadiusMetres: 0.25d,
    impulseCenterMetres: new Vector3d(4d, 0d, 0d),
    impulseRadiusMetres: 2.1d,
    impulseNewtonSeconds: new Vector3d(4d, 0d, 0d),
    deltaTimeSeconds: 0.1d);

var result = SoldierFieldExperiment.Run(configuration);
var record = new
{
    schemaVersion = 1,
    modelId = result.ModelId,
    modelVersion = 1,
    status = "computed",
    units = new
    {
        length = "m",
        mass = "kg",
        time = "s",
        velocity = "m/s",
        impulse = "N*s",
        energy = "J"
    },
    definition = new
    {
        scenarioId = result.ScenarioId,
        entityCount = configuration.EntityCount,
        formation = new
        {
            type = "deterministic-x-axis-line",
            originMetres = Vec(configuration.FormationOriginMetres),
            spacingMetres = configuration.SpacingMetres,
            minimumMetres = Vec(result.FormationMinimumMetres),
            maximumMetres = Vec(result.FormationMaximumMetres),
            sphereRadiusMetres = configuration.SphereRadiusMetres,
            massKilograms = configuration.MassKilograms
        },
        impulseField = new
        {
            type = "uniform-instantaneous-external-impulse-within-centre-radius",
            centreMetres = Vec(configuration.ImpulseCenterMetres),
            radiusMetres = configuration.ImpulseRadiusMetres,
            impulseNewtonSeconds = Vec(configuration.ImpulseNewtonSeconds),
            selectionRule = "body-centre distance less than or equal to radius",
            velocityChangeRule = "delta-v = impulse / mass"
        },
        deltaTimeSeconds = result.DeltaTimeSeconds,
        initialStepIndex = configuration.InitialStepIndex,
        initialElapsedTimeSeconds = configuration.InitialElapsedTimeSeconds
    },
    result = new
    {
        impulseAppliedEntityCount = result.ImpulseAppliedEntityCount,
        baselineContactCount = result.BaselineContactCount,
        variantContactCount = result.VariantContactCount,
        baselineKineticEnergyJoules = result.BaselineKineticEnergyJoules,
        variantKineticEnergyJoules = result.VariantKineticEnergyJoules,
        entities = result.Entities.Select(entity => new
        {
            bodyId = entity.BodyId,
            initialPositionMetres = Vec(entity.InitialPositionMetres),
            impulseApplied = entity.ImpulseApplied,
            appliedImpulseNewtonSeconds = Vec(entity.AppliedImpulseNewtonSeconds),
            baselinePositionMetres = Vec(entity.BaselinePositionMetres),
            variantPositionMetres = Vec(entity.VariantPositionMetres),
            baselineVelocityMetresPerSecond = Vec(entity.BaselineVelocityMetresPerSecond),
            variantVelocityMetresPerSecond = Vec(entity.VariantVelocityMetresPerSecond)
        }).ToArray()
    },
    limitations = new[]
    {
        "Abstract instrumented sphere bodies only; no biological or tactical entities.",
        "The configured impulse is an instantaneous external event, not a blast-pressure or detonation model.",
        "No propagation, pressure field, fragments, thermal exposure, injury, or real-world weapon behavior.",
        "Both baseline and variant use the deterministic CPU sphere-world stepper and inherit its documented contact and integration limitations."
    }
};

var json = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
var path = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(path)!);
if (File.Exists(path) && args.Length == 2 && args[1] == "--check")
{
    if (File.ReadAllText(path) != json)
    {
        Console.Error.WriteLine("Soldier-field run record differs from current Physics experiment output.");
        return 1;
    }
    Console.WriteLine("Soldier-field run record matches current Physics experiment output.");
    return 0;
}
File.WriteAllText(path, json);
Console.WriteLine($"Wrote soldier-field run record: {path}");
return 0;

static object Vec(Vector3d value) => new { x = value.X, y = value.Y, z = value.Z };
