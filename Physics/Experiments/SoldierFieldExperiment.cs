using System.Collections.ObjectModel;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;
using TheSingularityWorkshop.Physics.World;

namespace TheSingularityWorkshop.Physics.Experiments;

/// <summary>
/// Declared inputs for a deterministic abstract-body formation and bounded external impulse experiment.
/// </summary>
/// <remarks>
/// The impulse is an instantaneous external event applied to each selected body's initial velocity
/// as delta-v = impulse / mass. It is not a blast-pressure, detonation, fragment, or injury model.
/// </remarks>
public sealed record SoldierFieldExperimentConfiguration
{
    public string ScenarioId { get; }
    public int EntityCount { get; }
    public Vector3d FormationOriginMetres { get; }
    public double SpacingMetres { get; }
    public double MassKilograms { get; }
    public double SphereRadiusMetres { get; }
    public Vector3d ImpulseCenterMetres { get; }
    public double ImpulseRadiusMetres { get; }
    public Vector3d ImpulseNewtonSeconds { get; }
    public double DeltaTimeSeconds { get; }
    public long InitialStepIndex { get; }
    public double InitialElapsedTimeSeconds { get; }

    public SoldierFieldExperimentConfiguration(
        string scenarioId,
        int entityCount,
        Vector3d formationOriginMetres,
        double spacingMetres,
        double massKilograms,
        double sphereRadiusMetres,
        Vector3d impulseCenterMetres,
        double impulseRadiusMetres,
        Vector3d impulseNewtonSeconds,
        double deltaTimeSeconds,
        long initialStepIndex = 0,
        double initialElapsedTimeSeconds = 0d)
    {
        if (string.IsNullOrWhiteSpace(scenarioId))
            throw new ArgumentException("A stable scenario identity is required.", nameof(scenarioId));
        if (entityCount < 1 || entityCount > 4096)
            throw new ArgumentOutOfRangeException(nameof(entityCount), "Entity count must be within [1, 4096].");
        if (!double.IsFinite(spacingMetres) || spacingMetres <= 0d)
            throw new ArgumentOutOfRangeException(nameof(spacingMetres));
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massKilograms));
        if (!double.IsFinite(sphereRadiusMetres) || sphereRadiusMetres <= 0d)
            throw new ArgumentOutOfRangeException(nameof(sphereRadiusMetres));
        if (spacingMetres <= 2d * sphereRadiusMetres)
            throw new ArgumentOutOfRangeException(nameof(spacingMetres), "Formation spacing must exceed the sphere diameter.");
        if (!double.IsFinite(impulseRadiusMetres) || impulseRadiusMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(impulseRadiusMetres));
        if (impulseNewtonSeconds == Vector3d.Zero)
            throw new ArgumentException("The variant impulse vector must be non-zero.", nameof(impulseNewtonSeconds));
        if (!double.IsFinite(deltaTimeSeconds) || deltaTimeSeconds <= 0d)
            throw new ArgumentOutOfRangeException(nameof(deltaTimeSeconds));
        if (initialStepIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(initialStepIndex));
        if (!double.IsFinite(initialElapsedTimeSeconds) || initialElapsedTimeSeconds < 0d)
            throw new ArgumentOutOfRangeException(nameof(initialElapsedTimeSeconds));

        ScenarioId = scenarioId;
        EntityCount = entityCount;
        FormationOriginMetres = formationOriginMetres;
        SpacingMetres = spacingMetres;
        MassKilograms = massKilograms;
        SphereRadiusMetres = sphereRadiusMetres;
        ImpulseCenterMetres = impulseCenterMetres;
        ImpulseRadiusMetres = impulseRadiusMetres;
        ImpulseNewtonSeconds = impulseNewtonSeconds;
        DeltaTimeSeconds = deltaTimeSeconds;
        InitialStepIndex = initialStepIndex;
        InitialElapsedTimeSeconds = initialElapsedTimeSeconds;
    }
}

/// <summary>Per-entity comparison from the baseline and bounded-impulse runs.</summary>
public sealed record SoldierFieldEntityObservation(
    string BodyId,
    Vector3d InitialPositionMetres,
    bool ImpulseApplied,
    Vector3d AppliedImpulseNewtonSeconds,
    Vector3d BaselinePositionMetres,
    Vector3d VariantPositionMetres,
    Vector3d BaselineVelocityMetresPerSecond,
    Vector3d VariantVelocityMetresPerSecond);

/// <summary>Immutable output from both production-stepper executions.</summary>
public sealed class SoldierFieldExperimentResult
{
    public string ScenarioId { get; }
    public string ModelId { get; }
    public double DeltaTimeSeconds { get; }
    public Vector3d FormationMinimumMetres { get; }
    public Vector3d FormationMaximumMetres { get; }
    public IReadOnlyList<SoldierFieldEntityObservation> Entities { get; }
    public int ImpulseAppliedEntityCount { get; }
    public int BaselineContactCount { get; }
    public int VariantContactCount { get; }
    public double BaselineKineticEnergyJoules { get; }
    public double VariantKineticEnergyJoules { get; }

    internal SoldierFieldExperimentResult(
        string scenarioId,
        string modelId,
        double deltaTimeSeconds,
        Vector3d formationMinimumMetres,
        Vector3d formationMaximumMetres,
        IEnumerable<SoldierFieldEntityObservation> entities,
        int impulseAppliedEntityCount,
        CpuWorldStepResult baseline,
        CpuWorldStepResult variant)
    {
        ScenarioId = scenarioId;
        ModelId = modelId;
        DeltaTimeSeconds = deltaTimeSeconds;
        FormationMinimumMetres = formationMinimumMetres;
        FormationMaximumMetres = formationMaximumMetres;
        Entities = new ReadOnlyCollection<SoldierFieldEntityObservation>(entities.ToArray());
        ImpulseAppliedEntityCount = impulseAppliedEntityCount;
        BaselineContactCount = baseline.Contacts.Count;
        VariantContactCount = variant.Contacts.Count;
        BaselineKineticEnergyJoules = baseline.Diagnostics.KineticEnergyAfterJoules;
        VariantKineticEnergyJoules = variant.Diagnostics.KineticEnergyAfterJoules;
    }
}

/// <summary>
/// Runs a deterministic line formation through a no-effect baseline and a bounded external-impulse variant.
/// </summary>
/// <remarks>
/// Bodies are abstract instrumented spheres, not biological or tactical entities. The impulse field applies
/// the same declared impulse vector to each body whose centre lies within the configured radius. Both runs
/// use the production deterministic CPU world stepper. The operation does not model propagation, pressure,
/// detonation, fragments, thermal exposure, injury, or real-world weapon behavior.
/// </remarks>
public static class SoldierFieldExperiment
{
    public static SoldierFieldExperimentResult Run(SoldierFieldExperimentConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var definitions = new CpuWorldBody[configuration.EntityCount];
        var variantInputs = new CpuWorldBody[configuration.EntityCount];
        var initialPositions = new Vector3d[configuration.EntityCount];
        var applied = new bool[configuration.EntityCount];
        var appliedImpulses = new Vector3d[configuration.EntityCount];

        for (var i = 0; i < configuration.EntityCount; i++)
        {
            var id = $"dummy-{i:D4}";
            var position = configuration.FormationOriginMetres +
                new Vector3d(i * configuration.SpacingMetres, 0d, 0d);
            var selected = Vector3d.Distance(position, configuration.ImpulseCenterMetres) <= configuration.ImpulseRadiusMetres;
            var impulse = selected ? configuration.ImpulseNewtonSeconds : Vector3d.Zero;
            var initialVelocity = impulse / configuration.MassKilograms;

            var definition = new CpuWorldBodyDefinition(
                id, configuration.MassKilograms, configuration.SphereRadiusMetres, Vector3d.Zero);
            var baselineState = new RigidBodyState(
                id, new Pose3d(position, Quaterniond.Identity), Vector3d.Zero, Vector3d.Zero,
                configuration.InitialStepIndex, configuration.InitialElapsedTimeSeconds);
            var variantState = new RigidBodyState(
                id, new Pose3d(position, Quaterniond.Identity), initialVelocity, Vector3d.Zero,
                configuration.InitialStepIndex, configuration.InitialElapsedTimeSeconds);

            definitions[i] = new CpuWorldBody(definition, baselineState);
            variantInputs[i] = new CpuWorldBody(definition, variantState);
            initialPositions[i] = position;
            applied[i] = selected;
            appliedImpulses[i] = impulse;
        }

        var modelId = "experiments.soldier-field-bounded-impulse";
        var world = new CpuWorldConfiguration(modelId, configuration.DeltaTimeSeconds);
        var baseline = DeterministicCpuWorldStepper.Step(world, definitions);
        var variant = DeterministicCpuWorldStepper.Step(world, variantInputs);
        var baselineById = baseline.Bodies.ToDictionary(body => body.BodyId, StringComparer.Ordinal);
        var variantById = variant.Bodies.ToDictionary(body => body.BodyId, StringComparer.Ordinal);

        var observations = new SoldierFieldEntityObservation[configuration.EntityCount];
        for (var i = 0; i < observations.Length; i++)
        {
            var id = $"dummy-{i:D4}";
            var baselineBody = baselineById[id];
            var variantBody = variantById[id];
            observations[i] = new SoldierFieldEntityObservation(
                id,
                initialPositions[i],
                applied[i],
                appliedImpulses[i],
                baselineBody.Pose.Position,
                variantBody.Pose.Position,
                baselineBody.LinearVelocity,
                variantBody.LinearVelocity);
        }

        var maximumX = configuration.FormationOriginMetres.X +
            ((configuration.EntityCount - 1) * configuration.SpacingMetres);
        var minimum = configuration.FormationOriginMetres;
        var maximum = new Vector3d(maximumX, minimum.Y, minimum.Z);

        return new SoldierFieldExperimentResult(
            configuration.ScenarioId,
            modelId,
            configuration.DeltaTimeSeconds,
            minimum,
            maximum,
            observations,
            applied.Count(value => value),
            baseline,
            variant);
    }
}
