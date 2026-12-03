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
    /// <summary>Gets the stable scenario identity.</summary>
    public string ScenarioId { get; }
    /// <summary>Gets the number of abstract instrumented bodies in the formation.</summary>
    public int EntityCount { get; }
    /// <summary>Gets the first body's world-frame formation position in metres.</summary>
    public Vector3d FormationOriginMetres { get; }
    /// <summary>Gets the centre-to-centre spacing along the positive X axis in metres.</summary>
    public double SpacingMetres { get; }
    /// <summary>Gets the common body mass in kilograms.</summary>
    public double MassKilograms { get; }
    /// <summary>Gets the common spherical collision radius in metres.</summary>
    public double SphereRadiusMetres { get; }
    /// <summary>Gets the world-frame centre of the bounded impulse selection region in metres.</summary>
    public Vector3d ImpulseCenterMetres { get; }
    /// <summary>Gets the inclusive body-centre selection radius in metres.</summary>
    public double ImpulseRadiusMetres { get; }
    /// <summary>Gets the instantaneous external impulse vector applied to each selected body in newton-seconds.</summary>
    public Vector3d ImpulseNewtonSeconds { get; }
    /// <summary>Gets the fixed timestep used for both world executions in seconds.</summary>
    public double DeltaTimeSeconds { get; }
    /// <summary>Gets the shared initial logical step index.</summary>
    public long InitialStepIndex { get; }
    /// <summary>Gets the shared initial elapsed logical time in seconds.</summary>
    public double InitialElapsedTimeSeconds { get; }

    /// <summary>Creates a validated deterministic formation and bounded impulse scenario.</summary>
    /// <param name="scenarioId">Stable scenario identity.</param>
    /// <param name="entityCount">Number of abstract instrumented sphere bodies.</param>
    /// <param name="formationOriginMetres">World-frame position of the first body in metres.</param>
    /// <param name="spacingMetres">Centre-to-centre spacing along positive X in metres.</param>
    /// <param name="massKilograms">Common positive body mass in kilograms.</param>
    /// <param name="sphereRadiusMetres">Common positive sphere radius in metres.</param>
    /// <param name="impulseCenterMetres">World-frame centre of the bounded selection region in metres.</param>
    /// <param name="impulseRadiusMetres">Non-negative inclusive selection radius in metres.</param>
    /// <param name="impulseNewtonSeconds">Non-zero external impulse applied to each selected body.</param>
    /// <param name="deltaTimeSeconds">Positive fixed timestep in seconds.</param>
    /// <param name="initialStepIndex">Shared initial logical step index.</param>
    /// <param name="initialElapsedTimeSeconds">Shared initial elapsed logical time in seconds.</param>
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
        if (!IsFinite(formationOriginMetres))
            throw new ArgumentOutOfRangeException(nameof(formationOriginMetres), "Formation origin components must be finite.");
        if (!IsFinite(impulseCenterMetres))
            throw new ArgumentOutOfRangeException(nameof(impulseCenterMetres), "Impulse centre components must be finite.");
        if (!double.IsFinite(spacingMetres) || spacingMetres <= 0d)
            throw new ArgumentOutOfRangeException(nameof(spacingMetres));
        if (!double.IsFinite(massKilograms) || massKilograms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(massKilograms));
        if (!double.IsFinite(sphereRadiusMetres) || sphereRadiusMetres <= 0d)
            throw new ArgumentOutOfRangeException(nameof(sphereRadiusMetres));
        if (spacingMetres <= 2d * sphereRadiusMetres)
            throw new ArgumentOutOfRangeException(nameof(spacingMetres), "Formation spacing must exceed the sphere diameter.");
        var formationExtentX = (entityCount - 1) * spacingMetres;
        if (!double.IsFinite(formationExtentX) ||
            !double.IsFinite(formationOriginMetres.X + formationExtentX))
            throw new ArgumentOutOfRangeException(nameof(spacingMetres), "Formation extent must remain finite.");
        if (!double.IsFinite(impulseRadiusMetres) || impulseRadiusMetres < 0d)
            throw new ArgumentOutOfRangeException(nameof(impulseRadiusMetres));
        if (!IsFinite(impulseNewtonSeconds))
            throw new ArgumentOutOfRangeException(nameof(impulseNewtonSeconds), "Impulse components must be finite.");
        if (impulseNewtonSeconds == Vector3d.Zero)
            throw new ArgumentException("The variant impulse vector must be non-zero.", nameof(impulseNewtonSeconds));
        if (!double.IsFinite(impulseNewtonSeconds.X / massKilograms) ||
            !double.IsFinite(impulseNewtonSeconds.Y / massKilograms) ||
            !double.IsFinite(impulseNewtonSeconds.Z / massKilograms))
            throw new ArgumentOutOfRangeException(nameof(impulseNewtonSeconds), "Impulse divided by mass must remain finite.");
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

    private static bool IsFinite(Vector3d value) =>
        double.IsFinite(value.X) && double.IsFinite(value.Y) && double.IsFinite(value.Z);
}

/// <summary>Per-entity comparison from the baseline and bounded-impulse runs.</summary>
public sealed record SoldierFieldEntityObservation
{
    /// <summary>Gets the stable body identity.</summary>
    public string BodyId { get; }
    /// <summary>Gets the body's initial world-frame position in metres.</summary>
    public Vector3d InitialPositionMetres { get; }
    /// <summary>Gets whether the body's centre was inside the bounded impulse selection region.</summary>
    public bool ImpulseApplied { get; }
    /// <summary>Gets the external impulse applied to this body in newton-seconds.</summary>
    public Vector3d AppliedImpulseNewtonSeconds { get; }
    /// <summary>Gets the final no-effect baseline position in metres.</summary>
    public Vector3d BaselinePositionMetres { get; }
    /// <summary>Gets the final impulse-variant position in metres.</summary>
    public Vector3d VariantPositionMetres { get; }
    /// <summary>Gets the final no-effect baseline velocity in metres per second.</summary>
    public Vector3d BaselineVelocityMetresPerSecond { get; }
    /// <summary>Gets the final impulse-variant velocity in metres per second.</summary>
    public Vector3d VariantVelocityMetresPerSecond { get; }

    /// <summary>Creates one immutable per-entity baseline/variant comparison.</summary>
    public SoldierFieldEntityObservation(
        string bodyId,
        Vector3d initialPositionMetres,
        bool impulseApplied,
        Vector3d appliedImpulseNewtonSeconds,
        Vector3d baselinePositionMetres,
        Vector3d variantPositionMetres,
        Vector3d baselineVelocityMetresPerSecond,
        Vector3d variantVelocityMetresPerSecond)
    {
        BodyId = bodyId;
        InitialPositionMetres = initialPositionMetres;
        ImpulseApplied = impulseApplied;
        AppliedImpulseNewtonSeconds = appliedImpulseNewtonSeconds;
        BaselinePositionMetres = baselinePositionMetres;
        VariantPositionMetres = variantPositionMetres;
        BaselineVelocityMetresPerSecond = baselineVelocityMetresPerSecond;
        VariantVelocityMetresPerSecond = variantVelocityMetresPerSecond;
    }
}

/// <summary>Immutable output from both production-stepper executions.</summary>
public sealed class SoldierFieldExperimentResult
{
    /// <summary>Gets the stable scenario identity.</summary>
    public string ScenarioId { get; }
    /// <summary>Gets the deterministic CPU world-step model identity.</summary>
    public string ModelId { get; }
    /// <summary>Gets the fixed world timestep in seconds.</summary>
    public double DeltaTimeSeconds { get; }
    /// <summary>Gets the minimum corner of the line-formation bounds in metres.</summary>
    public Vector3d FormationMinimumMetres { get; }
    /// <summary>Gets the maximum corner of the line-formation bounds in metres.</summary>
    public Vector3d FormationMaximumMetres { get; }
    /// <summary>Gets per-entity baseline and variant observations in stable ID order.</summary>
    public IReadOnlyList<SoldierFieldEntityObservation> Entities { get; }
    /// <summary>Gets the number of bodies selected by the bounded impulse field.</summary>
    public int ImpulseAppliedEntityCount { get; }
    /// <summary>Gets the final contact count from the no-effect baseline world.</summary>
    public int BaselineContactCount { get; }
    /// <summary>Gets the final contact count from the impulse-variant world.</summary>
    public int VariantContactCount { get; }
    /// <summary>Gets the baseline's final translational kinetic energy in joules.</summary>
    public double BaselineKineticEnergyJoules { get; }
    /// <summary>Gets the variant's final translational kinetic energy in joules.</summary>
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
    /// <summary>Executes the baseline and bounded-impulse variant through the production deterministic CPU world stepper.</summary>
    /// <param name="configuration">Validated formation, impulse, and timestep inputs.</param>
    /// <returns>Immutable per-entity observations and aggregate baseline/variant metrics.</returns>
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
            var definition = new CpuWorldBodyDefinition(
                id, configuration.MassKilograms, configuration.SphereRadiusMetres, Vector3d.Zero);
            var baselineState = new RigidBodyState(
                id, new Pose3d(position, Quaterniond.Identity), Vector3d.Zero, Vector3d.Zero,
                configuration.InitialStepIndex, configuration.InitialElapsedTimeSeconds);
            var variantState = LinearImpulseApplier.Apply(
                baselineState, configuration.MassKilograms, impulse);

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
