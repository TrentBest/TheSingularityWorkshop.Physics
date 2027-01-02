# Four-Corner Bogie Suspension Kinematic Sampling V1

## Purpose

`BogieCornerSuspensionKinematicSampler` derives achieved compression and compression velocity for four named suspension corners from explicit sprung-body and unsprung-wheelset rigid-body snapshots. Its output is directly consumable by `BogieCornerSuspensionLoadSet.Evaluate`.

## Input contract

Each `CornerAttachment` supplies:

- One unique corner and one validated `VerticalSuspensionSpringDamper.Definition`.
- The achieved sprung bogie-body snapshot and the achieved wheelset-body snapshot supporting that corner.
- One attachment point in each body's local metres.
- The explicit positive separation between those attachment points at zero compression, measured along the selected suspension axis.

Exactly one attachment is required for each leading-left, leading-right, trailing-left, and trailing-right corner. Both leading corners must reference the same wheelset snapshot; both trailing corners must reference another, distinct wheelset snapshot. Repeated body identities must carry identical snapshots. All four pairs must share one sprung-body identity, logical step, and elapsed time.

The caller supplies one valid `TrackLocalFrame`. Its upward `Normal` is the fixed suspension measurement axis for all four corners.

## Kinematic convention

For each corner, the sampler transforms both body-local attachment points to world coordinates using the achieved body poses. It computes each attachment point's world velocity as:

`v_point = v_linear + omega_world x (p_world - p_body_origin)`

Let `d` be the sprung attachment minus the unsprung attachment, and `n` the track-frame upward normal. The reported sample is:

- `compression = uncompressedSeparation - dot(d, n)`
- `compressionVelocity = -dot(v_sprungPoint - v_unsprungPoint, n)`

Therefore positive compression means the sprung attachment is approaching the unsprung attachment along the upward track normal; positive compression velocity means compression is increasing. Tangential separation is deliberately excluded.

The sampler returns four samples in deterministic enum order, along with the common logical step, elapsed time, and track frame. Pass `CornerSamples` to `BogieCornerSuspensionLoadSet.Evaluate` to evaluate the configured spring/damper forces.

## Scope and limitations

This is a kinematic measurement adapter, not a force or motion solver. It does not infer the zero-compression separation, discover attachment points, validate body-to-geometry ownership, or estimate suspension axes from body orientation. The selected axis is the supplied track-frame normal and remains fixed for the sample; inclined, articulated, or body-rotating suspension axes require a different explicit contract.

The sampler does not detect wheel/rail contact, calculate normal loads, solve pitch/roll, couple left/right elements, model anti-roll bars, integrate sprung or unsprung bodies, enforce travel hard stops, or decide derailment. Compression may be outside the spring definition's travel; the downstream spring/damper evaluator applies its declared clamp and reports the travel-limit state.

The caller remains responsible for ensuring that body snapshots and attachment geometry describe the same achieved simulation instant and physical assembly. A successful sample is not evidence of dynamic equilibrium or a stable coupled suspension simulation.


## Stateless kinematics-to-load pipeline

`BogieCornerSuspensionPipeline.Evaluate` composes the sampler and load-set
evaluator for one achieved logical instant. Its result carries the common step,
elapsed time, track frame, complete kinematic sample, and four-corner force
accounting. It preserves the sampler's deterministic corner ordering and the
load set's per-corner, axle, side, and total support results.

This is a convenience/orchestration boundary only. It does not advance body
state, re-sample geometry after force evaluation, iterate a suspension/contact
feedback loop, calculate wheel/rail loads, or establish dynamic equilibrium.
Callers remain responsible for timestep sequencing and for supplying achieved
snapshots and attachment geometry from the same physical assembly.


## Explicit suspension-to-vertical-state dynamics composition
`BogieCornerSuspensionDynamicsPipeline` composes the existing stateless
four-corner suspension pipeline, `BogieVerticalForceBalance`, and
`BogieVerticalStateStepper` in one explicit call. It samples compression from
the supplied achieved body snapshots, evaluates spring/damper support, applies
the caller's sprung mass/gravity/external-force inputs, and advances the shared
sprung body exactly once through the existing rigid-body integrator.

This is a one-pass explicit handoff, not an implicit or iterated coupled solve.
It does not advance either unsprung wheelset, re-sample suspension after the
sprung-body step, solve pitch/roll, apply wheel/rail contact, or update
articulation constraints. The returned suspension and force evidence describe
the input instant; the returned body state is the next instant. Callers remain
responsible for sequencing the next wheelset states and rebuilding the next
synchronized sample. No claim of full bogie or wheel/rail dynamics is implied.
