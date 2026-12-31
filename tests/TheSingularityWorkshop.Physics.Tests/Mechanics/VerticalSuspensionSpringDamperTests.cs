using NUnit.Framework;
using TheSingularityWorkshop.Physics.Mechanics;

namespace TheSingularityWorkshop.Physics.Tests.Mechanics;

[TestFixture]
public sealed class VerticalSuspensionSpringDamperTests
{
    private static VerticalSuspensionSpringDamper.Definition Definition(
        double preload = 10d, double stiffness = 100d, double damping = 5d,
        double minimum = 0d, double maximum = 0.02d) =>
        new("wheel-suspension-1", preload, stiffness, damping, minimum, maximum);

    [Test]
    public void Evaluate_AtRestCompression_ReturnsPreloadOnly()
    {
        var result = VerticalSuspensionSpringDamper.Evaluate(Definition(damping: 5d), 0d, 0d);
        Assert.That(result.SpringForceNewtons, Is.EqualTo(10d));
        Assert.That(result.DamperForceNewtons, Is.Zero);
        Assert.That(result.SupportForceNewtons, Is.EqualTo(10d));
    }

    [Test]
    public void Evaluate_CompressionAndVelocity_AddSpringAndDamperLoads()
    {
        var result = VerticalSuspensionSpringDamper.Evaluate(Definition(), 0.01d, 0.2d);
        Assert.That(result.SpringForceNewtons, Is.EqualTo(11d));
        Assert.That(result.DamperForceNewtons, Is.EqualTo(1d));
        Assert.That(result.SupportForceNewtons, Is.EqualTo(12d));
    }

    [Test]
    public void Evaluate_ReboundVelocity_ReducesSupportWithoutAllowingTension()
    {
        var result = VerticalSuspensionSpringDamper.Evaluate(
            Definition(preload: 0d, stiffness: 100d, damping: 20d), 0.01d, -1d);
        Assert.That(result.SpringForceNewtons, Is.EqualTo(1d));
        Assert.That(result.DamperForceNewtons, Is.EqualTo(-20d));
        Assert.That(result.SupportForceNewtons, Is.Zero);
        Assert.That(result.SupportUnloaded, Is.True);
    }

    [Test]
    public void Evaluate_ClampsCompressionAtMaximumTravelAndReportsLimit()
    {
        var result = VerticalSuspensionSpringDamper.Evaluate(Definition(), 0.05d, 0d);
        Assert.That(result.AppliedCompressionMetres, Is.EqualTo(0.02d));
        Assert.That(result.SpringForceNewtons, Is.EqualTo(12d));
        Assert.That(result.AtMaximumTravel, Is.True);
        Assert.That(result.AtMinimumTravel, Is.False);
    }

    [Test]
    public void Evaluate_ClampsExtensionAtMinimumTravelAndReportsLimit()
    {
        var result = VerticalSuspensionSpringDamper.Evaluate(Definition(), -0.01d, 0d);
        Assert.That(result.AppliedCompressionMetres, Is.Zero);
        Assert.That(result.AtMinimumTravel, Is.True);
    }

    [Test]
    public void Evaluate_IsRepeatableForIdenticalInputs()
    {
        var first = VerticalSuspensionSpringDamper.Evaluate(Definition(), 0.01d, 0.2d);
        var second = VerticalSuspensionSpringDamper.Evaluate(Definition(), 0.01d, 0.2d);
        Assert.That(second, Is.EqualTo(first));
    }

    [Test]
    public void Evaluate_RejectsInvalidParametersAndSamples()
    {
        Assert.Throws<ArgumentException>(() => VerticalSuspensionSpringDamper.Evaluate(
            new VerticalSuspensionSpringDamper.Definition("", 0d, 1d, 1d, 0d, 1d), 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => VerticalSuspensionSpringDamper.Evaluate(
            Definition(maximum: 0d), 0d, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => VerticalSuspensionSpringDamper.Evaluate(
            Definition(), double.NaN, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() => VerticalSuspensionSpringDamper.Evaluate(
            Definition(), 0d, double.PositiveInfinity));
    }

    [Test]
    public void Evaluate_ThrowsWhenForceOverflows()
    {
        var definition = Definition(preload: double.MaxValue, stiffness: double.MaxValue, maximum: 1d);
        Assert.Throws<OverflowException>(() => VerticalSuspensionSpringDamper.Evaluate(definition, 1d, 0d));
    }
}
