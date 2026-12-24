# Wheel/Rail Profile Placement — Contract v1

**Status:** rigid profile-to-track placement with finite offsets and a right-handed roll convention. This is a coordinate transform, not contact detection.

## Coordinate convention

The profile's own coordinates are lateral (positive toward the profile's declared positive side) and vertical (positive upward).

The sampled track frame uses X = tangent/longitudinal, Y = normal/up, and Z = binormal/lateral. A placement supplies longitudinal, lateral, and vertical datum offsets in metres plus a roll angle in radians.

The profile is placed in the track-local Y-Z cross-section plane at its longitudinal datum. Positive roll follows the right-hand rule about +X. A positive quarter-turn maps the profile's positive vertical axis toward positive track-local Z.

For profile point (lateral, vertical) and roll angle θ:

- vertical' = vertical cos(θ) − lateral sin(θ)
- lateral' = vertical sin(θ) + lateral cos(θ)

The placement offsets are then added to those rotated coordinates. The world transform applies the supplied TrackLocalFrame after the profile placement.

## API behavior

WheelRailProfilePlacement validates all offsets and the roll angle as finite. It transforms one point or an entire profile to track-local or world coordinates. Batch transforms preserve source point order and return read-only collections.

## Deliberate limits

The transform is rigid and uses one constant pose for the whole profile. It does not infer wheelset pose, suspension travel, track cant, curvature, bogie roll, or wheel/rail datum alignment. Callers must supply the intended placement explicitly.

No segment intersection, gap, penetration, surface normal, contact patch, normal load, lateral load, friction, or derailment calculation is performed. The next geometric-contact layer must define admissible profile pairs, tolerances, and independent separated/touching/intersecting cases before force calculations are considered.

## Validation

Tests cover translation offsets, the positive right-handed roll convention, track-frame world transformation, order preservation, non-finite input rejection, and null input handling.
