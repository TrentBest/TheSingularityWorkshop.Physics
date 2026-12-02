using NUnit.Framework;
using TheSingularityWorkshop.Physics.Acoustics;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class FirstOrderRoomImpulseResponseTests
{
    [Test]
    public void Create_WithNoReflections_ReturnsOnlyTheDirectArrival()
    {
        var room = CreateRoom();
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        var listener = new AcousticListener("listener", new AcousticPosition3(5d, 5d, 5d));

        var response = FirstOrderRoomImpulseResponse.Create(source, listener, room);

        Assert.That(response.SourceId, Is.EqualTo("source"));
        Assert.That(response.ListenerId, Is.EqualTo("listener"));
        Assert.That(response.RoomId, Is.EqualTo("room"));
        Assert.That(response.Taps, Has.Count.EqualTo(1));
        Assert.That(response.Taps[0].PathId, Is.EqualTo("direct"));
        Assert.That(response.Taps[0].PathLengthMeters, Is.EqualTo(3d).Within(1e-12));
        Assert.That(response.Taps[0].DelaySeconds, Is.EqualTo(3d / 343d).Within(1e-12));
        Assert.That(response.Taps[0].PressureGain, Is.EqualTo(1d / 3d).Within(1e-12));
        Assert.That(response.MaximumDelaySeconds, Is.EqualTo(3d / 343d).Within(1e-12));
    }

    [Test]
    public void Create_WithOneReflectiveWall_IncludesASecondDelayedArrival()
    {
        var room = new AcousticRoomBox(
            "room", new AcousticPosition3(0d, 0d, 0d), new AcousticPosition3(10d, 10d, 10d),
            xMinReflectionCoefficient: 0d, xMaxReflectionCoefficient: 0.5d,
            yMinReflectionCoefficient: 0d, yMaxReflectionCoefficient: 0d,
            zMinReflectionCoefficient: 0d, zMaxReflectionCoefficient: 0d);
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        var listener = new AcousticListener("listener", new AcousticPosition3(5d, 5d, 5d));

        var response = FirstOrderRoomImpulseResponse.Create(source, listener, room);

        Assert.That(response.Taps, Has.Count.EqualTo(2));
        Assert.That(response.Taps[0].PathId, Is.EqualTo("direct"));
        Assert.That(response.Taps[1].PathId, Is.EqualTo("x-max"));
        Assert.That(response.Taps[1].PathLengthMeters, Is.EqualTo(13d).Within(1e-12));
        Assert.That(response.Taps[1].DelaySeconds, Is.EqualTo(13d / 343d).Within(1e-12));
        Assert.That(response.Taps[1].PressureGain, Is.EqualTo(0.5d / 13d).Within(1e-12));
        Assert.That(response.Taps[1].DelaySeconds, Is.GreaterThan(response.Taps[0].DelaySeconds));
    }

    [Test]
    public void Create_SortsArrivalsByDelayAndPreservesStableWallOrderForEqualDelays()
    {
        var room = new AcousticRoomBox(
            "room", new AcousticPosition3(0d, 0d, 0d), new AcousticPosition3(10d, 10d, 10d),
            xMinReflectionCoefficient: 0.4d, xMaxReflectionCoefficient: 0.4d,
            yMinReflectionCoefficient: 0.4d, yMaxReflectionCoefficient: 0.4d,
            zMinReflectionCoefficient: 0d, zMaxReflectionCoefficient: 0d);
        var source = new AcousticSource("source", new AcousticPosition3(5d, 5d, 5d), 80d);
        var listener = new AcousticListener("listener", new AcousticPosition3(4d, 4d, 5d));

        var response = FirstOrderRoomImpulseResponse.Create(source, listener, room);

        Assert.That(response.Taps, Has.Count.EqualTo(5));
        Assert.That(response.Taps.Select(tap => tap.DelaySeconds), Is.Ordered.Ascending);
        Assert.That(Math.Abs(response.Taps[1].DelaySeconds - response.Taps[2].DelaySeconds), Is.LessThan(1e-12));
        Assert.That(Math.Abs(response.Taps[3].DelaySeconds - response.Taps[4].DelaySeconds), Is.LessThan(1e-12));
        Assert.That(response.Taps.Select(tap => tap.PathId),
            Is.EqualTo(new[] { "direct", "x-min", "y-min", "x-max", "y-max" }));
    }

    [Test]
    public void Create_ChangesDelayWhenSoundSpeedChangesButPreservesPathGain()
    {
        var room = CreateRoom();
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        var listener = new AcousticListener("listener", new AcousticPosition3(5d, 5d, 5d));

        var normal = FirstOrderRoomImpulseResponse.Create(source, listener, room, 343d);
        var slower = FirstOrderRoomImpulseResponse.Create(source, listener, room, 300d);

        Assert.That(slower.Taps[0].DelaySeconds, Is.GreaterThan(normal.Taps[0].DelaySeconds));
        Assert.That(slower.Taps[0].PressureGain, Is.EqualTo(normal.Taps[0].PressureGain));
    }

    [Test]
    public void Create_RejectsInvalidSoundSpeedPositionsAndCoincidentSourceListener()
    {
        var room = CreateRoom();
        var source = new AcousticSource("source", new AcousticPosition3(2d, 5d, 5d), 80d);
        var listener = new AcousticListener("listener", new AcousticPosition3(5d, 5d, 5d));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FirstOrderRoomImpulseResponse.Create(source, listener, room, 0d));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FirstOrderRoomImpulseResponse.Create(
                new AcousticSource("outside", new AcousticPosition3(-1d, 5d, 5d), 80d), listener, room));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            FirstOrderRoomImpulseResponse.Create(
                source, new AcousticListener("outside", new AcousticPosition3(11d, 5d, 5d)), room));
        Assert.Throws<ArgumentException>(() =>
            FirstOrderRoomImpulseResponse.Create(
                source, new AcousticListener("same-position", source.Position), room));
    }

    private static AcousticRoomBox CreateRoom() => new(
        "room", new AcousticPosition3(0d, 0d, 0d), new AcousticPosition3(10d, 10d, 10d),
        xMinReflectionCoefficient: 0d, xMaxReflectionCoefficient: 0d,
        yMinReflectionCoefficient: 0d, yMaxReflectionCoefficient: 0d,
        zMinReflectionCoefficient: 0d, zMaxReflectionCoefficient: 0d);
}
