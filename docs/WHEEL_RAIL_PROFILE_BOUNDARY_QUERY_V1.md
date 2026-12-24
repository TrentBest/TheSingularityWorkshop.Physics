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
- Minimum boundary distance in metres, primary closest/witness points, and the source segment indices.
- `EquallyClosestPairs`: all distinct witness-point/segment pairs tied with the minimum distance within a fixed numerical tie threshold of 1e-12 metres. This numerical threshold is separate from the caller's contact-classification tolerance.

A zero-distance endpoint/T-junction is touching; a proper crossing or nontrivial collinear overlap is intersecting. A tolerance-near pair is touching, not intersecting.

## Geometry and limits

The query examines every pair of polyline segments. For nonintersecting pairs it evaluates endpoint-to-segment candidates to obtain the minimum Euclidean distance. It preserves caller profile segment order and reports original segment indices. Distinct equally closest witnesses are retained instead of selecting whichever segment pair happened to be visited first.

Profiles are open boundary polylines, not filled regions. Intersecting means the represented boundary segments cross or overlap; it does not establish material penetration or solid overlap. The result does not infer a contact normal, contact patch, wheel support, normal load, lateral load, friction, wear, or derailment. Those require a separate validated model.

The caller tolerance is a geometric contact-classification threshold, not a substitute for manufacturing tolerances, solver convergence criteria, or a physical contact compliance model. The fixed numerical tie threshold only groups floating-point witness distances that are effectively equal; it does not change the Separated/Touching classification.

## Validation coverage

Tests cover separated parallel profiles and gap reporting, multiple equally closest witnesses on different segments, tolerance-based touching, a diagonal near-miss, proper crossings, shared endpoints, collinear overlap, explicit placements, argument profile kinds, and invalid tolerances.
