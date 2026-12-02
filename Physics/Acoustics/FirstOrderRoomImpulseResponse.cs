namespace TheSingularityWorkshop.Physics.Acoustics;

/// <summary>One arrival in a sparse, first-order acoustic impulse-response approximation.</summary>
/// <param name="PathId">Stable path identity: direct or one of the six room wall identifiers.</param>
/// <param name="PathLengthMeters">Geometric propagation length in metres.</param>
/// <param name="DelaySeconds">Propagation delay from source to receiver in seconds.</param>
/// <param name="PressureGain">Dimensionless pressure-amplitude transfer ratio relative to the source reference-distance signal.</param>
public readonly record struct AcousticImpulseResponseTap(
    string PathId,
    double PathLengthMeters,
    double DelaySeconds,
    double PressureGain);

/// <summary>Sparse direct-plus-first-order-reflection impulse-response data for one source/listener/room configuration.</summary>
/// <remarks>
/// The response represents ideal delayed pressure paths, not a sampled PCM buffer. An audio engine can
/// apply the taps to a source signal using delay lines or convolution with an explicit fractional-delay
/// policy. The current model has frequency-independent, real pressure gains and omits diffuse/repeated
/// reflections, frequency-dependent wall response, air absorption, diffraction, and reverberant decay.
/// </remarks>
public sealed class AcousticImpulseResponse
{
    internal AcousticImpulseResponse(
        string sourceId,
        string listenerId,
        string roomId,
        double speedOfSoundMetersPerSecond,
        IReadOnlyList<AcousticImpulseResponseTap> taps)
    {
        SourceId = sourceId;
        ListenerId = listenerId;
        RoomId = roomId;
        SpeedOfSoundMetersPerSecond = speedOfSoundMetersPerSecond;
        Taps = taps;
        MaximumDelaySeconds = taps.Count == 0 ? 0d : taps.Max(tap => tap.DelaySeconds);
    }

    /// <summary>Stable source identity used to calculate the response.</summary>
    public string SourceId { get; }

    /// <summary>Stable listener identity used to calculate the response.</summary>
    public string ListenerId { get; }

    /// <summary>Stable room identity used to calculate the response.</summary>
    public string RoomId { get; }

    /// <summary>Configured sound speed in metres per second.</summary>
    public double SpeedOfSoundMetersPerSecond { get; }

    /// <summary>Direct and reflected arrivals, ordered by delay with stable path ordering for ties.</summary>
    public IReadOnlyList<AcousticImpulseResponseTap> Taps { get; }

    /// <summary>Delay of the latest represented arrival in seconds.</summary>
    public double MaximumDelaySeconds { get; }
}

/// <summary>Builds a sparse early-reflection impulse response from direct and first-order room paths.</summary>
/// <remarks>
/// The resulting taps represent h(t) = sum(g_i * delta(t - delay_i)). PressureGain is dimensionless:
/// the source waveform is interpreted as pressure at its declared reference distance, and each path
/// applies the declared point-source spreading clamp plus its wall pressure-reflection coefficient.
/// This is a reusable path response, not a full room impulse response or a rendered audio signal.
/// </remarks>
public static class FirstOrderRoomImpulseResponse
{
    /// <summary>
    /// Creates a sparse response containing the direct arrival and each geometrically valid first-order wall reflection.
    /// </summary>
    public static AcousticImpulseResponse Create(
        AcousticSource source,
        AcousticListener listener,
        AcousticRoomBox room,
        double speedOfSoundMetersPerSecond = FreeFieldAcoustics.DefaultSpeedOfSoundMetersPerSecond)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(listener);
        ArgumentNullException.ThrowIfNull(room);
        if (!double.IsFinite(speedOfSoundMetersPerSecond) || speedOfSoundMetersPerSecond <= 0d)
            throw new ArgumentOutOfRangeException(nameof(speedOfSoundMetersPerSecond),
                "Sound speed must be finite and greater than zero.");
        if (!room.ContainsInterior(source.Position))
            throw new ArgumentOutOfRangeException(nameof(source), "The source must be strictly inside the room bounds.");
        if (!room.ContainsInterior(listener.Position))
            throw new ArgumentOutOfRangeException(nameof(listener), "The listener must be strictly inside the room bounds.");

        var direct = FreeFieldAcoustics.Observe(source, listener, speedOfSoundMetersPerSecond);
        if (direct.DistanceMeters <= 0d)
            throw new ArgumentException("A point source and listener must occupy different positions.", nameof(listener));

        var taps = new List<AcousticImpulseResponseTap>(7)
        {
            new(
                "direct",
                direct.DistanceMeters,
                direct.PropagationDelaySeconds,
                source.ReferenceDistanceMeters / Math.Max(direct.DistanceMeters, source.ReferenceDistanceMeters))
        };

        foreach (var reflection in FirstOrderRoomReflections.Observe(
                     source, listener, room, speedOfSoundMetersPerSecond))
        {
            var gain = reflection.ReflectionCoefficient * source.ReferenceDistanceMeters /
                       Math.Max(reflection.PathLengthMeters, source.ReferenceDistanceMeters);
            if (!double.IsFinite(gain) || gain < 0d)
                throw new ArithmeticException("Reflected pressure gain is outside the representable numeric range.");

            taps.Add(new AcousticImpulseResponseTap(
                reflection.SurfaceId,
                reflection.PathLengthMeters,
                reflection.PropagationDelaySeconds,
                gain));
        }

        var ordered = taps
            .OrderBy(tap => tap.DelaySeconds)
            .ToArray();

        return new AcousticImpulseResponse(
            source.Id,
            listener.Id,
            room.Id,
            speedOfSoundMetersPerSecond,
            Array.AsReadOnly(ordered));
    }
}
