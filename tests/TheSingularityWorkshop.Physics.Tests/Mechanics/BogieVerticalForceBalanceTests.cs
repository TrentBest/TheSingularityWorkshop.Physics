using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class BogieVerticalForceBalanceTests
{
    private static BogieCornerSuspensionLoadSet.Result Suspension(double preloadPerCorner = 250d)
    {
        var samples = Enum.GetValues<BogieCornerSuspensionLoadSet.Corner>()
            .Select(corner => new BogieCornerSuspensionLoadSet.CornerSample(
                corner,
                new VerticalSuspensionSpringDamper.Definition(
                    $"spring-{corner}", preloadPerCorner, 0d, 0d, 0d, 0.1d),
                0d,
                0d));
        return BogieCornerSuspensionLoadSet.Evaluate(samples);
    }

    [Test]
    public void Evaluate_EqualSupportAndWeight_ReturnsZeroVerticalAcceleration()
    {
        var result = BogieVerticalForceBalance.Evaluate(
            Suspension(),
            new BogieVerticalForceBalance.Input(100d, 10d, 0d));

        Assert.Multiple(() =>
        {
            Assert.That(result.SuspensionSupportForceNewtons, Is.EqualTo(1000d));
            Assert.That(result.WeightForceNewtons, Is.EqualTo(1000d));
            Assert.That(result.NetVerticalForceNewtons, Is.Zero);
            Assert.That(result.VerticalAccelerationMetresPerSecondSquared, Is.Zero);
        });
    }

    [Test]
    public void Evaluate_ExcessSupportProducesUpwardAcceleration()
    {
        var result = BogieVerticalForceBalance.Evaluate(
            Suspension(300d),
            new BogieVerticalForceBalance.Input(100d, 9.81d, 0d));

        Assert.That(result.NetVerticalForceNewtons, Is.EqualTo(219.0d).Within(1e-10));
        Assert.That(result.VerticalAccelerationMetresPerSecondSquared, Is.EqualTo(2.19d).Within(1e-12));
    }

    [Test]
    public void Evaluate_InsufficientSupportProducesDownwardAcceleration()
    {
        var result = BogieVerticalForceBalance.Evaluate(
            Suspension(100d),
            new BogieVerticalForceBalance.Input(100d, 9.81d, 0d));

        Assert.That(result.NetVerticalForceNewtons, Is.EqualTo(-581d).Within(1e-10));
        Assert.That(result.VerticalAccelerationMetresPerSecondSquared, Is.EqualTo(-5.81d).Within(1e-12));
    }

    [Test]
    public void Evaluate_ExternalVerticalForceUsesUpwardPositiveSignConvention()
    {
        var upward = BogieVerticalForceBalance.Evaluate(
            Suspension(),
            new BogieVerticalForceBalance.Input(100d, 10d, 125d));
        var downward = BogieVerticalForceBalance.Evaluate(
            Suspension(),
            new BogieVerticalForceBalance.Input(100d, 10d, -125d));

        Assert.That(upward.VerticalAccelerationMetresPerSecondSquared, Is.EqualTo(1.25d));
        Assert.That(downward.VerticalAccelerationMetresPerSecondSquared, Is.EqualTo(-1.25d));
    }

    [Test]
    public void ToWorldAcceleration_UsesTrackFrameUpwardNormal()
    {
        var result = BogieVerticalForceBalance.Evaluate(
            Suspension(300d),
            new BogieVerticalForceBalance.Input(100d, 9.81d, 0d));
        var frame = new TrackLocalFrame(
            Vector3d.Zero,
            new Vector3d(1d, 0d, 0d),
            new Vector3d(0d, 0d, 1d),
            new Vector3d(0d, -1d, 0d));

        var world = result.ToWorldAcceleration(frame);
        Assert.Multiple(() =>
        {
            Assert.That(world.X, Is.EqualTo(0d).Within(1e-12));
            Assert.That(world.Y, Is.EqualTo(0d).Within(1e-12));
            Assert.That(world.Z, Is.EqualTo(2.19d).Within(1e-12));
        });
    }

    [Test]
    public void Evaluate_RejectsNullAndInvalidInputs()
    {
        var suspension = Suspension();
        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentNullException>(() =>
                BogieVerticalForceBalance.Evaluate(null!, new BogieVerticalForceBalance.Input(1d, 1d, 0d)));
            Assert.Throws<ArgumentNullException>(() =>
                BogieVerticalForceBalance.Evaluate(suspension, null!));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieVerticalForceBalance.Evaluate(suspension, new BogieVerticalForceBalance.Input(0d, 1d, 0d)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieVerticalForceBalance.Evaluate(suspension, new BogieVerticalForceBalance.Input(1d, -1d, 0d)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                BogieVerticalForceBalance.Evaluate(suspension, new BogieVerticalForceBalance.Input(1d, 1d, double.NaN)));
        });
    }

    [Test]
    public void Evaluate_RejectsNonFiniteForceArithmetic()
    {
        Assert.Throws<ArithmeticException>(() =>
            BogieVerticalForceBalance.Evaluate(
                Suspension(),
                new BogieVerticalForceBalance.Input(double.MaxValue, 2d, 0d)));
    }
}
