namespace TheSingularityWorkshop.Physics.Acoustics;

/// <summary>Receiver placement supplied by a host-neutral acoustic propagation contract.</summary>
/// <remarks>The forward vector is preserved as metadata; the current Physics model is omnidirectional.</remarks>
/// <param name="MicrophoneId">Stable microphone identity.</param>
/// <param name="Position">Receiver position in the declared metre-based frame.</param>
/// <param name="Forward">Microphone forward vector, retained as metadata.</param>
/// <param name="ChannelIndex">Unique non-negative output channel.</param>
public readonly record struct AcousticPropagationReceiverInput(
    string MicrophoneId,
    AcousticPosition3 Position,
    AcousticPosition3 Forward,
    int ChannelIndex);

/// <summary>Resolves one pinned venue revision to Physics-owned room geometry.</summary>
/// <remarks>
/// The resolver belongs to the integrating host. Physics does not reference the SFX project,
/// infer geometry from a venue name, or silently substitute a default room.
/// </remarks>
public interface IAcousticRoomResolver
{
    /// <summary>Resolve the exact pinned venue revision, or return null when its geometry is unavailable.</summary>
    AcousticRoomBinding? Resolve(string venueId, int venueVersion);
}

/// <summary>Physics-owned room geometry and the exact coordinate frame in which it is authored.</summary>
public sealed class AcousticRoomBinding
{
    /// <summary>Create a pinned venue-to-room binding with explicit coordinate conventions.</summary>
    public AcousticRoomBinding(
        string venueId,
        int venueVersion,
        string coordinateFrameId,
        string geometryRevision,
        string lengthUnit,
        string upAxis,
        string handedness,
        AcousticRoomBox room)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(venueId);
        ArgumentException.ThrowIfNullOrWhiteSpace(coordinateFrameId);
        ArgumentException.ThrowIfNullOrWhiteSpace(geometryRevision);
        ArgumentNullException.ThrowIfNull(room);
        if (venueVersion < 1) throw new ArgumentOutOfRangeException(nameof(venueVersion));
        if (lengthUnit is not ("metre")) throw new ArgumentException("Room geometry must use metres.", nameof(lengthUnit));
        if (upAxis is not ("+Y" or "+Z")) throw new ArgumentException("Up axis must be +Y or +Z.", nameof(upAxis));
        if (handedness is not ("right" or "left")) throw new ArgumentException("Handedness must be right or left.", nameof(handedness));

        VenueId = venueId;
        VenueVersion = venueVersion;
        CoordinateFrameId = coordinateFrameId;
        GeometryRevision = geometryRevision;
        LengthUnit = lengthUnit;
        UpAxis = upAxis;
        Handedness = handedness;
        Room = room;
    }

    /// <summary>Pinned venue identity.</summary>
    public string VenueId { get; }
    /// <summary>Pinned venue revision.</summary>
    public int VenueVersion { get; }
    /// <summary>Coordinate-frame identity used to author the room bounds.</summary>
    public string CoordinateFrameId { get; }
    /// <summary>Caller-pinned immutable revision of the resolved room geometry.</summary>
    public string GeometryRevision { get; }
    /// <summary>Room geometry length unit; currently metre.</summary>
    public string LengthUnit { get; }
    /// <summary>Declared positive up axis.</summary>
    public string UpAxis { get; }
    /// <summary>Declared coordinate-frame handedness.</summary>
    public string Handedness { get; }
    /// <summary>Resolved Physics-owned room geometry.</summary>
    public AcousticRoomBox Room { get; }
}

/// <summary>Why a v1 propagation request could not be evaluated.</summary>
public enum AcousticPropagationFailure
{
    /// <summary>No failure; propagation completed.</summary>
    None,
    /// <summary>The requested contract version is not supported.</summary>
    UnsupportedContractVersion,
    /// <summary>The request coordinate convention is unsupported.</summary>
    UnsupportedCoordinateFrame,
    /// <summary>No room geometry exists for the pinned venue revision.</summary>
    RoomGeometryUnavailable,
    /// <summary>The resolved room does not match the requested venue revision or frame.</summary>
    RoomGeometryFrameMismatch,
    /// <summary>A receiver lies outside the resolved room bounds.</summary>
    ReceiverOutsideRoom,
    /// <summary>The source lies outside the resolved room bounds.</summary>
    SourceOutsideRoom,
    /// <summary>A receiver occupies the same point as the source.</summary>
    CoincidentSourceAndReceiver
}

/// <summary>One channel-preserving response for a microphone receiver.</summary>
/// <param name="MicrophoneId">Stable receiver identity.</param>
/// <param name="ChannelIndex">Original output channel identity.</param>
/// <param name="Forward">Original forward vector, preserved but not applied.</param>
/// <param name="Response">Sparse Physics impulse response for this receiver.</param>
public sealed record AcousticPropagationChannelResponse(
    string MicrophoneId,
    int ChannelIndex,
    AcousticPosition3 Forward,
    AcousticImpulseResponse Response);

/// <summary>Explicit result of evaluating one host-neutral acoustic propagation request.</summary>
public sealed class AcousticPropagationResult
{
    internal AcousticPropagationResult(
        bool succeeded,
        AcousticPropagationFailure failure,
        string? message,
        string sourceId,
        string venueId,
        int venueVersion,
        string microphoneRigId,
        IReadOnlyList<AcousticPropagationChannelResponse> channels,
        string? roomGeometryRevision)
    {
        Succeeded = succeeded;
        Failure = failure;
        Message = message;
        SourceId = sourceId;
        VenueId = venueId;
        VenueVersion = venueVersion;
        MicrophoneRigId = microphoneRigId;
        Channels = channels;
        RoomGeometryRevision = roomGeometryRevision;
        SolverId = AcousticPropagationContractV1.SolverId;
        SolverRevision = AcousticPropagationContractV1.SolverRevision;
    }

    /// <summary>Whether all requested receivers were evaluated successfully.</summary>
    public bool Succeeded { get; }
    /// <summary>Typed failure reason, or None on success.</summary>
    public AcousticPropagationFailure Failure { get; }
    /// <summary>Human-readable failure detail, or null on success.</summary>
    public string? Message { get; }
    /// <summary>Source identity from the request.</summary>
    public string SourceId { get; }
    /// <summary>Pinned venue identity from the request.</summary>
    public string VenueId { get; }
    /// <summary>Pinned venue revision from the request.</summary>
    public int VenueVersion { get; }
    /// <summary>Microphone rig identity from the request.</summary>
    public string MicrophoneRigId { get; }
    /// <summary>Successful per-channel responses in ascending channel order; empty on failure.</summary>
    public IReadOnlyList<AcousticPropagationChannelResponse> Channels { get; }
    /// <summary>Solver identity for the implementation that produced this result.</summary>
    public string SolverId { get; }
    /// <summary>Version of the Physics first-order room-response algorithm.</summary>
    public string SolverRevision { get; }
    /// <summary>Pinned room geometry revision, present only when resolution succeeded.</summary>
    public string? RoomGeometryRevision { get; }
}

/// <summary>
/// Consumes the shape of SingularitySFX acoustic propagation contract v1 without taking
/// a project or package dependency on SFX. It adapts each receiver to the existing
/// Physics source/listener/room model and returns sparse first-order impulse responses.
/// </summary>
/// <remarks>
/// Only metre-based coordinates in a pinned, resolver-supplied room frame are accepted.
/// Up-axis and handedness are checked for exact room-frame agreement; coordinates are
/// not silently transformed. Microphone forward vectors are retained but not applied.
/// This does not convolve PCM, mix channels, or claim measured venue fidelity.
/// </remarks>
public static class AcousticPropagationContractV1
{
    /// <summary>Stable identity of the solver used by this adapter.</summary>
    public const string SolverId = "TheSingularityWorkshop.Physics.FirstOrderRoomImpulseResponse";

    /// <summary>Revision of the sparse direct-plus-first-order-reflection algorithm.</summary>
    public const string SolverRevision = "1";

    /// <summary>Contract version implemented by this adapter.</summary>
    public const int ContractVersion = 1;

    /// <summary>Evaluate a v1 request using an explicitly resolved venue room.</summary>
    public static AcousticPropagationResult Calculate(
        int contractVersion,
        string sourceId,
        AcousticPosition3 sourcePosition,
        double sourceReferenceLevelDbSpl,
        double sourceReferenceDistanceMeters,
        string venueId,
        int venueVersion,
        string coordinateFrameId,
        string lengthUnit,
        string upAxis,
        string handedness,
        string microphoneRigId,
        IEnumerable<AcousticPropagationReceiverInput> receivers,
        double speedOfSoundMetersPerSecond,
        IAcousticRoomResolver roomResolver)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(venueId);
        ArgumentException.ThrowIfNullOrWhiteSpace(coordinateFrameId);
        ArgumentException.ThrowIfNullOrWhiteSpace(microphoneRigId);
        ArgumentNullException.ThrowIfNull(receivers);
        ArgumentNullException.ThrowIfNull(roomResolver);
        if (!double.IsFinite(sourceReferenceLevelDbSpl)) throw new ArgumentOutOfRangeException(nameof(sourceReferenceLevelDbSpl));
        if (!double.IsFinite(sourceReferenceDistanceMeters) || sourceReferenceDistanceMeters <= 0d)
            throw new ArgumentOutOfRangeException(nameof(sourceReferenceDistanceMeters));
        if (venueVersion < 1) throw new ArgumentOutOfRangeException(nameof(venueVersion));
        if (!double.IsFinite(speedOfSoundMetersPerSecond) || speedOfSoundMetersPerSecond <= 0d)
            throw new ArgumentOutOfRangeException(nameof(speedOfSoundMetersPerSecond));

        var receiverSnapshot = receivers.ToArray();
        if (receiverSnapshot.Length == 0)
            throw new ArgumentException("At least one receiver is required.", nameof(receivers));
        if (receiverSnapshot.Any(receiver =>
                string.IsNullOrWhiteSpace(receiver.MicrophoneId) ||
                receiver.ChannelIndex < 0 ||
                (!IsFinite(receiver.Forward) || IsZero(receiver.Forward))))
            throw new ArgumentException("Receivers require an ID, non-negative channel, and non-zero finite forward vector.", nameof(receivers));
        if (receiverSnapshot.Select(receiver => receiver.MicrophoneId).Distinct(StringComparer.Ordinal).Count() != receiverSnapshot.Length)
            throw new ArgumentException("Receiver microphone IDs must be unique.", nameof(receivers));
        if (receiverSnapshot.Select(receiver => receiver.ChannelIndex).Distinct().Count() != receiverSnapshot.Length)
            throw new ArgumentException("Receiver channel indices must be unique.", nameof(receivers));

        if (contractVersion != ContractVersion)
            return Failure(AcousticPropagationFailure.UnsupportedContractVersion,
                $"Contract version {contractVersion} is not supported; expected v{ContractVersion}.");

        if (lengthUnit != "metre" || upAxis is not ("+Y" or "+Z") || handedness is not ("right" or "left"))
            return Failure(AcousticPropagationFailure.UnsupportedCoordinateFrame,
                "The request must declare metre units, +Y or +Z up, and right- or left-handed coordinates.");

        var binding = roomResolver.Resolve(venueId, venueVersion);
        if (binding is null)
            return Failure(AcousticPropagationFailure.RoomGeometryUnavailable,
                $"No Physics room geometry is registered for venue '{venueId}' version {venueVersion}.");

        if (!string.Equals(binding.VenueId, venueId, StringComparison.Ordinal) ||
            binding.VenueVersion != venueVersion ||
            !string.Equals(binding.CoordinateFrameId, coordinateFrameId, StringComparison.Ordinal) ||
            !string.Equals(binding.LengthUnit, lengthUnit, StringComparison.Ordinal) ||
            !string.Equals(binding.UpAxis, upAxis, StringComparison.Ordinal) ||
            !string.Equals(binding.Handedness, handedness, StringComparison.Ordinal))
            return Failure(AcousticPropagationFailure.RoomGeometryFrameMismatch,
                "Resolved room geometry does not match the request's pinned venue revision and coordinate frame.");

        // Validate placement independently before invoking the solver. The solver checks
        // source first, so catching its generic range exception and inspecting only a receiver
        // can mislabel a request when both endpoints are outside the room.
        if (!binding.Room.ContainsInterior(sourcePosition))
            return Failure(AcousticPropagationFailure.SourceOutsideRoom,
                "The source must be strictly inside the resolved room bounds.");

        foreach (var receiver in receiverSnapshot)
        {
            if (!binding.Room.ContainsInterior(receiver.Position))
                return Failure(AcousticPropagationFailure.ReceiverOutsideRoom,
                    $"Receiver '{receiver.MicrophoneId}' must be strictly inside the resolved room bounds.");
        }

        var source = new AcousticSource(sourceId, sourcePosition, sourceReferenceLevelDbSpl, sourceReferenceDistanceMeters);
        var channels = new List<AcousticPropagationChannelResponse>(receiverSnapshot.Length);
        foreach (var receiver in receiverSnapshot.OrderBy(item => item.ChannelIndex))
        {
            var listener = new AcousticListener(receiver.MicrophoneId, receiver.Position);
            try
            {
                var response = FirstOrderRoomImpulseResponse.Create(
                    source, listener, binding.Room, speedOfSoundMetersPerSecond);
                channels.Add(new AcousticPropagationChannelResponse(
                    receiver.MicrophoneId, receiver.ChannelIndex, receiver.Forward, response));
            }
            catch (ArgumentException exception) when (exception.ParamName == "listener")
            {
                return Failure(AcousticPropagationFailure.CoincidentSourceAndReceiver, exception.Message);
            }
        }

        return new AcousticPropagationResult(
            true, AcousticPropagationFailure.None, null, sourceId, venueId, venueVersion,
            microphoneRigId, Array.AsReadOnly(channels.ToArray()), binding.GeometryRevision);

        AcousticPropagationResult Failure(AcousticPropagationFailure failure, string message) =>
            new(false, failure, message, sourceId, venueId, venueVersion, microphoneRigId,
                Array.Empty<AcousticPropagationChannelResponse>(), null);
    }

    private static bool IsFinite(AcousticPosition3 vector) =>
        double.IsFinite(vector.X) && double.IsFinite(vector.Y) && double.IsFinite(vector.Z);

    private static bool IsZero(AcousticPosition3 vector) =>
        vector.X == 0d && vector.Y == 0d && vector.Z == 0d;
}
