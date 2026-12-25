using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;
using TheSingularityWorkshop.Physics.Hydrodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Hydrodynamics;

[TestFixture]
public sealed class BedShearStress2DTests
{
    private static MaterialPropertyEvidence Evidence(double value, string unit, string reference = "controlled-test")
        => new(value, unit, reference, MaterialEvidenceKind.Assumed);

    private static BathymetricShallowWaterSnapshot2D Snapshot(double[] depth, double[] velocityX, double[] velocityY)
    {
        const int width = 2, height = 2;
        // Create an immutable snapshot fixture so analytical velocity cases are exact and controlled.
        return new BathymetricShallowWaterSnapshot2D(
            width, height, 1d, 1d, 0.001d, 0, 0d, depth.Sum(),
            depth, new double[4], depth, velocityX, velocityY);
    }

    private static HydraulicBedResistance2D Resistance(BathymetricShallowWaterSnapshot2D snapshot, double factor = 0.04d)
        => new(snapshot, Enumerable.Repeat(Evidence(factor, "1"), 4).ToArray());

    [Test]
    public void Calculate_MatchesDarcyWeisbachMagnitudeAndOpposesVelocity()
    {
        var snapshot = Snapshot(new[] { 1d, 1d, 1d, 1d }, new[] { 2d, 0d, -2d, 0d }, new[] { 0d, 3d, 0d, -3d });
        var result = BedShearStress2D.Calculate(snapshot, Resistance(snapshot), Evidence(1000d, "kg/m^3"), 0.01d);

        Assert.That(result.ShearStressMagnitudePascal[0], Is.EqualTo(20d).Within(1e-12));
        Assert.That(result.ShearStressXPascal[0], Is.EqualTo(-20d).Within(1e-12));
        Assert.That(result.ShearStressYPascal[1], Is.EqualTo(-45d).Within(1e-12));
        Assert.That(result.ShearStressXPascal[2], Is.EqualTo(20d).Within(1e-12));
        Assert.That(result.CellStatus, Is.All.EqualTo(BedShearCellStatus2D.Calculated));
    }

    [Test]
    public void Calculate_MatchesFullyDevelopedWideLaminarOpenChannelReference()
    {
        // Plane-Poiseuille limit for a very wide, steady, fully developed laminar open channel:
        // U = g S h^2 / (3 nu), Re_D = 4 h U / nu, f_D = 96 / Re_D,
        // tau_b = rho g h S = f_D rho U^2 / 8.
        const double density = 1000d;
        const double depth = 0.2d;
        const double meanVelocity = 0.0001d;
        const double kinematicViscosity = 1e-6d;
        const double gravity = 9.80665d;
        var reynolds = 4d * depth * meanVelocity / kinematicViscosity;
        var darcyFactor = 96d / reynolds;
        var slope = 3d * kinematicViscosity * meanVelocity / (gravity * depth * depth);
        var expectedShear = density * gravity * depth * slope;

        var snapshot = Snapshot(Enumerable.Repeat(depth, 4).ToArray(),
            Enumerable.Repeat(meanVelocity, 4).ToArray(), new double[4]);
        var resistance = Resistance(snapshot, darcyFactor);
        var result = BedShearStress2D.Calculate(snapshot, resistance,
            Evidence(density, "kg/m^3"), 0.001d);

        Assert.That(reynolds, Is.EqualTo(80d).Within(1e-12));
        Assert.That(result.ShearStressMagnitudePascal[0],
            Is.EqualTo(expectedShear).Within(expectedShear * 1e-12));
    }

    [Test]
    public void Calculate_ReportsDryAndNearDryCellsWithoutInventingShear()
    {
        var snapshot = Snapshot(new[] { 0d, 0.001d, 0.01d, 1d }, new[] { 9d, 9d, 9d, 1d }, new double[4]);
        var result = BedShearStress2D.Calculate(snapshot, Resistance(snapshot), Evidence(1000d, "kg/m^3"), 0.01d);

        Assert.That(result.CellStatus, Is.EqualTo(new[]
        {
            BedShearCellStatus2D.Dry, BedShearCellStatus2D.NearDry,
            BedShearCellStatus2D.NearDry, BedShearCellStatus2D.Calculated
        }));
        Assert.That(result.ShearStressMagnitudePascal.Take(3), Is.All.Zero);
        Assert.That(result.ShearStressMagnitudePascal[3], Is.EqualTo(5d).Within(1e-12));
    }

    [Test]
    public void Resistance_RequiresPositiveDimensionlessFactorForEveryCell()
    {
        var snapshot = Snapshot(Enumerable.Repeat(1d, 4).ToArray(), new double[4], new double[4]);
        Assert.Throws<ArgumentException>(() => new HydraulicBedResistance2D(snapshot,
            new[] { Evidence(0d, "1"), Evidence(0.04d, "1"), Evidence(0.04d, "1"), Evidence(0.04d, "1") }));
        Assert.Throws<ArgumentException>(() => new HydraulicBedResistance2D(snapshot,
            new[] { Evidence(0.04d, "m"), Evidence(0.04d, "1"), Evidence(0.04d, "1"), Evidence(0.04d, "1") }));
        Assert.Throws<ArgumentException>(() => new HydraulicBedResistance2D(snapshot, new[] { Evidence(0.04d, "1") }));
    }

    [Test]
    public void Calculate_RequiresExactSnapshotBindingAndValidEvidence()
    {
        var first = Snapshot(Enumerable.Repeat(1d, 4).ToArray(), new double[4], new double[4]);
        var second = Snapshot(Enumerable.Repeat(1d, 4).ToArray(), new double[4], new double[4]);
        Assert.Throws<ArgumentException>(() => BedShearStress2D.Calculate(
            second, Resistance(first), Evidence(1000d, "kg/m^3"), 0.01d));
        Assert.Throws<ArgumentException>(() => BedShearStress2D.Calculate(
            first, Resistance(first), Evidence(1000d, "g/L"), 0.01d));
        Assert.Throws<ArgumentOutOfRangeException>(() => BedShearStress2D.Calculate(
            first, Resistance(first), Evidence(1000d, "kg/m^3"), 0d));
    }

    [Test]
    public void Calculate_RejectsOverflowWithoutReturningPartialObservation()
    {
        var snapshot = Snapshot(Enumerable.Repeat(1d, 4).ToArray(),
            Enumerable.Repeat(1e200d, 4).ToArray(), new double[4]);
        Assert.Throws<ArithmeticException>(() => BedShearStress2D.Calculate(
            snapshot, Resistance(snapshot), Evidence(1000d, "kg/m^3"), 0.01d));
    }
}
