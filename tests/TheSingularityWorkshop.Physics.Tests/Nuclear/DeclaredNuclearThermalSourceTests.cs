using NUnit.Framework;
using TheSingularityWorkshop.Physics.Nuclear;

namespace TheSingularityWorkshop.Physics.Tests.Nuclear;

[TestFixture]
public sealed class DeclaredNuclearThermalSourceTests
{
    [Test]
    public void Advance_IntegratesDeclaredSourceAndResidualHeatIndependently()
    {
        var definition = CreateDefinition(2_000_000d);
        var result = DeclaredNuclearThermalSource.Advance(
            definition, NuclearThermalSourceState.Initial,
            durationSeconds: 30d, residualHeatPowerWatts: 50_000d);

        Assert.That(result.FissionSourceEnergyJoules, Is.EqualTo(60_000_000d));
        Assert.That(result.ResidualHeatEnergyJoules, Is.EqualTo(1_500_000d));
        Assert.That(result.TotalThermalEnergyInputJoules, Is.EqualTo(61_500_000d));
        Assert.That(result.FinalState.ElapsedSeconds, Is.EqualTo(30d));
        Assert.That(result.FinalState.CumulativeFissionEnergyJoules, Is.EqualTo(60_000_000d));
        Assert.That(result.FinalState.CumulativeResidualHeatEnergyJoules, Is.EqualTo(1_500_000d));
        Assert.That(result.InitialState, Is.EqualTo(NuclearThermalSourceState.Initial));
    }

    [Test]
    public void Advance_ZeroSourceDoesNotEraseOrInventResidualHeat()
    {
        var result = DeclaredNuclearThermalSource.Advance(
            CreateDefinition(0d), NuclearThermalSourceState.Initial,
            durationSeconds: 10d, residualHeatPowerWatts: 125d);

        Assert.That(result.FissionSourceEnergyJoules, Is.Zero);
        Assert.That(result.ResidualHeatEnergyJoules, Is.EqualTo(1_250d));
        Assert.That(result.TotalThermalEnergyInputJoules, Is.EqualTo(1_250d));
    }

    [Test]
    public void Advance_AccumulatesIndependentIntervalsDeterministically()
    {
        var definition = CreateDefinition(100d);
        var first = DeclaredNuclearThermalSource.Advance(
            definition, NuclearThermalSourceState.Initial, 2d, 5d);
        var second = DeclaredNuclearThermalSource.Advance(
            definition, first.FinalState, 3d, 7d);
        var repeated = DeclaredNuclearThermalSource.Advance(
            definition, first.FinalState, 3d, 7d);

        Assert.That(second, Is.EqualTo(repeated));
        Assert.That(second.FinalState.ElapsedSeconds, Is.EqualTo(5d));
        Assert.That(second.FinalState.CumulativeFissionEnergyJoules, Is.EqualTo(500d));
        Assert.That(second.FinalState.CumulativeResidualHeatEnergyJoules, Is.EqualTo(31d));
    }

    [Test]
    public void Advance_RejectsInvalidDefinitionStateAndInterval()
    {
        Assert.Throws<ArgumentException>(() => DeclaredNuclearThermalSource.Advance(
            CreateDefinition(-1d), NuclearThermalSourceState.Initial, 1d));
        Assert.Throws<ArgumentException>(() => DeclaredNuclearThermalSource.Advance(
            CreateDefinition(1d), new NuclearThermalSourceState(-1d, 0d, 0d), 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => DeclaredNuclearThermalSource.Advance(
            CreateDefinition(1d), NuclearThermalSourceState.Initial, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => DeclaredNuclearThermalSource.Advance(
            CreateDefinition(1d), NuclearThermalSourceState.Initial, 1d, -1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => DeclaredNuclearThermalSource.Advance(
            CreateDefinition(1d), NuclearThermalSourceState.Initial, 1d, double.NaN));
    }

    [Test]
    public void Advance_RejectsOverflowInsteadOfReturningNonFiniteEvidence()
    {
        Assert.Throws<OverflowException>(() => DeclaredNuclearThermalSource.Advance(
            CreateDefinition(double.MaxValue), NuclearThermalSourceState.Initial, 2d));
        Assert.Throws<OverflowException>(() => DeclaredNuclearThermalSource.Advance(
            CreateDefinition(1d),
            new NuclearThermalSourceState(double.MaxValue, 0d, 0d), double.MaxValue));
    }

    private static DeclaredNuclearThermalSourceDefinition CreateDefinition(double powerWatts) =>
        new("educational-declared-source", "1.0.0",
            "illustrative-scenario:constant-thermal-power", powerWatts);
}
