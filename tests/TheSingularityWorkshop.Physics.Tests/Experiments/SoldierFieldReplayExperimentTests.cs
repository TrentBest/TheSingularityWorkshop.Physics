using NUnit.Framework;
using TheSingularityWorkshop.Physics.Experiments;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Experiments;

[TestFixture]
public sealed class SoldierFieldReplayExperimentTests
{
    private static SoldierFieldExperimentConfiguration Configuration() => new(
        "soldier-field-replay-test-v1",
        entityCount: 4,
        formationOriginMetres: Vector3d.Zero,
        spacingMetres: 2d,
        massKilograms: 2d,
        sphereRadiusMetres: 0.25d,
        impulseCenterMetres: new Vector3d(2d, 0d, 0d),
        impulseRadiusMetres: 0.1d,
        impulseNewtonSeconds: new Vector3d(4d, 0d, 0d),
        deltaTimeSeconds: 0.1d);

    [Test]
    public void Run_ReplaysFixedStepsAndAppliesImpulseOnlyToInitialVariantState()
    {
        var result = SoldierFieldReplayExperiment.Run(Configuration(), stepCount: 3);

        Assert.Multiple(() =>
        {
            Assert.That(result.ScenarioId, Is.EqualTo("soldier-field-replay-test-v1"));
            Assert.That(result.ModelId, Is.EqualTo("experiments.soldier-field-bounded-impulse-replay"));
            Assert.That(result.StepCount, Is.EqualTo(3));
            Assert.That(result.Steps.Select(step => step.StepIndex), Is.EqualTo(new long[] { 1, 2, 3 }));
            Assert.That(result.Steps[0].ElapsedTimeSeconds, Is.EqualTo(0.1d).Within(1e-12));
            Assert.That(result.Steps[1].ElapsedTimeSeconds, Is.EqualTo(0.2d).Within(1e-12));
            Assert.That(result.Steps[2].ElapsedTimeSeconds, Is.EqualTo(0.3d).Within(1e-12));
            Assert.That(result.FinalEntities.Select(entity => entity.BodyId),
                Is.EqualTo(new[] { "dummy-0000", "dummy-0001", "dummy-0002", "dummy-0003" }));
        });

        var selected = result.FinalEntities[1];
        Assert.Multiple(() =>
        {
            Assert.That(selected.ImpulseAppliedInInitialState, Is.True);
            Assert.That(selected.AppliedImpulseNewtonSeconds, Is.EqualTo(new Vector3d(4d, 0d, 0d)));
            Assert.That(selected.BaselinePositionMetres, Is.EqualTo(new Vector3d(2d, 0d, 0d)));
            Assert.That(selected.VariantPositionMetres, Is.EqualTo(new Vector3d(2.6d, 0d, 0d)).Using(VectorComparer.Instance));
            Assert.That(selected.BaselineVelocityMetresPerSecond, Is.EqualTo(Vector3d.Zero));
            Assert.That(selected.VariantVelocityMetresPerSecond, Is.EqualTo(new Vector3d(2d, 0d, 0d)));
            Assert.That(result.Steps.All(step => step.VariantKineticEnergyAfterJoules == 4d), Is.True);
        });
    }

    [Test]
    public void Run_IsDeterministicAcrossRepeatedReplays()
    {
        var first = SoldierFieldReplayExperiment.Run(Configuration(), stepCount: 5);
        var second = SoldierFieldReplayExperiment.Run(Configuration(), stepCount: 5);

        Assert.Multiple(() =>
        {
            Assert.That(
                second.Steps.Select(step => new
                {
                    step.StepIndex,
                    step.ElapsedTimeSeconds,
                    step.VariantContactCount,
                    step.VariantKineticEnergyAfterJoules,
                    Entities = step.Entities.Select(entity => new
                    {
                        entity.BodyId,
                        entity.BaselinePositionMetres,
                        entity.VariantPositionMetres,
                        entity.BaselineVelocityMetresPerSecond,
                        entity.VariantVelocityMetresPerSecond
                    }).ToArray()
                }),
                Is.EqualTo(first.Steps.Select(step => new
                {
                    step.StepIndex,
                    step.ElapsedTimeSeconds,
                    step.VariantContactCount,
                    step.VariantKineticEnergyAfterJoules,
                    Entities = step.Entities.Select(entity => new
                    {
                        entity.BodyId,
                        entity.BaselinePositionMetres,
                        entity.VariantPositionMetres,
                        entity.BaselineVelocityMetresPerSecond,
                        entity.VariantVelocityMetresPerSecond
                    }).ToArray()
                })));
            Assert.That(second.FinalEntities.Select(entity => entity.VariantPositionMetres),
                Is.EqualTo(first.FinalEntities.Select(entity => entity.VariantPositionMetres)));
            Assert.That(second.Limitations, Is.EqualTo(first.Limitations));
        });
    }

    [Test]
    public void Run_RejectsInvalidStepCounts()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SoldierFieldReplayExperiment.Run(Configuration(), stepCount: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                SoldierFieldReplayExperiment.Run(Configuration(), stepCount: 10_001));
        });
    }

    private sealed class VectorComparer : IEqualityComparer<Vector3d>
    {
        public static VectorComparer Instance { get; } = new();
        public bool Equals(Vector3d x, Vector3d y) => Vector3d.Distance(x, y) <= 1e-12;
        public int GetHashCode(Vector3d obj) => 0;
    }
}
