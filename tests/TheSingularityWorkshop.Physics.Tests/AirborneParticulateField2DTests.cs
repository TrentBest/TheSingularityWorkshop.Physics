using TheSingularityWorkshop.Physics.Hydrodynamics;
using NUnit.Framework;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class AirborneParticulateField2DTests
{
    private static ParticulateFieldDefinition2D Definition(
        int width = 2,
        int height = 1,
        double cellWidth = 2d,
        double cellHeight = 1d,
        double cellDepth = 1d,
        double deltaTime = 0.5d) =>
        new("field-dust-01", "world-local", "sources-r1",
            0d, 0d, width, height, cellWidth, cellHeight, cellDepth, deltaTime);

    [Test]
    public void Create_StartsAtZeroWithDeclaredIdentityAndTime()
    {
        var field = AirborneParticulateField2D.Create(Definition());

        Assert.That(field.Tick, Is.Zero);
        Assert.That(field.ElapsedTimeSeconds, Is.Zero);
        Assert.That(field.Definition.FieldId, Is.EqualTo("field-dust-01"));
        Assert.That(field.Definition.CoordinateFrameId, Is.EqualTo("world-local"));
        Assert.That(field.Definition.SourceRevision, Is.EqualTo("sources-r1"));
        Assert.That(field.SnapshotConcentrationsKilogramsPerCubicMetre(), Is.EqualTo(new[] { 0d, 0d }));
        Assert.That(field.ModelIdentifier, Is.EqualTo(AirborneParticulateField2D.ModelId));
        Assert.That(field.ModelVersion, Is.EqualTo(1));
        Assert.That(field.SnapshotLastStepSourceIds(), Is.Empty);
    }

    [Test]
    public void Create_RejectsNonFiniteFullGridBounds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AirborneParticulateField2D.Create(Definition(width: 2, cellWidth: double.MaxValue)));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AirborneParticulateField2D.Create(
                Definition(width: 1, cellWidth: double.MaxValue) with { OriginXMetres = double.MaxValue }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AirborneParticulateField2D.Create(Definition(height: 2, cellHeight: double.MaxValue)));
    }

    [Test]
    public void Definition_ExposesExclusiveWorldSpaceUpperBounds()
    {
        var definition = Definition() with { OriginXMetres = 10d, OriginYMetres = -3d };

        definition.EnsureValid();

        Assert.That(definition.UpperBoundXMetres, Is.EqualTo(14d));
        Assert.That(definition.UpperBoundYMetres, Is.EqualTo(-2d));
    }

    [Test]
    public void Advance_AddsEmittedMassToAssignedCellAndAccountsForIt()
    {
        var field = AirborneParticulateField2D.Create(Definition());
        var next = field.Advance(new[]
        {
            new ParticulateEmissionSource2D("stack-a", 1, 0, 0.4d)
        });

        // 0.4 kg/s × 0.5 s = 0.2 kg; cell volume is 2 m³.
        Assert.That(next.Tick, Is.EqualTo(1));
        Assert.That(next.ElapsedTimeSeconds, Is.EqualTo(0.5d));
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.Zero);
        Assert.That(next.GetConcentrationKilogramsPerCubicMetre(1, 0), Is.EqualTo(0.1d).Within(1e-15));
        Assert.That(next.StepEmittedMassKilograms, Is.EqualTo(0.2d).Within(1e-15));
        Assert.That(next.TotalEmittedMassKilograms, Is.EqualTo(0.2d).Within(1e-15));
        Assert.That(next.SnapshotLastStepSourceIds(), Is.EqualTo(new[] { "stack-a" }));
        Assert.That(field.TotalEmittedMassKilograms, Is.Zero);
    }

    [Test]
    public void Advance_IsIndependentOfInputSourceOrder()
    {
        var initial = AirborneParticulateField2D.Create(Definition());
        var first = initial.Advance(new[]
        {
            new ParticulateEmissionSource2D("z-source", 0, 0, 0.3d),
            new ParticulateEmissionSource2D("a-source", 0, 0, 0.2d),
            new ParticulateEmissionSource2D("m-source", 1, 0, 0.1d)
        });
        var second = initial.Advance(new[]
        {
            new ParticulateEmissionSource2D("m-source", 1, 0, 0.1d),
            new ParticulateEmissionSource2D("a-source", 0, 0, 0.2d),
            new ParticulateEmissionSource2D("z-source", 0, 0, 0.3d)
        });

        Assert.That(second.SnapshotConcentrationsKilogramsPerCubicMetre(),
            Is.EqualTo(first.SnapshotConcentrationsKilogramsPerCubicMetre()));
        Assert.That(second.StepEmittedMassKilograms, Is.EqualTo(first.StepEmittedMassKilograms));
        Assert.That(second.SnapshotLastStepSourceIds(), Is.EqualTo(new[] { "a-source", "m-source", "z-source" }));
    }

    [Test]
    public void Advance_AccumulatesAcrossFixedTicksWithoutRemovingMass()
    {
        var initial = AirborneParticulateField2D.Create(Definition());
        var source = new[] { new ParticulateEmissionSource2D("source", 0, 0, 0.2d) };

        var first = initial.Advance(source);
        var second = first.Advance(source);

        Assert.That(second.Tick, Is.EqualTo(2));
        Assert.That(second.ElapsedTimeSeconds, Is.EqualTo(1d));
        Assert.That(second.TotalEmittedMassKilograms, Is.EqualTo(0.2d).Within(1e-15));
        Assert.That(second.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(0.1d).Within(1e-15));
    }

    [Test]
    public void Snapshot_IsDefensive()
    {
        var field = AirborneParticulateField2D.Create(Definition())
            .Advance(new[] { new ParticulateEmissionSource2D("source", 0, 0, 0.2d) });

        var snapshot = field.SnapshotConcentrationsKilogramsPerCubicMetre();
        snapshot[0] = 999d;

        Assert.That(field.GetConcentrationKilogramsPerCubicMetre(0, 0), Is.EqualTo(0.05d).Within(1e-15));
    }

    [Test]
    public void Advance_RejectsDuplicateSourceIdentity()
    {
        var field = AirborneParticulateField2D.Create(Definition());
        var sources = new[]
        {
            new ParticulateEmissionSource2D("same", 0, 0, 0.1d),
            new ParticulateEmissionSource2D("same", 1, 0, 0.1d)
        };

        Assert.Throws<ArgumentException>(() => field.Advance(sources));
    }

    [Test]
    public void Advance_RejectsOutOfBoundsSourceAndInvalidRate()
    {
        var field = AirborneParticulateField2D.Create(Definition());

        Assert.Throws<ArgumentOutOfRangeException>(() => field.Advance(new[]
        {
            new ParticulateEmissionSource2D("outside", 2, 0, 0.1d)
        }));
        Assert.Throws<ArgumentOutOfRangeException>(() => field.Advance(new[]
        {
            new ParticulateEmissionSource2D("negative", 0, 0, -0.1d)
        }));
        Assert.Throws<ArgumentOutOfRangeException>(() => field.Advance(new[]
        {
            new ParticulateEmissionSource2D("nan", 0, 0, double.NaN)
        }));
    }

    [Test]
    public void Create_RejectsInvalidGridAndTimeGeometry()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AirborneParticulateField2D.Create(Definition(width: 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => AirborneParticulateField2D.Create(Definition(cellDepth: 0d)));
        Assert.Throws<ArgumentOutOfRangeException>(() => AirborneParticulateField2D.Create(Definition(deltaTime: double.PositiveInfinity)));
    }
}
