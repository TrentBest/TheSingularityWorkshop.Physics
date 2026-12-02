using System.Numerics;

namespace TheSingularityWorkshop.Physics.Acoustics;

/// <summary>One steady-state, single-frequency pressure observation at a spatial sample.</summary>
/// <param name="Position">Sample position in metres.</param>
/// <param name="PressurePhasor">Complex RMS pressure in pascals; phase is relative to the source reference phase.</param>
/// <param name="PressureMagnitudePascals">RMS pressure magnitude in pascals.</param>
/// <param name="LevelDbSpl">Sound-pressure level relative to 20 micropascals.</param>
/// <param name="ContributingPathCount">Direct path plus valid first-order reflected paths.</param>
public readonly record struct AcousticPressureFieldSample(
    AcousticPosition3 Position,
    Complex PressurePhasor,
    double PressureMagnitudePascals,
    double LevelDbSpl,
    int ContributingPathCount);

/// <summary>Deterministic spatial samples from a bounded steady-state single-tone acoustic field.</summary>
/// <remarks>
/// This is a frequency-domain analytic approximation. It coherently sums a direct path and at most
/// one specular reflection from each of six axis-aligned room walls. It is not a waveform, impulse
/// response, transient solver, measured room response, or production room-acoustics solver.
/// </remarks>
public sealed class AcousticPressureField
{
    internal AcousticPressureField(
        string roomId,
        string sourceId,
        double frequencyHertz,
        double speedOfSoundMetersPerSecond,
        AcousticPosition3 gridMinimum,
        AcousticPosition3 gridMaximum,
        int xSamples,
        int ySamples,
        int zSamples,
        IReadOnlyList<AcousticPressureFieldSample> samples)
    {
        RoomId = roomId;
        SourceId = sourceId;
        FrequencyHertz = frequencyHertz;
        SpeedOfSoundMetersPerSecond = speedOfSoundMetersPerSecond;
        GridMinimum = gridMinimum;
        GridMaximum = gridMaximum;
        XSamples = xSamples;
        YSamples = ySamples;
        ZSamples = zSamples;
        Samples = samples;
    }

    /// <summary>Stable identifier of the room used for this field.</summary>
    public string RoomId { get; }
    /// <summary>Stable identifier of the point source used for this field.</summary>
    public string SourceId { get; }
    /// <summary>Steady-state tone frequency in hertz.</summary>
    public double FrequencyHertz { get; }
    /// <summary>Configured sound speed in metres per second.</summary>
    public double SpeedOfSoundMetersPerSecond { get; }
    /// <summary>Room minimum corner in metres; grid samples lie strictly inside these bounds.</summary>
    public AcousticPosition3 GridMinimum { get; }
    /// <summary>Room maximum corner in metres; grid samples lie strictly inside these bounds.</summary>
    public AcousticPosition3 GridMaximum { get; }
    /// <summary>Number of interior samples along the X axis.</summary>
    public int XSamples { get; }
    /// <summary>Number of interior samples along the Y axis.</summary>
    public int YSamples { get; }
    /// <summary>Number of interior samples along the Z axis.</summary>
    public int ZSamples { get; }
    /// <summary>Samples in deterministic Z-major, then Y, then X order.</summary>
    public IReadOnlyList<AcousticPressureFieldSample> Samples { get; }
}

/// <summary>Samples a bounded, coherent, steady-state pressure field for one pure tone.</summary>
public static class AcousticPressureFieldSampler
{
    /// <summary>Maximum number of spatial samples accepted by one call.</summary>
    public const int MaximumSampleCount = 250_000;

    /// <summary>Standard reference pressure for sound-pressure level, in pascals RMS.</summary>
    public const double ReferencePressurePascals = 0.000020d;

    /// <summary>
    /// Samples interior points on a regular grid, including the direct path and valid first-order reflections.
    /// The sample counts describe the number of interior points on each axis; room boundaries are excluded.
    /// </summary>
    public static AcousticPressureField Sample(
        AcousticSource source,
        AcousticRoomBox room,
        double frequencyHertz,
        int xSamples,
        int ySamples,
        int zSamples,
        double speedOfSoundMetersPerSecond = FreeFieldAcoustics.DefaultSpeedOfSoundMetersPerSecond)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(room);
        if (!room.ContainsInterior(source.Position))
            throw new ArgumentOutOfRangeException(nameof(source), "The source must be strictly inside the room bounds.");
        if (!double.IsFinite(frequencyHertz) || frequencyHertz <= 0d)
            throw new ArgumentOutOfRangeException(nameof(frequencyHertz), "Tone frequency must be finite and greater than zero.");
        if (!double.IsFinite(speedOfSoundMetersPerSecond) || speedOfSoundMetersPerSecond <= 0d)
            throw new ArgumentOutOfRangeException(nameof(speedOfSoundMetersPerSecond), "Sound speed must be finite and greater than zero.");
        if (xSamples <= 0) throw new ArgumentOutOfRangeException(nameof(xSamples), "Each grid dimension must contain at least one sample.");
        if (ySamples <= 0) throw new ArgumentOutOfRangeException(nameof(ySamples), "Each grid dimension must contain at least one sample.");
        if (zSamples <= 0) throw new ArgumentOutOfRangeException(nameof(zSamples), "Each grid dimension must contain at least one sample.");

        var sampleCount = (long)xSamples * ySamples * zSamples;
        if (sampleCount > MaximumSampleCount)
            throw new ArgumentOutOfRangeException(nameof(xSamples), $"Grid sample count cannot exceed {MaximumSampleCount}.");

        var p0Rms = ReferencePressurePascals * Math.Pow(10d, source.ReferenceLevelDbSpl / 20d);
        if (!double.IsFinite(p0Rms) || p0Rms <= 0d)
            throw new ArgumentOutOfRangeException(nameof(source), "The source reference level produces an unrepresentable RMS pressure.");
        var waveNumber = 2d * Math.PI * frequencyHertz / speedOfSoundMetersPerSecond;
        if (!double.IsFinite(waveNumber))
            throw new ArgumentOutOfRangeException(nameof(frequencyHertz), "The requested frequency produces an unrepresentable wave number.");

        var samples = new List<AcousticPressureFieldSample>((int)sampleCount);
        var extentX = room.Maximum.X - room.Minimum.X;
        var extentY = room.Maximum.Y - room.Minimum.Y;
        var extentZ = room.Maximum.Z - room.Minimum.Z;

        for (var z = 0; z < zSamples; z++)
        for (var y = 0; y < ySamples; y++)
        for (var x = 0; x < xSamples; x++)
        {
            var position = new AcousticPosition3(
                room.Minimum.X + extentX * (x + 1d) / (xSamples + 1d),
                room.Minimum.Y + extentY * (y + 1d) / (ySamples + 1d),
                room.Minimum.Z + extentZ * (z + 1d) / (zSamples + 1d));

            var directDistance = Distance(source.Position, position);
            if (directDistance <= 0d)
                throw new ArgumentException("A grid sample coincides with the source; point-source pressure is undefined there.", nameof(source));

            var directAmplitude = p0Rms * source.ReferenceDistanceMeters /
                                  Math.Max(directDistance, source.ReferenceDistanceMeters);
            var pressure = Complex.FromPolarCoordinates(directAmplitude, -waveNumber * directDistance);
            var listener = new AcousticListener("field-sample", position);
            var reflections = FirstOrderRoomReflections.Observe(source, listener, room, speedOfSoundMetersPerSecond);

            foreach (var reflection in reflections)
            {
                var amplitude = p0Rms * reflection.ReflectionCoefficient * source.ReferenceDistanceMeters /
                                Math.Max(reflection.PathLengthMeters, source.ReferenceDistanceMeters);
                pressure += Complex.FromPolarCoordinates(amplitude, -waveNumber * reflection.PathLengthMeters);
            }

            var magnitude = pressure.Magnitude;
            var level = magnitude == 0d
                ? double.NegativeInfinity
                : 20d * Math.Log10(magnitude / ReferencePressurePascals);

            samples.Add(new AcousticPressureFieldSample(
                position,
                pressure,
                magnitude,
                level,
                1 + reflections.Count));
        }

        return new AcousticPressureField(
            room.Id,
            source.Id,
            frequencyHertz,
            speedOfSoundMetersPerSecond,
            room.Minimum,
            room.Maximum,
            xSamples,
            ySamples,
            zSamples,
            samples.AsReadOnly());
    }

    private static double Distance(AcousticPosition3 a, AcousticPosition3 b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        var dz = a.Z - b.Z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}
