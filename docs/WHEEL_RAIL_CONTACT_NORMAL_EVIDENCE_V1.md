# Wheel/Rail Contact Normal Evidence — Contract v1

**Status:** conservative direction estimate from the v1 open-boundary query. This is not a contact-force or filled-solid contact solver.

## Coordinate convention

The returned vector is expressed in the track-local cross-section plane: X = lateral (track-local Z), Y = vertical (track-local Y), Z = 0. The direction is derived from the exact closest segment pair reported by `WheelRailProfileContactQuery`.

## Outcomes

- **GapDirection:** when the measured minimum distance is nonzero and the relationship is `Separated` or `Touching`, the normalized vector points from the wheel witness point toward the rail witness point. This is directed geometric evidence, not necessarily a force direction.
- **UniqueUnorientedAxis:** at zero gap, when neither witness lies on an interior polyline vertex and the closest segments are parallel within angular tolerance, a canonical perpendicular axis is returned. Its sign is serialization stability only; it is not outward from either component.
- **Ambiguous:** a zero-gap witness at an interior polyline corner/cusp, or nonparallel closest segments, does not justify one normal axis.
- **Unavailable:** intersecting boundaries, or a zero-gap relationship other than `Touching`, do not represent a supported configuration for this estimator.

Profile winding is never used to guess the material-facing side. Reversing a profile's point order therefore cannot reverse the returned unoriented axis.

## Explicit limits

The estimator uses the single closest segment pair reported by the boundary query. It does not yet aggregate multiple equally close segment pairs or construct a contact patch. It does not infer which side contains material, filled-solid penetration, a physical contact normal orientation, contact force, normal load, friction, wheel support, or derailment. Corners, cusps, multiple witnesses, and profile-side conventions need richer geometry before those claims are justified.

## Validation

Tests cover a nonzero gap direction (including a separated pair beyond the contact tolerance), parallel zero-gap end-to-end contact, reversed profile order, endpoint/corner ambiguity, nonparallel ambiguity, and invalid tolerances.
