using NUnit.Framework;
using TheSingularityWorkshop.Physics.Experiments;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Experiments;

[TestFixture]
public sealed class SoldierFieldExperimentTests
{
    private static SoldierFieldExperimentConfiguration Configuration() => new(
        "soldier-field-test-v1",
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
    public void Run_UsesProductionStepperForBaselineAndBoundedImpulseVariant()
    {
        var result = SoldierFieldExperiment.Run(Configuration());

        Assert.Multiple(() =>
        {
            Assert.That(result.ScenarioId, Is.EqualTo("soldier-field-test-v1"));
            Assert.That(result.ModelId, Is.EqualTo("experiments.soldier-field-bounded-impulse"));
            Assert.That(result.Entities, Has.Count.EqualTo(4));
            Assert.That(result.ImpulseAppliedEntityCount, Is.EqualTo(1));
            Assert.That(result.BaselineContactCount, Is.Zero);
            Assert.That(result.VariantContactCount, Is.Zero);
            Assert.That(result.Entities.Select(entity => entity.BodyId),
                Is.EqualTo(new[] { "dummy-0000", "dummy-0001", "dummy-0002", "dummy-0003" }));
            Assert.That(result.FormationMinimumMetres, Is.EqualTo(Vector3d.Zero));
            Assert.That(result.FormationMaximumMetres, Is.EqualTo(new Vector3d(6d, 0d, 0d)));
        });

        var selected = result.Entities[1];
        Assert.Multiple(() =>
        {
            Assert.That(selected.ImpulseApplied, Is.True);
            Assert.That(selected.AppliedImpulseNewtonSeconds, Is.EqualTo(new Vector3d(4d, 0d, 0d)));
            Assert.That(selected.BaselineVelocityMetresPerSecond, Is.EqualTo(Vector3d.Zero));
            Assert.That(selected.VariantVelocityMetresPerSecond, Is.EqualTo(new Vector3d(2d, 0d, 0d)));
            Assert.That(selected.BaselinePositionMetres, Is.EqualTo(new Vector3d(2d, 0d, 0d)));
            Assert.That(selected.VariantPositionMetres, Is.EqualTo(new Vector3d(2.2d, 0d, 0d)).Using(VectorComparer.Instance));
            Assert.That(result.BaselineKineticEnergyJoules, Is.EqualTo(0d).Within(1e-12));
            Assert.That(result.VariantKineticEnergyJoules, Is.EqualTo(4d).Within(1e-12));
        });
    }

    [Test]
    public void Run_IsDeterministicAcrossRepeatedExecutions()
    {
        var first = SoldierFieldExperiment.Run(Configuration());
        var second = SoldierFieldExperiment.Run(Configuration());

        Assert.Multiple(() =>
        {
            Assert.That(second.Entities, Is.EqualTo(first.Entities));
            Assert.That(second.FormationMinimumMetres, Is.EqualTo(first.FormationMinimumMetres));
            Assert.That(second.FormationMaximumMetres, Is.EqualTo(first.FormationMaximumMetres));
            Assert.That(second.VariantKineticEnergyJoules, Is.EqualTo(first.VariantKineticEnergyJoules));
        });
    }

    [Test]
    public void Configuration_RejectsOverlappingFormationAndInvalidBounds()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 2, Vector3d.Zero, 0.5d, 1d, 0.25d, Vector3d.Zero,
                1d, new Vector3d(1d, 0d, 0d), 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 4097, Vector3d.Zero, 1d, 1d, 0.25d, Vector3d.Zero,
                1d, new Vector3d(1d, 0d, 0d), 0.1d));
            Assert.Throws<ArgumentException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 2, Vector3d.Zero, 1d, 1d, 0.25d, Vector3d.Zero,
                1d, Vector3d.Zero, 0.1d));
        });
    }

    [Test]
    public void Configuration_RejectsNonFiniteVectorsAndUnrepresentableFormationOrImpulse()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 2, new Vector3d(double.NaN, 0d, 0d), 1d, 1d, 0.25d,
                Vector3d.Zero, 1d, new Vector3d(1d, 0d, 0d), 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 2, Vector3d.Zero, 1d, 1d, 0.25d,
                new Vector3d(0d, double.PositiveInfinity, 0d), 1d,
                new Vector3d(1d, 0d, 0d), 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 2, Vector3d.Zero, 1d, 1d, 0.25d,
                Vector3d.Zero, 1d, new Vector3d(double.NegativeInfinity, 0d, 0d), 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 4096, new Vector3d(double.MaxValue, 0d, 0d), double.MaxValue,
                1d, 0.25d, Vector3d.Zero, 1d, new Vector3d(1d, 0d, 0d), 0.1d));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SoldierFieldExperimentConfiguration(
                "invalid", 1, Vector3d.Zero, 1d, double.Epsilon, 0.25d,
                Vector3d.Zero, 1d, new Vector3d(double.MaxValue, 0d, 0d), 0.1d));
        });
    }

    private sealed class VectorComparer : IEqualityComparer<Vector3d>
    {
        public static VectorComparer Instance { get; } = new();
        public bool Equals(Vector3d x, Vector3d y) =>
            Vector3d.Distance(x, y) <= 1e-12;
        public int GetHashCode(Vector3d obj) => 0;
    }
}
