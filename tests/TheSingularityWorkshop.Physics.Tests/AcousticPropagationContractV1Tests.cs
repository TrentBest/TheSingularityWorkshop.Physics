using NUnit.Framework;
using TheSingularityWorkshop.Physics.Acoustics;

namespace TheSingularityWorkshop.Physics.Tests;

[TestFixture]
public sealed class AcousticPropagationContractV1Tests
{
    private static readonly AcousticRoomBox Room = new(
        "studio-room",
        new AcousticPosition3(0d, 0d, 0d),
        new AcousticPosition3(20d, 20d, 20d),
        xMinReflectionCoefficient: 0d,
        xMaxReflectionCoefficient: 0d,
        yMinReflectionCoefficient: 0d,
        yMaxReflectionCoefficient: 0d,
        zMinReflectionCoefficient: 0d,
        zMaxReflectionCoefficient: 0d);

    [Test]
    public void Calculate_MapsEachReceiverAndPreservesChannelAndIdentityWhenReceiverMoves()
    {
        var resolver = CreateResolver();
        var near = Calculate(
            resolver,
            new AcousticPropagationReceiverInput(
                "mic-left", new AcousticPosition3(5d, 5d, 5d),
                new AcousticPosition3(0d, 0d, -1d), 2));
        var far = Calculate(
            resolver,
            new AcousticPropagationReceiverInput(
                "mic-left", new AcousticPosition3(8d, 5d, 5d),
                new AcousticPosition3(0d, 0d, -1d), 2));

        Assert.That(near.Succeeded, Is.True, near.Message);
        Assert.That(far.Succeeded, Is.True, far.Message);
        Assert.That(near.SourceId, Is.EqualTo("source-main"));
        Assert.That(far.SourceId, Is.EqualTo(near.SourceId));
        Assert.That(near.VenueId, Is.EqualTo("venue-studio"));
        Assert.That(far.VenueVersion, Is.EqualTo(near.VenueVersion));
        Assert.That(near.MicrophoneRigId, Is.EqualTo("rig-stereo"));
        Assert.That(near.Channels, Has.Count.EqualTo(1));
        Assert.That(far.Channels, Has.Count.EqualTo(1));
        Assert.That(near.Channels[0].MicrophoneId, Is.EqualTo("mic-left"));
        Assert.That(far.Channels[0].MicrophoneId, Is.EqualTo("mic-left"));
        Assert.That(near.Channels[0].ChannelIndex, Is.EqualTo(2));
        Assert.That(far.Channels[0].ChannelIndex, Is.EqualTo(2));
        Assert.That(near.Channels[0].Forward, Is.EqualTo(new AcousticPosition3(0d, 0d, -1d)));
        Assert.That(near.Channels[0].Response.SourceId, Is.EqualTo("source-main"));
        Assert.That(near.Channels[0].Response.ListenerId, Is.EqualTo("mic-left"));
        Assert.That(near.Channels[0].Response.RoomId, Is.EqualTo("studio-room"));
        Assert.That(near.SolverId, Is.EqualTo(AcousticPropagationContractV1.SolverId));
        Assert.That(near.SolverRevision, Is.EqualTo(AcousticPropagationContractV1.SolverRevision));
        Assert.That(near.RoomGeometryRevision, Is.EqualTo("studio-geometry-r7"));

        var nearDirect = near.Channels[0].Response.Taps.Single(tap => tap.PathId == "direct");
        var farDirect = far.Channels[0].Response.Taps.Single(tap => tap.PathId == "direct");
        Assert.That(nearDirect.PathLengthMeters, Is.EqualTo(3d).Within(1e-12));
        Assert.That(farDirect.PathLengthMeters, Is.EqualTo(6d).Within(1e-12));
        Assert.That(farDirect.DelaySeconds, Is.GreaterThan(nearDirect.DelaySeconds));
        Assert.That(farDirect.PressureGain, Is.LessThan(nearDirect.PressureGain));
    }

    [Test]
    public void Calculate_PreservesMultipleReceiversInStableChannelOrder()
    {
        var result = Calculate(
            CreateResolver(),
            new AcousticPropagationReceiverInput(
                "mic-right", new AcousticPosition3(7d, 5d, 5d),
                new AcousticPosition3(0d, 0d, -1d), 7),
            new AcousticPropagationReceiverInput(
                "mic-left", new AcousticPosition3(5d, 5d, 5d),
                new AcousticPosition3(0d, 0d, -1d), 2));

        Assert.That(result.Succeeded, Is.True, result.Message);
        Assert.That(result.Channels.Select(channel => channel.ChannelIndex), Is.EqualTo(new[] { 2, 7 }));
        Assert.That(result.Channels.Select(channel => channel.MicrophoneId), Is.EqualTo(new[] { "mic-left", "mic-right" }));
    }

    [Test]
    public void Calculate_RejectsUnsupportedContractVersionAndCoordinateFrameExplicitly()
    {
        var version = Calculate(CreateResolver(), contractVersion: 2);
        var frame = Calculate(CreateResolver(), upAxis: "+X");

        Assert.That(version.Succeeded, Is.False);
        Assert.That(version.Failure, Is.EqualTo(AcousticPropagationFailure.UnsupportedContractVersion));
        Assert.That(version.Channels, Is.Empty);
        Assert.That(version.Message, Does.Contain("expected v1"));

        Assert.That(frame.Succeeded, Is.False);
        Assert.That(frame.Failure, Is.EqualTo(AcousticPropagationFailure.UnsupportedCoordinateFrame));
        Assert.That(frame.Channels, Is.Empty);
    }

    [Test]
    public void Calculate_RejectsMissingOrMismatchedPinnedRoomGeometry()
    {
        var missing = Calculate(new TestResolver(null));
        var mismatched = Calculate(CreateResolver(frameId: "other-frame"));

        Assert.That(missing.Succeeded, Is.False);
        Assert.That(missing.Failure, Is.EqualTo(AcousticPropagationFailure.RoomGeometryUnavailable));
        Assert.That(mismatched.Succeeded, Is.False);
        Assert.That(mismatched.Failure, Is.EqualTo(AcousticPropagationFailure.RoomGeometryFrameMismatch));
    }

    [Test]
    public void Calculate_ReportsReceiverOutsideRoomAndCoincidentPositionsWithoutPartialResults()
    {
        var outside = Calculate(
            CreateResolver(),
            new AcousticPropagationReceiverInput(
                "mic-outside", new AcousticPosition3(25d, 5d, 5d),
                new AcousticPosition3(0d, 0d, -1d), 0));
        var coincident = Calculate(
            CreateResolver(),
            new AcousticPropagationReceiverInput(
                "mic-source", new AcousticPosition3(2d, 5d, 5d),
                new AcousticPosition3(0d, 0d, -1d), 0));

        Assert.That(outside.Succeeded, Is.False);
        Assert.That(outside.Failure, Is.EqualTo(AcousticPropagationFailure.ReceiverOutsideRoom));
        Assert.That(outside.Channels, Is.Empty);
        Assert.That(coincident.Succeeded, Is.False);
        Assert.That(coincident.Failure, Is.EqualTo(AcousticPropagationFailure.CoincidentSourceAndReceiver));
        Assert.That(coincident.Channels, Is.Empty);
    }

    [Test]
    public void Calculate_ReportsSourceOutsideRoomBeforeReceiverPlacementFailures()
    {
        var sourceOutside = Calculate(
            CreateResolver(),
            sourcePosition: new AcousticPosition3(25d, 5d, 5d));
        var bothOutside = Calculate(
            CreateResolver(),
            sourcePosition: new AcousticPosition3(25d, 5d, 5d),
            receivers: new[]
            {
                new AcousticPropagationReceiverInput(
                    "mic-outside", new AcousticPosition3(25d, 5d, 5d),
                    new AcousticPosition3(0d, 0d, -1d), 0)
            });

        Assert.That(sourceOutside.Succeeded, Is.False);
        Assert.That(sourceOutside.Failure, Is.EqualTo(AcousticPropagationFailure.SourceOutsideRoom));
        Assert.That(sourceOutside.Channels, Is.Empty);
        Assert.That(bothOutside.Succeeded, Is.False);
        Assert.That(bothOutside.Failure, Is.EqualTo(AcousticPropagationFailure.SourceOutsideRoom));
        Assert.That(bothOutside.Channels, Is.Empty);
    }

    [Test]
    public void Calculate_IsRepeatableForIdenticalRequest()
    {
        var receiver = new AcousticPropagationReceiverInput(
            "mic-left", new AcousticPosition3(5d, 5d, 5d),
            new AcousticPosition3(0d, 0d, -1d), 2);
        var first = Calculate(CreateResolver(), receiver);
        var second = Calculate(CreateResolver(), receiver);

        Assert.That(second.Succeeded, Is.EqualTo(first.Succeeded));
        Assert.That(second.Channels[0].Response.Taps, Is.EqualTo(first.Channels[0].Response.Taps));
        Assert.That(second.Channels[0].Response.MaximumDelaySeconds,
            Is.EqualTo(first.Channels[0].Response.MaximumDelaySeconds));
    }

    [TestCase(double.NaN, 0d, 1d)]
    [TestCase(double.PositiveInfinity, 0d, 1d)]
    [TestCase(0d, double.NegativeInfinity, 1d)]
    [TestCase(0d, 1d, double.NaN)]
    public void AcousticPosition3_RejectsNonFiniteReceiverForwardCoordinates(double x, double y, double z)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AcousticPosition3(x, y, z));
    }

    [Test]
    public void Calculate_RejectsDefaultZeroReceiverForwardVector()
    {
        var receiver = new AcousticPropagationReceiverInput(
            "mic-zero-forward",
            new AcousticPosition3(5d, 5d, 5d),
            default,
            0);

        Assert.Throws<ArgumentException>(() => Calculate(CreateResolver(), receiver));
    }

    private static AcousticPropagationResult Calculate(
        IAcousticRoomResolver resolver,
        params AcousticPropagationReceiverInput[] receivers) =>
        Calculate(resolver, contractVersion: AcousticPropagationContractV1.ContractVersion, receivers: receivers);

    private static AcousticPropagationResult Calculate(
        IAcousticRoomResolver resolver,
        int contractVersion = AcousticPropagationContractV1.ContractVersion,
        string upAxis = "+Z",
        AcousticPosition3? sourcePosition = null,
        params AcousticPropagationReceiverInput[] receivers) =>
        AcousticPropagationContractV1.Calculate(
            contractVersion,
            "source-main",
            sourcePosition ?? new AcousticPosition3(2d, 5d, 5d),
            84d,
            1d,
            "venue-studio",
            3,
            "studio-frame-v1",
            "metre",
            upAxis,
            "right",
            "rig-stereo",
            receivers.Length == 0
                ? new[] { new AcousticPropagationReceiverInput(
                    "mic-default", new AcousticPosition3(5d, 5d, 5d),
                    new AcousticPosition3(0d, 0d, -1d), 0) }
                : receivers,
            343d,
            resolver);

    private static TestResolver CreateResolver(string frameId = "studio-frame-v1") =>
        new(new AcousticRoomBinding(
            "venue-studio", 3, frameId, "studio-geometry-r7", "metre", "+Z", "right", Room));

    private sealed class TestResolver(AcousticRoomBinding? binding) : IAcousticRoomResolver
    {
        public AcousticRoomBinding? Resolve(string venueId, int venueVersion) =>
            binding is not null && binding.VenueId == venueId && binding.VenueVersion == venueVersion
                ? binding
                : null;
    }
}
