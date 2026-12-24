# Wheel/Rail Profile Boundary Query — Contract v1

**Status:** minimum-distance and 2D boundary-intersection classification for placed open polylines. This is not a filled-solid contact solver.

## Inputs and coordinate plane

The query accepts one wheel profile and one rail profile, each with an explicit WheelRailProfilePlacement, plus a finite nonnegative tolerance in metres. Both profiles are transformed into the same track-local cross-section plane: lateral = track-local Z and vertical = track-local Y. Their longitudinal datum offsets do not affect this 2D query.

Profile kind is checked so callers cannot accidentally reverse the wheel and rail arguments.

## Result

The result reports:

- Separated: minimum boundary distance is greater than tolerance.
- Touching: a boundary endpoint meets another segment, or minimum boundary distance is within tolerance.
- Intersecting: two segments properly cross or share a collinear interval longer than tolerance.
- Minimum boundary distance in metres, closest/witness points in track-local lateral/vertical coordinates, and the source segment indices.

A zero-distance endpoint/T-junction is touching; a proper crossing or nontrivial collinear overlap is intersecting. A tolerance-near pair is touching, not intersecting.

## Geometry and limits

The query examines every pair of polyline segments. For nonintersecting pairs it evaluates endpoint-to-segment candidates to obtain the minimum Euclidean distance. It preserves the caller's profile segment order and reports the original segment indices.

Profiles are open boundary polylines, not filled regions. Intersecting means the represented boundary segments cross or overlap; it does not establish material penetration or solid overlap. The result does not infer a contact normal, contact patch, wheel support, normal load, lateral load, friction, wear, or derailment. Those require a separate validated model.

The tolerance is a geometric classification threshold, not a substitute for manufacturing tolerances, solver convergence criteria, or a physical contact compliance model.

## Validation coverage

Tests cover separated parallel profiles and gap reporting, tolerance-based touching, proper crossings, shared endpoints, collinear overlap, explicit placements, argument profile kinds, and invalid tolerances.
