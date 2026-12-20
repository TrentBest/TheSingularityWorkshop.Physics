# Acoustic propagation contract v1 integration

Physics consumes the host-neutral receiver-layout shape of SingularitySFX's
`AcousticPropagationRequest` contract v1 without referencing the SFX project or package.

## Ownership boundary

- SFX owns request construction, venue and microphone-rig metadata, the versioned DTO,
  and applying any returned channel data to a recording workflow.
- Physics owns room geometry resolution, coordinate-frame compatibility checks, and
  source-to-receiver propagation.
- The host supplies an `IAcousticRoomResolver` implementation. It must resolve the exact
  venue ID and pinned version to Physics-owned `AcousticRoomBinding` geometry.
- Physics does not infer a room from a venue display name, silently assume a world frame,
  or manufacture a default room.

## Mapping

For each v1 receiver, the adapter maps:

| SFX request field | Physics input/output |
| --- | --- |
| `SourceId` | `AcousticSource.Id` |
| `SourcePosition` | `AcousticSource.Position` |
| `SourceReferenceLevelDbSpl` | `AcousticSource.ReferenceLevelDbSpl` |
| `SourceReferenceDistanceMeters` | `AcousticSource.ReferenceDistanceMeters` |
| `VenueId`, `VenueVersion` | Exact room resolver key and response identity |
| `CoordinateFrame` | Exact match against resolved room frame metadata |
| `SpeedOfSoundMetersPerSecond` | `FirstOrderRoomImpulseResponse.Create` |
| `MicrophoneId`, position` | `AcousticListener.Id` and position |
| `ChannelIndex` | Preserved on each `AcousticPropagationChannelResponse` |
| `Forward` | Preserved as metadata; not yet used by the omnidirectional model |

The result contains one existing sparse `AcousticImpulseResponse` per receiver.
It preserves source, listener, and room IDs plus each direct/reflected tap's path ID,
path length, propagation delay, and pressure gain. Results are ordered by channel index.

## Solver and geometry provenance

A successful `AcousticPropagationResult` also exposes:

- `SolverId`: stable identity of the Physics first-order room-response implementation.
- `SolverRevision`: explicit algorithm revision, incremented when the response semantics change.
- `RoomGeometryRevision`: the immutable geometry revision supplied by the resolver in
  `AcousticRoomBinding.GeometryRevision`.

The resolver must pin `GeometryRevision` to the actual room geometry artifact it returns;
it must not use a mutable display label or invent a revision. Failed results carry no
room geometry revision. The solver revision identifies algorithm semantics, not the
Git commit that happened to build the binary; deployment/build provenance can be recorded
separately by the host.

These values let a host map Physics-owned metadata into SFX's
`AcousticPropagationEvidence` without adding a project dependency in either direction.
The evidence digest fingerprints the supplied request and sparse taps; it does not
authenticate the solver or establish physical accuracy.


## Explicitly unsupported

The adapter returns a failed result with a typed reason and no partial channel list when:

- the contract version is not v1;
- coordinate units or axis/handedness declarations are unsupported;
- no room is registered for the pinned venue revision; or
- the resolved room's venue revision or coordinate frame does not exactly match.

Source/listener placements outside the room and coincident source/listener positions
also return explicit failure results. Invalid receiver identities, duplicate microphone
IDs/channels, invalid reference conditions, and invalid sound speed are programmer/input
errors and throw argument exceptions.

The current room model is an axis-aligned box in the exact declared coordinate frame.
No implicit axis conversion or handedness conversion is performed. Microphone forward
vectors are carried through for a future directional model but do not affect current
propagation.

## Scope

This integration returns propagation metadata, not PCM audio. It does not convolve,
mix down, synthesize a waveform, apply microphone polar patterns, or implement a full
room solver. The existing Physics model remains sparse direct-plus-first-order specular
reflection with frequency-independent pressure gains; it omits diffuse/repeated
reflections, diffraction, transmission, air absorption, frequency-dependent materials,
phase interference, and reverberant decay. Venue fidelity labels remain provenance
metadata, not a claim that Physics has measured or calibrated the venue.
