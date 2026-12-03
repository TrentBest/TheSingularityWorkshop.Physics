using NUnit.Framework;
using TheSingularityWorkshop.Physics.Aerodynamics;

namespace TheSingularityWorkshop.Physics.Tests.Aerodynamics;

[TestFixture]
public sealed class PlanetaryApproachGuidanceTests
{
    private static PlanetaryApproachObservation Observation(
        double progress = 0d,
        double lateral = 0d,
        double vertical = 0d,
        double speed = 100d,
        double pressure = 10_000d,
        double heat = 5_000d) =>
        new(progress, lateral, vertical, 100d, 50d, speed, 120d, 180d, pressure, 50_000d, heat, 20_000d);

    [TestCase(0d, PlanetaryApproachPhase.OrbitalDescent)]
    [TestCase(18d, PlanetaryApproachPhase.AtmosphericEntry)]
    [TestCase(40d, PlanetaryApproachPhase.CloudBreak)]
    [TestCase(65d, PlanetaryApproachPhase.TerrainAcquisition)]
    [TestCase(82d, PlanetaryApproachPhase.FinalApproach)]
    [TestCase(100d, PlanetaryApproachPhase.Touchdown)]
    public void Evaluate_UsesExplicitProgressGates(double progress, PlanetaryApproachPhase expected)
    {
        var result = PlanetaryApproachGuidance.Evaluate(Observation(progress), FlightGuidanceAuthority.Autopilot);
        Assert.That(result.Phase, Is.EqualTo(expected));
    }

    [Test]
    public void Evaluate_AutopilotProducesBoundedCorrectiveCommands()
    {
        var result = PlanetaryApproachGuidance.Evaluate(
            Observation(lateral: 25d, vertical: -10d), FlightGuidanceAuthority.Autopilot);

        Assert.Multiple(() =>
        {
            Assert.That(result.GuidanceCommandsActive, Is.True);
            Assert.That(result.Yaw, Is.EqualTo(-0.25d));
            Assert.That(result.Pitch, Is.EqualTo(0.2d));
            Assert.That(result.Roll, Is.EqualTo(-0.125d));
            Assert.That(result.Throttle, Is.InRange(0d, 1d));
        });
    }

    [Test]
    public void Evaluate_ManualAuthorityIssuesNoCommands()
    {
        var result = PlanetaryApproachGuidance.Evaluate(
            Observation(lateral: 20d), FlightGuidanceAuthority.Manual);

        Assert.Multiple(() =>
        {
            Assert.That(result.GuidanceCommandsActive, Is.False);
            Assert.That(result.Throttle, Is.Zero);
            Assert.That(result.Yaw, Is.Zero);
            Assert.That(result.Pitch, Is.Zero);
            Assert.That(result.Roll, Is.Zero);
            Assert.That(result.Disposition, Is.EqualTo(PlanetaryApproachDisposition.Continue));
        });
    }

    [TestCase(101d, 0d, 100d, 10_000d, 5_000d)]
    [TestCase(0d, 101d, 100d, 10_000d, 5_000d)]
    [TestCase(0d, 0d, 181d, 10_000d, 5_000d)]
    [TestCase(0d, 0d, 100d, 50_001d, 5_000d)]
    [TestCase(0d, 0d, 100d, 10_000d, 20_001d)]
    public void Evaluate_RequestsAbortOnCorridorOrEnvelopeBreach(
        double lateral, double vertical, double speed, double pressure, double heat)
    {
        var result = PlanetaryApproachGuidance.Evaluate(
            Observation(lateral: lateral, vertical: vertical, speed: speed, pressure: pressure, heat: heat),
            FlightGuidanceAuthority.Autopilot);

        Assert.Multiple(() =>
        {
            Assert.That(result.Disposition, Is.EqualTo(PlanetaryApproachDisposition.AbortAndRecover));
            Assert.That(result.GuidanceCommandsActive, Is.False);
            Assert.That(result.Throttle, Is.Zero);
        });
    }

    [Test]
    public void Evaluate_IsDeterministicForRepeatedObservation()
    {
        var observation = Observation(progress: 72d, lateral: -15d, vertical: 8d);
        var first = PlanetaryApproachGuidance.Evaluate(observation, FlightGuidanceAuthority.Autopilot);
        var second = PlanetaryApproachGuidance.Evaluate(observation, FlightGuidanceAuthority.Autopilot);
        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void Evaluate_RejectsInvalidObservations()
    {
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanetaryApproachGuidance.Evaluate(
                Observation(progress: double.NaN), FlightGuidanceAuthority.Autopilot));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanetaryApproachGuidance.Evaluate(
                Observation() with { CorridorHalfWidthMeters = 0d }, FlightGuidanceAuthority.Autopilot));
            Assert.Throws<ArgumentOutOfRangeException>(() => PlanetaryApproachGuidance.Evaluate(
                Observation() with { LateralErrorMeters = double.PositiveInfinity }, FlightGuidanceAuthority.Autopilot));
        });
    }
}
