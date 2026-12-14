# Swept-AABB stop-at-impact movement response

## Purpose

The SweptAabbMovementResponse core primitive composes the tested continuous swept-AABB query with the smallest useful movement policy: stop at the first unambiguous impact plane. It is a separate response model; bundle 5204 remains query-only.

## Contract

Inputs are one visitor AABB in world-frame metres, a requested linear displacement in metres, and caller-supplied uniquely identified static AABB obstacles. The model returns immutable requested displacement, achieved displacement, a status, and the underlying SweptAabbQueryResult.

| Outcome | Achieved displacement | Meaning |
|---|---:|---|
| Completed | Requested displacement | The swept query found no obstacle. |
| StoppedAtImpact | Requested displacement × earliest TOI | Exactly one obstacle impact has one unambiguous entry normal; stop at first contact. |
| UnsupportedInitialOverlap | Zero | The visitor begins with positive-volume overlap; no depenetration is attempted. |
| UnsupportedAmbiguousImpact | Zero | Multiple earliest obstacle impacts or an ambiguous corner normal prevent a unique response. |

The implementation never substitutes a guessed normal or depenetration vector. A zero-time impact while moving inward from a touching face therefore achieves zero displacement. Motion parallel to an already-touching face is clear (it does not enter the obstacle); motion away from the face is also clear. A clear path preserves the exact requested vector.

## Physical and temporal assumptions

- Visitor and obstacles are axis-aligned boxes.
- Obstacles are static over one caller-defined linear translation interval.
- Bounds and displacements are world-frame metres.
- The obstacle collection is the caller's consistent snapshot for the duration of the call.
- This pure response owns no world revision, logical time, scheduler, or actor state. The host binds the result to its own revision/time contract and commits achieved state deliberately.

## Explicit exclusions

This is not a general character controller. It does not slide along a wall, resolve two planes, depenetrate, classify grounding/support, step over obstacles, model ramps/slopes/stairs, support capsules or meshes, or handle dynamic/deforming geometry. It does not apply forces, friction, impulses, or rigid-body integration. An unsupported result must not be treated as successful movement.

## Validation

Core tests cover clear transit, single-plane impact truncation, inward motion from face touch, initial overlap, ambiguous corner entry, and simultaneous obstacle constraints. A separate MicroBundle test verifies bundle identity and typed-provider delegation. The Pages exhibit remains fixture replay until a supported host bridge executes the .NET provider.

## Composition boundary

- Physics owns the geometry query and bounded response.
- The host owns input sampling, world snapshot/revision, logical interval, and actor-state commit.
- Renderer and Visualize consume achieved state and evidence; they do not choose collision policy.
- StoryBuilder owns authored scene and narrative; describe this as a first stop-at-impact movement slice, not a finished character controller.

The next movement increments require independent policies and tests for safe tangential sliding, corners/multiple contacts, support/grounding, narrow gaps, and step/ramp semantics. Those capabilities are not implied here.
