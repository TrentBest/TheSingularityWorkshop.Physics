using NUnit.Framework;
using TheSingularityWorkshop.Physics.Energy;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class EnergyBalanceTests
{
    [Test]
    public void Observe_ClosesBalanceWhenSupplyBecomesExportAndStoredEnergy()
    {
        var result = EnergyBalance.Observe(250d, 40d, 100d, 310d);
        Assert.That(result.StoredEnergyChangeJoules, Is.EqualTo(210d));
        Assert.That(result.ResidualJoules, Is.Zero);
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Observe_ReportsPositiveResidualWithoutInventingItsDestination()
    {
        var result = EnergyBalance.Observe(250d, 40d, 100d, 300d, 0d, 0d);
        Assert.That(result.ResidualJoules, Is.EqualTo(10d));
        Assert.That(result.IsBalanced, Is.False);
    }

    [Test]
    public void Observe_ReportsNegativeResidualWhenDeclaredOutputsExceedSupply()
    {
        var result = EnergyBalance.Observe(100d, 80d, 100d, 130d, 0d, 0d);
        Assert.That(result.ResidualJoules, Is.EqualTo(-10d));
        Assert.That(result.IsBalanced, Is.False);
    }

    [Test]
    public void Observe_UsesTheLargerOfAbsoluteAndRelativeTolerance()
    {
        var result = EnergyBalance.Observe(1_000_000d, 999_999d, 0d, 0d, 0.01d, 2e-6);
        Assert.That(result.ToleranceJoules, Is.EqualTo(2d));
        Assert.That(result.ResidualJoules, Is.EqualTo(1d));
        Assert.That(result.IsBalanced, Is.True);
    }

    [Test]
    public void Observe_IsDeterministicForIdenticalInputs()
    {
        var first = EnergyBalance.Observe(250d, 40d, 100d, 310d);
        var second = EnergyBalance.Observe(250d, 40d, 100d, 310d);

        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void Observe_RejectsNegativeOrNonFiniteEnergyAndTolerance()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => EnergyBalance.Observe(-1d, 0d, 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => EnergyBalance.Observe(1d, double.NaN, 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => EnergyBalance.Observe(1d, 0d, 0d, double.PositiveInfinity));
        Assert.Throws<ArgumentOutOfRangeException>(() => EnergyBalance.Observe(1d, 0d, 0d, 0d, -1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => EnergyBalance.Observe(1d, 0d, 0d, 0d, relativeTolerance: double.NaN));
    }

    [Test]
    public void Observe_RejectsOverflowInResidualOrToleranceCalculation()
    {
        Assert.Throws<OverflowException>(() => EnergyBalance.Observe(0d, double.MaxValue, 0d, double.MaxValue, 0d, 0d));
        Assert.Throws<OverflowException>(() => EnergyBalance.Observe(double.MaxValue, 0d, 0d, 0d, 0d, 2d));
    }
}
