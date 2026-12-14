# Static AABB top-face support observation

## Purpose

Bundle 5207 adds a deliberately narrow support-surface observation for the same visitor and obstacle vocabulary used by swept-AABB collision. It answers a geometric question—whether the visitor's horizontal footprint overlaps a nearby static AABB top face—without deciding that the actor is dynamically grounded or moving the actor.

## Contract

Inputs are one visitor AABB, uniquely identified static AABB obstacles, and a caller-supplied maximum vertical separation in metres. World Y is vertical; X/Z define the support footprint.

A candidate support surface must:
- have positive-area overlap with the visitor's X/Z footprint (edge-only contact is insufficient);
- have its maximum-Y face at or below the visitor's minimum-Y face;
- have a nonnegative vertical gap no greater than the supplied maximum separation.

The observation returns only the nearest candidate height. Candidate heights within the implementation's fixed 1e-9 m tie tolerance are treated as the same nearest plane and returned in stable ordinal ID order. Surfaces farther below that tie band are not included when a nearer support plane exists. This is a geometric grouping tolerance, not a contact or static-equilibrium tolerance. Positive-volume overlap with any supplied obstacle makes the observation explicitly unsupported rather than allowing a nearby top face to conceal the overlap.

The result reports Supported, UnsupportedNoSupport, or UnsupportedInitialOverlap, the candidate obstacle IDs, the vertical gap, and the caller's maximum separation. It does not snap, move, or mutate the visitor.

## What this does not establish

This is not a complete grounding or character-controller solution. It does not establish centre-of-mass stability, minimum support-area ratio, friction, vertical velocity, gravity response, persistent grounded state, jump eligibility, contact duration, moving-platform behavior, world revision, logical time, or actor-state commit. It does not resolve stairs, ramps, capsules, rotated shapes, or arbitrary meshes. A host must combine this observation with its own motion/time/world-revision policy and must not equate geometric proximity with a full physical grounding state.

## Validation

Focused tests cover exact floor contact, a caller-bounded positive gap, a gap outside tolerance, footprint edge-only contact, adjacent coplanar surfaces, nearest-height selection, the 1e-9 m near-equal-height tie boundary, initial overlap, invalid tolerance, and duplicate identities. MicroBundle 5207 exposes the same core observation through the typed provider physics.support.swept-aabb-top-face.v1.

The Pages exhibits remain committed reference-fixture views. This capability is not presented as a live browser-side Physics runtime.