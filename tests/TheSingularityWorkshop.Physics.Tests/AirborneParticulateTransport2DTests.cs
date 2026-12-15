using TheSingularityWorkshop.Physics.Hydrodynamics;
using NUnit.Framework;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class AirborneParticulateTransport2DTests
{
    private static ParticulateFieldDefinition2D Definition(int width = 3, int height = 1, double dt = 0.5d) =>
        new("field-dust-transport", "world-local", "sources-r1",
            0d, 0d, width, height, 1d, 1d, 1d, dt);

    private static ParticulateMediumVelocityField2D Velocity(
        ParticulateFieldDefinition2D definition, long tick,
        double[]? x = null, double[]? y = null) =>
        ParticulateMediumVelocityField2D.Create(
            definition, "wind-observation-r1", tick,
            x ?? new double[definition.Width * definition.Height],
            y ?? new double[definition.Width * definition.Height]);

    private static AirborneParticulateField2D Seeded(ParticulateFieldDefinition2D definition) =>
        AirborneParticulateField2D.Create(definition).Advance(new[]
        {
            new ParticulateEmissionSource2D("source", 0, 0, 2d)
        });

    [Test]
    public void Transport_UniformPositiveFlowMovesMassTowardIncreasingXAndConservesIt()
    {
        var definition = Definition();
        var initial = Seeded(definition);

        var next = initial.Transport(Velocity(definition, 1,
            new[] { 1d, 1d, 1d }));

        Assert.That(next.Tick, Is.EqualTo(2));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(1, 0), Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(2, 0), Is.Zero);
        Assert.That(next.SnapshotConcentrationsKilogramsPerCubicMetre().Sum(), Is.EqualTo(1d));
        Assert.That(next.TotalEmittedMassKilograms, Is.EqualTo(1d));
        Assert.That(next.StepEmittedMassKilograms, Is.Zero);
        Assert.That(next.SnapshotLastStepSourceIds(), Is.Empty);
        Assert.That(initial.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(1d));
    }

    [Test]
    public void Transport_NegativeFlowMovesMassTowardDecreasingX()
    {
        var definition = Definition();
        var seeded = AirborneParticulateField2D.Create(definition).Advance(new[]
        {
            new ParticulateEmissionSource2D("source", 2, 0, 2d)
        });

        var next = seeded.Transport(Velocity(definition, 1,
            new[] { -1d, -1d, -1d }));

        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(2, 0), Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(1, 0), Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.Zero);
        Assert.That(next.SnapshotConcentrationsKilogramsPerCubicMetre().Sum(), Is.EqualTo(1d));
    }

    [Test]
    public void Transport_ClosedBoundariesDoNotRemoveMass()
    {
        var definition = Definition(width: 2);
        var seeded = Seeded(definition);

        var next = seeded.Transport(Velocity(definition, 1,
            new[] { 1d, 1d }));

        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(1, 0), Is.EqualTo(0.5d));
        Assert.That(next.SnapshotConcentrationsKilogramsPerCubicMetre().Sum(), Is.EqualTo(1d));
    }

    [Test]
    public void Transport_RejectsVelocityFromDifferentGridDefinitionOrTick()
    {
        var definition = Definition();
        var field = Seeded(definition);

        Assert.Throws<ArgumentException>(() =>
            field.Transport(Velocity(definition with { CoordinateFrameId = "other-frame" }, 1)));
        Assert.Throws<ArgumentException>(() =>
            field.Transport(Velocity(definition, 0)));
    }

    [Test]
    public void Transport_RejectsUnstableDonorCellCourantBoundWithoutAdvancing()
    {
        var definition = Definition();
        var field = Seeded(definition);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            field.Transport(Velocity(definition, 1, new[] { 4d, 4d, 4d })));

        Assert.That(field.Tick, Is.EqualTo(1));
        Assert.That(field.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(1d));
    }

    [Test]
    public void Transport_IsDeterministicForIdenticalInputs()
    {
        var definition = Definition();
        var initial = Seeded(definition);
        var velocity = Velocity(definition, 1, new[] { 0.75d, 0.25d, -0.25d });

        var first = initial.Transport(velocity);
        var second = initial.Transport(velocity);

        Assert.That(second.SnapshotConcentrationsKilogramsPerCubicMetre(),
            Is.EqualTo(first.SnapshotConcentrationsKilogramsPerCubicMetre()));
        Assert.That(second.TotalEmittedMassKilograms, Is.EqualTo(first.TotalEmittedMassKilograms));
    }

    [Test]
    public void Transport_RejectsHugeFiniteFaceVelocityThroughCourantBound()
    {
        var definition = Definition(width: 2);
        var field = Seeded(definition);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            field.Transport(Velocity(definition, 1,
                new[] { double.MaxValue, double.MaxValue })));
        Assert.That(field.Tick, Is.EqualTo(1));
    }

    [Test]
    public void Transport_LargeFiniteStableFaceVelocityDoesNotOverflowDuringFluxCalculation()
    {
        var definition = new ParticulateFieldDefinition2D(
            "field-large-finite-velocity", "world-local", "sources-r1",
            0d, 0d, 2, 1, 8e307d, 1d, 1d, 0.25d);
        var seeded = AirborneParticulateField2D.Create(definition).Advance(new[]
        {
            new ParticulateEmissionSource2D("source", 0, 0, 4e307d)
        });

        var next = seeded.Transport(Velocity(definition, 1,
            new[] { double.MaxValue, double.MaxValue }));

        // Derive the expected donor fraction from the actual finite IEEE-754 input.
        // double.MaxValue is slightly below the decimal shorthand 1.8e308, so a hard-coded
        // 0.5625 Courant fraction would test a different velocity than the one supplied.
        var donorFraction = (double.MaxValue * definition.DeltaTimeSeconds) /
            definition.CellWidthMetres;
        const double initialConcentration = 0.125d;
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(0, 0),
            Is.EqualTo(initialConcentration * (1d - donorFraction)).Within(1e-15d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(1, 0),
            Is.EqualTo(initialConcentration * donorFraction).Within(1e-15d));
        Assert.That(next.SnapshotConcentrationsKilogramsPerCubicMetre().Sum(),
            Is.EqualTo(initialConcentration).Within(1e-15d));
        Assert.That(next.TotalEmittedMassKilograms, Is.EqualTo(1e307d));
        Assert.That(next.Tick, Is.EqualTo(2));
        Assert.That(seeded.Tick, Is.EqualTo(1));
    }

    [Test]
    public void Transport_UniformPositiveYFlowMovesMassTowardIncreasingY()
    {
        var definition = Definition(width: 2, height: 2);
        var seeded = AirborneParticulateField2D.Create(definition).Advance(new[]
        {
            new ParticulateEmissionSource2D("source", 0, 0, 2d)
        });

        var next = seeded.Transport(Velocity(definition, 1,
            new[] { 0d, 0d, 0d, 0d },
            new[] { 1d, 1d, 1d, 1d }));

        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(0, 1), Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(1, 0), Is.Zero);
        Assert.That(next.SnapshotConcentrationsKilogramsPerCubicMetre().Sum(), Is.EqualTo(1d));
    }

    [Test]
    public void Transport_CflBoundCombinesOutgoingXAndYFaceFractions()
    {
        var definition = Definition(width: 2, height: 2);
        var seeded = AirborneParticulateField2D.Create(definition).Advance(new[]
        {
            new ParticulateEmissionSource2D("source", 0, 0, 2d)
        });

        // Each outgoing face contributes 0.6, so the combined donor-cell bound is 1.2.
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            seeded.Transport(Velocity(definition, 1,
                new[] { 1.2d, 1.2d, 1.2d, 1.2d },
                new[] { 1.2d, 1.2d, 1.2d, 1.2d })));
        Assert.That(seeded.Tick, Is.EqualTo(1));
        Assert.That(seeded.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(1d));
    }
}
