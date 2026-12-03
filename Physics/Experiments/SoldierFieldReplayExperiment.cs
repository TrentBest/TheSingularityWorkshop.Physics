using System.Collections.ObjectModel;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;
using TheSingularityWorkshop.Physics.World;

namespace TheSingularityWorkshop.Physics.Experiments;

/// <summary>Per-body comparison captured after one replay timestep.</summary>
public sealed class SoldierFieldReplayEntityObservation
{
    /// <summary>Gets the stable abstract-body identity.</summary>
    public string BodyId { get; }
    /// <summary>Gets whether the declared impulse was applied when the replay's initial state was prepared.</summary>
    public bool ImpulseAppliedInInitialState { get; }
    /// <summary>Gets the impulse applied before the first replay step, in newton-seconds.</summary>
    public Vector3d AppliedImpulseNewtonSeconds { get; }
    /// <summary>Gets the baseline position after this step, in metres.</summary>
    public Vector3d BaselinePositionMetres { get; }
    /// <summary>Gets the variant position after this step, in metres.</summary>
    public Vector3d VariantPositionMetres { get; }
    /// <summary>Gets the baseline linear velocity after this step, in metres per second.</summary>
    public Vector3d BaselineVelocityMetresPerSecond { get; }
    /// <summary>Gets the variant linear velocity after this step, in metres per second.</summary>
    public Vector3d VariantVelocityMetresPerSecond { get; }

    internal SoldierFieldReplayEntityObservation(
        string bodyId,
        bool impulseAppliedInInitialState,
        Vector3d appliedImpulseNewtonSeconds,
        Vector3d baselinePositionMetres,
        Vector3d variantPositionMetres,
        Vector3d baselineVelocityMetresPerSecond,
        Vector3d variantVelocityMetresPerSecond)
    {
        BodyId = bodyId;
        ImpulseAppliedInInitialState = impulseAppliedInInitialState;
        AppliedImpulseNewtonSeconds = appliedImpulseNewtonSeconds;
        BaselinePositionMetres = baselinePositionMetres;
        VariantPositionMetres = variantPositionMetres;
        BaselineVelocityMetresPerSecond = baselineVelocityMetresPerSecond;
        VariantVelocityMetresPerSecond = variantVelocityMetresPerSecond;
    }
}

/// <summary>Immutable per-step observations and diagnostics for both replay worlds.</summary>
public sealed class SoldierFieldReplayStepObservation
{
    /// <summary>Gets the committed logical step index.</summary>
    public long StepIndex { get; }
    /// <summary>Gets the committed elapsed logical time in seconds.</summary>
    public double ElapsedTimeSeconds { get; }
    /// <summary>Gets the baseline contact count for this step.</summary>
    public int BaselineContactCount { get; }
    /// <summary>Gets the impulse-variant contact count for this step.</summary>
    public int VariantContactCount { get; }
    /// <summary>Gets the baseline kinetic energy before this step, in joules.</summary>
    public double BaselineKineticEnergyBeforeJoules { get; }
    /// <summary>Gets the baseline kinetic energy after this step, in joules.</summary>
    public double BaselineKineticEnergyAfterJoules { get; }
    /// <summary>Gets the variant kinetic energy before this step, in joules.</summary>
    public double VariantKineticEnergyBeforeJoules { get; }
    /// <summary>Gets the variant kinetic energy after this step, in joules.</summary>
    public double VariantKineticEnergyAfterJoules { get; }
    /// <summary>Gets the baseline momentum-accounting residual for this step, in kg·m/s.</summary>
    public Vector3d BaselineMomentumResidualKilogramMetresPerSecond { get; }
    /// <summary>Gets the variant momentum-accounting residual for this step, in kg·m/s.</summary>
    public Vector3d VariantMomentumResidualKilogramMetresPerSecond { get; }
    /// <summary>Gets stable-ID per-body observations after this step.</summary>
    public IReadOnlyList<SoldierFieldReplayEntityObservation> Entities { get; }

    internal SoldierFieldReplayStepObservation(
        CpuWorldStepResult baseline,
        CpuWorldStepResult variant,
        IEnumerable<SoldierFieldReplayEntityObservation> entities)
    {
        StepIndex = baseline.StepIndex;
        ElapsedTimeSeconds = baseline.ElapsedTimeSeconds;
        BaselineContactCount = baseline.Contacts.Count;
        VariantContactCount = variant.Contacts.Count;
        BaselineKineticEnergyBeforeJoules = baseline.Diagnostics.KineticEnergyBeforeJoules;
        BaselineKineticEnergyAfterJoules = baseline.Diagnostics.KineticEnergyAfterJoules;
        VariantKineticEnergyBeforeJoules = variant.Diagnostics.KineticEnergyBeforeJoules;
        VariantKineticEnergyAfterJoules = variant.Diagnostics.KineticEnergyAfterJoules;
        BaselineMomentumResidualKilogramMetresPerSecond =
            baseline.Diagnostics.MomentumResidualKilogramMetresPerSecond;
        VariantMomentumResidualKilogramMetresPerSecond =
            variant.Diagnostics.MomentumResidualKilogramMetresPerSecond;
        Entities = new ReadOnlyCollection<SoldierFieldReplayEntityObservation>(entities.ToArray());
    }
}

/// <summary>Immutable output from a deterministic fixed-step soldier-field replay.</summary>
public sealed class SoldierFieldReplayResult
{
    /// <summary>Gets the stable scenario identity.</summary>
    public string ScenarioId { get; }
    /// <summary>Gets the deterministic CPU world model identity.</summary>
    public string ModelId { get; }
    /// <summary>Gets the number of fixed steps completed in each world.</summary>
    public int StepCount { get; }
    /// <summary>Gets the ordered baseline/variant observations, one entry per completed logical step.</summary>
    public IReadOnlyList<SoldierFieldReplayStepObservation> Steps { get; }
    /// <summary>Gets the final per-entity comparison in stable ID order.</summary>
    public IReadOnlyList<SoldierFieldReplayEntityObservation> FinalEntities { get; }
    /// <summary>Gets the explicit limitations inherited from the deterministic CPU world stepper.</summary>
    public IReadOnlyList<CpuWorldStepLimitation> Limitations { get; }

    internal SoldierFieldReplayResult(
        string scenarioId,
        string modelId,
        IEnumerable<SoldierFieldReplayStepObservation> steps)
    {
        ScenarioId = scenarioId;
        ModelId = modelId;
        var orderedSteps = steps.ToArray();
        Steps = new ReadOnlyCollection<SoldierFieldReplayStepObservation>(orderedSteps);
        StepCount = orderedSteps.Length;
        FinalEntities = orderedSteps[^1].Entities;
        Limitations = Array.AsReadOnly(Enum.GetValues<CpuWorldStepLimitation>());
    }
}

/// <summary>Runs a deterministic baseline and one-time impulse variant over repeated fixed timesteps.</summary>
/// <remarks>
/// The configured impulse is applied once while preparing the variant's initial state. Both worlds then
/// advance independently through the production deterministic CPU world stepper. No effect is reapplied
/// between steps. This composes the existing stepper; it does not add a new integrator or contact solver.
/// </remarks>
public static class SoldierFieldReplayExperiment
{
    /// <summary>Executes a deterministic baseline/impulse replay for the requested number of fixed steps.</summary>
    /// <param name="configuration">Validated abstract formation and bounded impulse inputs.</param>
    /// <param name="stepCount">Number of fixed logical steps, from 1 through 10,000.</param>
    /// <returns>Ordered per-step diagnostics and per-entity baseline/variant observations.</returns>
    public static SoldierFieldReplayResult Run(
        SoldierFieldExperimentConfiguration configuration,
        int stepCount)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        if (stepCount is < 1 or > 10_000)
            throw new ArgumentOutOfRangeException(nameof(stepCount), "Replay step count must be within [1, 10000].");
        if (configuration.InitialStepIndex > long.MaxValue - stepCount)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Replay would overflow the logical step index.");
        var finalElapsedTimeSeconds = configuration.InitialElapsedTimeSeconds +
            (configuration.DeltaTimeSeconds * stepCount);
        if (!double.IsFinite(finalElapsedTimeSeconds) ||
            configuration.InitialElapsedTimeSeconds + configuration.DeltaTimeSeconds <=
            configuration.InitialElapsedTimeSeconds)
            throw new ArgumentOutOfRangeException(nameof(configuration), "Replay elapsed time must remain finite and advance on every step.");

        var definitions = new Dictionary<string, CpuWorldBodyDefinition>(StringComparer.Ordinal);
        var baselineBodies = new CpuWorldBody[configuration.EntityCount];
        var variantBodies = new CpuWorldBody[configuration.EntityCount];
        var impulseSelected = new bool[configuration.EntityCount];
        var appliedImpulses = new Vector3d[configuration.EntityCount];

        for (var i = 0; i < configuration.EntityCount; i++)
        {
            var id = $"dummy-{i:D4}";
            var position = configuration.FormationOriginMetres +
                new Vector3d(i * configuration.SpacingMetres, 0d, 0d);
            var selected = Vector3d.Distance(position, configuration.ImpulseCenterMetres) <=
                configuration.ImpulseRadiusMetres;
            var impulse = selected ? configuration.ImpulseNewtonSeconds : Vector3d.Zero;
            var definition = new CpuWorldBodyDefinition(
                id, configuration.MassKilograms, configuration.SphereRadiusMetres, Vector3d.Zero);
            var initialState = new RigidBodyState(
                id, new Pose3d(position, Quaterniond.Identity), Vector3d.Zero, Vector3d.Zero,
                configuration.InitialStepIndex, configuration.InitialElapsedTimeSeconds);

            definitions.Add(id, definition);
            baselineBodies[i] = new CpuWorldBody(definition, initialState);
            variantBodies[i] = new CpuWorldBody(
                definition,
                LinearImpulseApplier.Apply(initialState, configuration.MassKilograms, impulse));
            impulseSelected[i] = selected;
            appliedImpulses[i] = impulse;
        }

        const string modelId = "experiments.soldier-field-bounded-impulse-replay";
        var world = new CpuWorldConfiguration(modelId, configuration.DeltaTimeSeconds);
        var observations = new SoldierFieldReplayStepObservation[stepCount];

        for (var step = 0; step < stepCount; step++)
        {
            var baseline = DeterministicCpuWorldStepper.Step(world, baselineBodies);
            var variant = DeterministicCpuWorldStepper.Step(world, variantBodies);
            var baselineById = baseline.Bodies.ToDictionary(body => body.BodyId, StringComparer.Ordinal);
            var variantById = variant.Bodies.ToDictionary(body => body.BodyId, StringComparer.Ordinal);
            var entityObservations = new SoldierFieldReplayEntityObservation[configuration.EntityCount];

            for (var i = 0; i < entityObservations.Length; i++)
            {
                var id = $"dummy-{i:D4}";
                var baselineBody = baselineById[id];
                var variantBody = variantById[id];
                entityObservations[i] = new SoldierFieldReplayEntityObservation(
                    id,
                    impulseSelected[i],
                    appliedImpulses[i],
                    baselineBody.Pose.Position,
                    variantBody.Pose.Position,
                    baselineBody.LinearVelocity,
                    variantBody.LinearVelocity);
            }

            observations[step] = new SoldierFieldReplayStepObservation(
                baseline, variant, entityObservations);
            baselineBodies = baseline.Bodies
                .Select(body => new CpuWorldBody(definitions[body.BodyId], body)).ToArray();
            variantBodies = variant.Bodies
                .Select(body => new CpuWorldBody(definitions[body.BodyId], body)).ToArray();
        }

        return new SoldierFieldReplayResult(configuration.ScenarioId, modelId, observations);
    }
}
