using System.Numerics;
using NUnit.Framework;
using TheSingularityWorkshop.Physics.Acoustics;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class AcousticPressureFieldSamplerTests
{
    [Test]
    public void Sample_WithZeroReflectionCoefficients_MatchesFreeFieldPressureMagnitude()
    {
        var room = CreateRoom();
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        var field = AcousticPressureFieldSampler.Sample(source, room, 440d, 1, 1, 1);
        var sample = field.Samples.Single();
        var distance = Math.Sqrt(3d * 3d + 0d + 0d);
        var expected = AcousticPressureFieldSampler.ReferencePressurePascals *
                       Math.Pow(10d, 80d / 20d) / distance;

        Assert.That(sample.PressureMagnitudePascals, Is.EqualTo(expected).Within(1e-12));
        Assert.That(sample.ContributingPathCount, Is.EqualTo(1));
        Assert.That(field.Samples, Has.Count.EqualTo(1));
    }

    [Test]
    public void Sample_CoherentDirectAndReflectedPaths_ProduceConstructiveAndDestructiveInterference()
    {
        var room = new AcousticRoomBox(
            "room", new AcousticPosition3(0d, 0d, 0d), new AcousticPosition3(10d, 10d, 10d),
            xMinReflectionCoefficient: 0d, xMaxReflectionCoefficient: 1d,
            yMinReflectionCoefficient: 0d, yMaxReflectionCoefficient: 0d,
            zMinReflectionCoefficient: 0d, zMaxReflectionCoefficient: 0d);
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        // The sole interior grid point is (5,5,5): direct path = 3 m, reflected path = 13 m.
        var pathDifference = 10d;
        var constructive = AcousticPressureFieldSampler.Sample(
            source, room, 343d / pathDifference, 1, 1, 1).Samples.Single();
        var destructive = AcousticPressureFieldSampler.Sample(
            source, room, 343d / (2d * pathDifference), 1, 1, 1).Samples.Single();

        Assert.That(constructive.ContributingPathCount, Is.EqualTo(2));
        Assert.That(constructive.PressureMagnitudePascals, Is.EqualTo(
            AcousticPressureFieldSampler.ReferencePressurePascals * Math.Pow(10d, 80d / 20d) / 3d +
            AcousticPressureFieldSampler.ReferencePressurePascals * Math.Pow(10d, 80d / 20d) / 13d).Within(1e-10));
        Assert.That(destructive.PressureMagnitudePascals, Is.EqualTo(
            AcousticPressureFieldSampler.ReferencePressurePascals * Math.Pow(10d, 80d / 20d) / 3d -
            AcousticPressureFieldSampler.ReferencePressurePascals * Math.Pow(10d, 80d / 20d) / 13d).Within(1e-10));
    }

    [Test]
    public void Sample_DoublesFrequency_DoublesPhaseAccumulationForSamePath()
    {
        var room = CreateRoom();
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        var first = AcousticPressureFieldSampler.Sample(source, room, 100d, 1, 1, 1).Samples.Single();
        var second = AcousticPressureFieldSampler.Sample(source, room, 200d, 1, 1, 1).Samples.Single();
        var distance = 3d;
        var firstPhase = Math.Atan2(first.PressurePhasor.Imaginary, first.PressurePhasor.Real);
        var secondPhase = Math.Atan2(second.PressurePhasor.Imaginary, second.PressurePhasor.Real);

        Assert.That(firstPhase, Is.EqualTo(Math.IEEERemainder(-2d * Math.PI * 100d * distance / 343d, 2d * Math.PI)).Within(1e-12));
        Assert.That(secondPhase, Is.EqualTo(Math.IEEERemainder(-2d * Math.PI * 200d * distance / 343d, 2d * Math.PI)).Within(1e-12));
    }

    [Test]
    public void Sample_IsDeterministicAndUsesStableGridOrdering()
    {
        var room = CreateRoom();
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        var first = AcousticPressureFieldSampler.Sample(source, room, 440d, 2, 2, 2);
        var second = AcousticPressureFieldSampler.Sample(source, room, 440d, 2, 2, 2);

        Assert.That(first.Samples, Is.EqualTo(second.Samples));
        Assert.That(first.Samples, Has.Count.EqualTo(8));
        Assert.That(first.Samples[0].Position.X, Is.LessThan(first.Samples[1].Position.X));
    }

    [Test]
    public void Sample_RejectsInvalidFrequencyGridAndSourcePlacement()
    {
        var room = CreateRoom();
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        Assert.Throws<ArgumentOutOfRangeException>(() => AcousticPressureFieldSampler.Sample(source, room, 0d, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => AcousticPressureFieldSampler.Sample(source, room, double.NaN, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => AcousticPressureFieldSampler.Sample(source, room, 440d, 0, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => AcousticPressureFieldSampler.Sample(source, room, 440d, 100, 100, 100));
        var outside = new AcousticSource("outside", new AcousticPosition3(-1d, 5d, 5d), 80d);
        Assert.Throws<ArgumentOutOfRangeException>(() => AcousticPressureFieldSampler.Sample(outside, room, 440d, 1, 1, 1));
    }

    private static AcousticRoomBox CreateRoom() => new(
        "room", new AcousticPosition3(0d, 0d, 0d), new AcousticPosition3(10d, 10d, 10d),
        xMinReflectionCoefficient: 0d, xMaxReflectionCoefficient: 0d,
        yMinReflectionCoefficient: 0d, yMaxReflectionCoefficient: 0d,
        zMinReflectionCoefficient: 0d, zMaxReflectionCoefficient: 0d);
}
