using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class WheelRailRollingContactTests
{
    [Test]
    public void Resolve_StickingImpulseEnforcesNoSlipAndConservesMomentum()
    {
        var result = WheelRailRollingContact.Resolve(
            vehicleMassKg: 2d,
            wheelsetRotationalInertiaKgMetresSquared: 0.5d,
            wheelRadiusMetres: 0.25d,
            normalLoadNewtons: 100d,
            adhesionCoefficient: 1d,
            vehicleSpeedMetresPerSecond: 1d,
            wheelAngularVelocityRadiansPerSecond: 0d,
            deltaTimeSeconds: 0.1d);

        Assert.That(result.ContactRegime, Is.EqualTo(WheelRailRollingContact.Regime.Sticking));
        Assert.That(result.VehicleSpeedMetresPerSecond, Is.EqualTo(0.2d).Within(1e-12));
        Assert.That(result.WheelAngularVelocityRadiansPerSecond, Is.EqualTo(0.8d).Within(1e-12));
        Assert.That(result.FinalSlipSpeedMetresPerSecond, Is.EqualTo(0d).Within(1e-12));
        Assert.That(result.AppliedImpulseNewtonSeconds, Is.EqualTo(-1.6d).Within(1e-12));

        var initialMomentum = 2d * 1d;
        var finalMomentum = (2d * result.VehicleSpeedMetresPerSecond) +
            (0.5d / 0.25d) * result.WheelAngularVelocityRadiansPerSecond;
        Assert.That(finalMomentum, Is.EqualTo(initialMomentum).Within(1e-12));
        Assert.That(result.EnergyDissipatedJoules, Is.EqualTo(0.8d).Within(1e-12));
    }

    [Test]
    public void Resolve_AdhesionLimitedImpulseRetainsSlipAndReportsContactForce()
    {
        var result = WheelRailRollingContact.Resolve(
            vehicleMassKg: 2d,
            wheelsetRotationalInertiaKgMetresSquared: 0.5d,
            wheelRadiusMetres: 0.25d,
            normalLoadNewtons: 10d,
            adhesionCoefficient: 0.1d,
            vehicleSpeedMetresPerSecond: 1d,
            wheelAngularVelocityRadiansPerSecond: 0d,
            deltaTimeSeconds: 0.1d);

        Assert.That(result.ContactRegime, Is.EqualTo(WheelRailRollingContact.Regime.Sliding));
        Assert.That(result.AppliedImpulseNewtonSeconds, Is.EqualTo(-0.1d).Within(1e-12));
        Assert.That(result.MaximumImpulseNewtonSeconds, Is.EqualTo(0.1d).Within(1e-12));
        Assert.That(result.AverageContactForceNewtons, Is.EqualTo(-1d).Within(1e-12));
        Assert.That(result.FinalSlipSpeedMetresPerSecond, Is.GreaterThan(0d));
        Assert.That(result.EnergyDissipatedJoules, Is.GreaterThan(0d));
    }

    [Test]
    public void Resolve_AlreadyRollingStateDoesNotChange()
    {
        var result = WheelRailRollingContact.Resolve(
            2d, 0.5d, 0.25d, 100d, 0.3d, 1d, 4d, 0.02d);

        Assert.That(result.ContactRegime, Is.EqualTo(WheelRailRollingContact.Regime.NoSlip));
        Assert.That(result.AppliedImpulseNewtonSeconds, Is.Zero);
        Assert.That(result.VehicleSpeedMetresPerSecond, Is.EqualTo(1d));
        Assert.That(result.WheelAngularVelocityRadiansPerSecond, Is.EqualTo(4d));
        Assert.That(result.EnergyDissipatedJoules, Is.Zero);
    }

    [Test]
    public void Resolve_RejectsOverflowingAdhesionBoundEvenWhenAlreadyRolling()
    {
        Assert.Throws<OverflowException>(() =>
            WheelRailRollingContact.Resolve(
                2d, 0.5d, 0.25d,
                normalLoadNewtons: 1e308,
                adhesionCoefficient: 1e308,
                vehicleSpeedMetresPerSecond: 1d,
                wheelAngularVelocityRadiansPerSecond: 4d,
                deltaTimeSeconds: 0.1d));
    }

    [Test]
    public void Resolve_RejectsInvalidPhysicalInputs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailRollingContact.Resolve(0d, 0.5d, 0.25d, 10d, 0.3d, 1d, 0d, 0.02d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailRollingContact.Resolve(2d, 0.5d, 0.25d, 10d, -0.1d, 1d, 0d, 0.02d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WheelRailRollingContact.Resolve(2d, 0.5d, 0.25d, 10d, 0.3d, 1d, 0d, 0d));
    }
}
