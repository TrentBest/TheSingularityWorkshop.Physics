using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class HoElectricTrainStepperTests
{
    private static HoElectricTrainStepper.LocomotiveDefinition Locomotive(
        double adhesion = 0.3d, double mass = 0.08d, double rolling = 0.002d) =>
        new("ho-loco-001", mass, 0.006d, 12d, 0.0002d, 0.012d, 12d, 0.78d, 1.2d, adhesion, rolling, 0.000002d);

    private static HoElectricTrainStepper.Consist Cars(params HoElectricTrainStepper.CarDefinition[] cars) => new(cars);
    private static HoElectricTrainStepper.TrainState AtRest => new(0, 0d, 0d, 0d, 0d, 0d);

    [Test]
    public void Advance_ZeroSupplyProducesNoMotorWorkOrPropulsion()
    {
        var result = HoElectricTrainStepper.Advance(Locomotive(), Cars(), AtRest,
            new HoElectricTrainStepper.ControllerCommand(1d, 0d, 1), 0d, 1.2d, 0d, 0.02d);
        Assert.That(result.SupplyCurrentAmperes, Is.Zero);
        Assert.That(result.ElectricalPowerWatts, Is.Zero);
        Assert.That(result.WheelTorqueNewtonMetres, Is.Zero);
        Assert.That(result.ActualTractiveForceNewtons, Is.Zero);
        Assert.That(result.State.SpeedMetresPerSecond, Is.Zero);
        Assert.That(result.State.DistanceMetres, Is.Zero);
    }

    [Test]
    public void Advance_ZeroThrottleProducesNoMotorWork()
    {
        var result = HoElectricTrainStepper.Advance(Locomotive(), Cars(), AtRest,
            new HoElectricTrainStepper.ControllerCommand(0d, 0d, 1), 12d, 1.2d, 0d, 0.02d);
        Assert.That(result.SupplyCurrentAmperes, Is.Zero);
        Assert.That(result.MotorTorqueNewtonMetres, Is.Zero);
        Assert.That(result.ElectricalPowerWatts, Is.Zero);
        Assert.That(result.State.SpeedMetresPerSecond, Is.Zero);
    }

    [Test]
    public void Advance_ThrottleProducesBoundedElectricalAndMechanicalOutput()
    {
        var result = HoElectricTrainStepper.Advance(Locomotive(), Cars(), AtRest,
            new HoElectricTrainStepper.ControllerCommand(0.5d, 0d, 1), 12d, 0.4d, 0d, 0.02d);
        Assert.That(result.SupplyCurrentAmperes, Is.InRange(0d, 0.4d));
        Assert.That(result.ElectricalPowerWatts, Is.GreaterThan(0d));
        Assert.That(result.MotorTorqueNewtonMetres, Is.GreaterThan(0d));
        Assert.That(result.WheelTorqueNewtonMetres, Is.GreaterThan(result.MotorTorqueNewtonMetres));
        Assert.That(result.State.SpeedMetresPerSecond, Is.GreaterThan(0d));
        Assert.That(result.State.DistanceMetres, Is.GreaterThan(0d));
        Assert.That(result.State.ElectricalEnergyConsumedJoules, Is.GreaterThan(0d));
        Assert.That(result.ParameterSetId, Is.EqualTo("illustrative-ho-electric-v1"));
        Assert.That(result.ParameterMaturity, Is.EqualTo(HoElectricTrainStepper.ParameterMaturity.Illustrative));
        Assert.That(result.ParameterProvenance, Does.Contain("not manufacturer-calibrated"));
    }

    [Test]
    public void Advance_AdhesionOverloadLimitsRailForceAndAllowsWheelSlip()
    {
        var result = HoElectricTrainStepper.Advance(Locomotive(adhesion: 0.005d), Cars(), AtRest,
            new HoElectricTrainStepper.ControllerCommand(1d, 0d, 1), 12d, 1.2d, 0d, 0.02d);
        Assert.That(result.IsWheelSlipping, Is.True);
        Assert.That(result.ActualTractiveForceNewtons, Is.EqualTo(result.AdhesionLimitNewtons).Within(1e-12));
        Assert.That(result.ActualTractiveForceNewtons, Is.LessThan(result.RequestedTractiveForceNewtons));
        Assert.That(result.WheelSurfaceSpeedMetresPerSecond, Is.GreaterThan(Math.Abs(result.State.SpeedMetresPerSecond)));
    }

    [Test]
    public void Advance_ReversePropulsionReportsSignedRequestedAndActualRailForce()
    {
        var result = HoElectricTrainStepper.Advance(Locomotive(), Cars(), AtRest,
            new HoElectricTrainStepper.ControllerCommand(0.5d, 0d, -1), 12d, 1.2d, 0d, 0.02d);

        Assert.That(result.RequestedTractiveForceNewtons, Is.LessThan(0d));
        Assert.That(result.ActualTractiveForceNewtons, Is.LessThan(0d));
        Assert.That(Math.Abs(result.ActualTractiveForceNewtons),
            Is.LessThanOrEqualTo(result.AdhesionLimitNewtons));
    }

    [Test]
    public void Advance_HeavierConsistAcceleratesLessUnderSameCommand()
    {
        var command = new HoElectricTrainStepper.ControllerCommand(0.5d, 0d, 1);
        var light = HoElectricTrainStepper.Advance(Locomotive(), Cars(), AtRest, command, 12d, 1.2d, 0d, 0.02d);
        var heavy = HoElectricTrainStepper.Advance(Locomotive(),
            Cars(new HoElectricTrainStepper.CarDefinition("car-1", 0.12d, 0.002d)),
            AtRest, command, 12d, 1.2d, 0d, 0.02d);
        Assert.That(heavy.State.SpeedMetresPerSecond, Is.LessThan(light.State.SpeedMetresPerSecond));
    }

    [Test]
    public void Advance_RequestedReversalBrakesBeforeChangingDirection()
    {
        var moving = new HoElectricTrainStepper.TrainState(10, 0.2d, 0.1d, 0.2d, 400d, 0.1d);
        var first = HoElectricTrainStepper.Advance(Locomotive(), Cars(), moving,
            new HoElectricTrainStepper.ControllerCommand(1d, 2d, -1), 12d, 1.2d, 0d, 0.02d);
        Assert.That(first.IsDirectionChangePending, Is.True);
        Assert.That(first.MotorTorqueNewtonMetres, Is.Zero);
        Assert.That(first.State.SpeedMetresPerSecond, Is.GreaterThanOrEqualTo(0d));

        var stopped = first.State with { SpeedMetresPerSecond = 0d, MotorAngularVelocityRadiansPerSecond = 0d };
        var reverse = HoElectricTrainStepper.Advance(Locomotive(), Cars(), stopped,
            new HoElectricTrainStepper.ControllerCommand(0.5d, 0d, -1), 12d, 1.2d, 0d, 0.02d);
        Assert.That(reverse.State.SpeedMetresPerSecond, Is.LessThan(0d));
    }

    [Test]
    public void Advance_IsDeterministicAcrossRepeatedClosedRouteLaps()
    {
        var locomotive = Locomotive();
        var consist = Cars(new HoElectricTrainStepper.CarDefinition("car-1", 0.04d, 0.002d));
        var command = new HoElectricTrainStepper.ControllerCommand(0.4d, 0d, 1);
        var first = AtRest;
        var second = AtRest;
        const double routeLengthMetres = 2.4d;
        for (var step = 0; step < 2500; step++)
        {
            first = HoElectricTrainStepper.Advance(locomotive, consist, first, command, 12d, 1.2d, 0d, 0.02d).State;
            second = HoElectricTrainStepper.Advance(locomotive, consist, second, command, 12d, 1.2d, 0d, 0.02d).State;
        }
        Assert.That(second, Is.EqualTo(first));
        Assert.That(first.DistanceMetres, Is.GreaterThan(routeLengthMetres));
        var routeProgress = first.DistanceMetres % routeLengthMetres;
        Assert.That(routeProgress, Is.InRange(0d, routeLengthMetres));
        Assert.That(first.StepIndex, Is.EqualTo(2500));
    }

    [Test]
    public void Advance_RejectsInvalidCommandsAndTimestep()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HoElectricTrainStepper.Advance(Locomotive(), Cars(), AtRest,
            new HoElectricTrainStepper.ControllerCommand(1.1d, 0d, 1), 12d, 1.2d, 0d, 0.02d));
        Assert.Throws<ArgumentOutOfRangeException>(() => HoElectricTrainStepper.Advance(Locomotive(), Cars(), AtRest,
            new HoElectricTrainStepper.ControllerCommand(0d, 0d, 1), 12d, 1.2d, 0d, 0.3d));
    }
}
