using NUnit.Framework;
using TheSingularityWorkshop.Physics.Nuclear;
using TheSingularityWorkshop.Physics.Thermodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Nuclear;

[TestFixture]
public sealed class NuclearThermalSourceCouplingTests
{
    [Test]
    public void Advance_TransfersDeclaredSourceAndResidualHeatIntoReceiverExactlyOnce()
    {
        var receiver = CreateReceiver(300d);
        var result = NuclearThermalSourceCoupling.Advance(
            CreateDefinition(2_000_000d),
            NuclearThermalSourceState.Initial,
            receiver,
            durationSeconds: 30d,
            residualHeatPowerWatts: 50_000d);

        Assert.That(result.EnergyTransferredToReceiverJoules, Is.EqualTo(61_500_000d));
        Assert.That(result.ReceiverSensibleEnergyChangeJoules, Is.EqualTo(61_500_000d).Within(1e-7d));
        Assert.That(result.FinalReceiver.TemperatureKelvin, Is.EqualTo(423d).Within(1e-10d));
        Assert.That(result.SourceObservation.FinalState.CumulativeFissionEnergyJoules, Is.EqualTo(60_000_000d));
        Assert.That(result.SourceObservation.FinalState.CumulativeResidualHeatEnergyJoules, Is.EqualTo(1_500_000d));
        Assert.That(result.EnergyBalanceResidualJoules, Is.EqualTo(0d).Within(1e-7d));
        Assert.That(result.IsEnergyBalanced, Is.True);
        Assert.That(result.InitialReceiver, Is.EqualTo(receiver));
    }

    [Test]
    public void Advance_ZeroDeclaredSourceStillTransfersIndependentResidualHeat()
    {
        var result = NuclearThermalSourceCoupling.Advance(
            CreateDefinition(0d),
            NuclearThermalSourceState.Initial,
            CreateReceiver(300d),
            durationSeconds: 10d,
            residualHeatPowerWatts: 125d);

        Assert.That(result.EnergyTransferredToReceiverJoules, Is.EqualTo(1_250d));
        Assert.That(result.FinalReceiver.TemperatureKelvin, Is.EqualTo(300.0025d).Within(1e-12d));
        Assert.That(result.IsEnergyBalanced, Is.True);
    }

    [Test]
    public void Advance_IsDeterministicForIdenticalInputs()
    {
        var definition = CreateDefinition(100d);
        var receiver = CreateReceiver(290d);

        var first = NuclearThermalSourceCoupling.Advance(
            definition, NuclearThermalSourceState.Initial, receiver, 2d, 5d);
        var repeated = NuclearThermalSourceCoupling.Advance(
            definition, NuclearThermalSourceState.Initial, receiver, 2d, 5d);

        Assert.That(repeated, Is.EqualTo(first));
    }

    [Test]
    public void Advance_RejectsInvalidReceiverAndTolerance()
    {
        Assert.Throws<ArgumentException>(() => NuclearThermalSourceCoupling.Advance(
            CreateDefinition(1d), NuclearThermalSourceState.Initial,
            new LumpedThermalState(0d, 300d, 500d, 273.15d), 1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => NuclearThermalSourceCoupling.Advance(
            CreateDefinition(1d), NuclearThermalSourceState.Initial,
            CreateReceiver(300d), 1d, absoluteBalanceToleranceJoules: -1d));
        Assert.Throws<ArgumentOutOfRangeException>(() => NuclearThermalSourceCoupling.Advance(
            CreateDefinition(1d), NuclearThermalSourceState.Initial,
            CreateReceiver(300d), 1d, absoluteBalanceToleranceJoules: double.NaN));
    }

    [Test]
    public void Advance_RejectsReceiverTemperatureOverflow()
    {
        var receiver = new LumpedThermalState(
            1d, double.MaxValue, 1d, 0d);

        Assert.Throws<OverflowException>(() => NuclearThermalSourceCoupling.Advance(
            CreateDefinition(double.MaxValue), NuclearThermalSourceState.Initial,
            receiver, 1d));
    }

    private static DeclaredNuclearThermalSourceDefinition CreateDefinition(double powerWatts) =>
        new("educational-declared-source", "1.0.0",
            "illustrative-scenario:constant-thermal-power", powerWatts);

    private static LumpedThermalState CreateReceiver(double temperatureKelvin) =>
        new(1_000d, temperatureKelvin, 500d, 273.15d);
}
