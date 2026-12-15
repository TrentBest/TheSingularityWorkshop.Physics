using NUnit.Framework;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class ParticulateMediumVelocityField2DTests
{
    private static ParticulateFieldDefinition2D Definition(double deltaTime = 0.5d) =>
        new("field-dust-01", "world-local", "sources-r1",
            10d, -2d, 2, 1, 2d, 1d, 1d, deltaTime);

    [Test]
    public void Create_PreservesGridFrameRevisionAndTick()
    {
        var field = ParticulateMediumVelocityField2D.Create(
            Definition(), "wind-observation-r7", 3,
            new[] { 1.5d, -2d }, new[] { 0.25d, 0.75d });

        Assert.That(field.FieldDefinition.FieldId, Is.EqualTo("field-dust-01"));
        Assert.That(field.FieldDefinition.CoordinateFrameId, Is.EqualTo("world-local"));
        Assert.That(field.VelocitySourceRevision, Is.EqualTo("wind-observation-r7"));
        Assert.That(field.ModelIdentifier, Is.EqualTo(ParticulateMediumVelocityField2D.ModelId));
        Assert.That(field.ModelVersion, Is.EqualTo(1));
        Assert.That(field.Tick, Is.EqualTo(3));
        Assert.That(field.ElapsedTimeSeconds, Is.EqualTo(1.5d));
        Assert.That(field.CellCount, Is.EqualTo(2));
        Assert.That(field.GetXVelocityMetresPerSecond(0, 0), Is.EqualTo(1.5d));
        Assert.That(field.GetYVelocityMetresPerSecond(1, 0), Is.EqualTo(0.75d));
    }

    [Test]
    public void Create_CopiesInputAndSnapshotsAreDefensive()
    {
        var x = new[] { 1d, 2d };
        var y = new[] { 3d, 4d };
        var field = ParticulateMediumVelocityField2D.Create(Definition(), "wind-r1", 0, x, y);
        x[0] = 99d;
        y[0] = 99d;

        var xSnapshot = field.SnapshotXVelocityMetresPerSecond();
        var ySnapshot = field.SnapshotYVelocityMetresPerSecond();
        xSnapshot[1] = 88d;
        ySnapshot[1] = 88d;

        Assert.That(field.GetXVelocityMetresPerSecond(0, 0), Is.EqualTo(1d));
        Assert.That(field.GetYVelocityMetresPerSecond(0, 0), Is.EqualTo(3d));
        Assert.That(field.GetXVelocityMetresPerSecond(1, 0), Is.EqualTo(2d));
        Assert.That(field.GetYVelocityMetresPerSecond(1, 0), Is.EqualTo(4d));
    }

    [Test]
    public void Create_RejectsMissingRevisionAndNegativeTick()
    {
        Assert.Throws<ArgumentException>(() =>
            ParticulateMediumVelocityField2D.Create(Definition(), " ", 0, new[] { 0d, 0d }, new[] { 0d, 0d }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ParticulateMediumVelocityField2D.Create(Definition(), "wind-r1", -1, new[] { 0d, 0d }, new[] { 0d, 0d }));
    }

    [Test]
    public void Create_RejectsComponentArraysThatDoNotMatchGrid()
    {
        Assert.Throws<ArgumentException>(() =>
            ParticulateMediumVelocityField2D.Create(Definition(), "wind-r1", 0, new[] { 0d }, new[] { 0d, 0d }));
        Assert.Throws<ArgumentException>(() =>
            ParticulateMediumVelocityField2D.Create(Definition(), "wind-r1", 0, new[] { 0d, 0d }, new[] { 0d }));
    }

    [Test]
    public void Create_RejectsNonFiniteVelocityComponents()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ParticulateMediumVelocityField2D.Create(Definition(), "wind-r1", 0, new[] { 0d, double.NaN }, new[] { 0d, 0d }));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ParticulateMediumVelocityField2D.Create(Definition(), "wind-r1", 0, new[] { 0d, 0d }, new[] { double.PositiveInfinity, 0d }));
    }

    [Test]
    public void Create_RejectsElapsedTimeOverflow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ParticulateMediumVelocityField2D.Create(
                Definition(double.MaxValue), "wind-r1", 2, new[] { 0d, 0d }, new[] { 0d, 0d }));
    }

    [Test]
    public void GetVelocity_RejectsOutOfRangeCellAddress()
    {
        var field = ParticulateMediumVelocityField2D.Create(
            Definition(), "wind-r1", 0, new[] { 0d, 0d }, new[] { 0d, 0d });

        Assert.Throws<ArgumentOutOfRangeException>(() => field.GetXVelocityMetresPerSecond(2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => field.GetYVelocityMetresPerSecond(0, 1));
    }
}
