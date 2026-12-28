# Wheel/Rail Contact Normal Evidence — Contract v1

**Status:** conservative direction estimate from the v1 open-boundary query. This is not a contact-force or filled-solid contact solver.

## Coordinate convention

The returned vector is expressed in the track-local cross-section plane: X = lateral (track-local Z), Y = vertical (track-local Y), Z = 0. Direction evidence is derived from every equally closest segment/witness pair retained by `WheelRailProfileContactQuery`.

## Outcomes

- **GapDirection:** when the measured minimum distance is nonzero and the relationship is `Separated` or `Touching`, all equally closest witness pairs must support the same directed wheel-to-rail vector. Conflicting gap directions are **Ambiguous**. A supported vector points from the wheel witness toward the rail witness; it is geometric evidence, not necessarily a force direction.
- **UniqueUnorientedAxis:** at zero gap, every equally closest pair must avoid interior polyline vertices, have parallel closest segments, and support the same unoriented normal axis. Its canonical sign is serialization stability only; it is not outward from either component.
- **Ambiguous:** corner/cusp witnesses, nonparallel closest segments, or equally closest pairs with incompatible directions/axes do not justify one normal.
- **Unavailable:** intersecting boundaries, or a zero-gap relationship other than `Touching`, do not represent a supported configuration for this estimator.

Profile winding is never used to guess the material-facing side. Reversing a profile's point order therefore cannot reverse the returned unoriented axis.

## Explicit limits

The query now preserves all distinct equally closest witness pairs within its documented numerical tie threshold, and the normal estimator evaluates that complete set. This avoids treating an arbitrary first segment pair as a unique contact at symmetric or multi-feature geometry. The placement transform fails explicitly if finite profile/placement inputs overflow into non-finite track-local coordinates. The point-to-segment projection also fails explicitly when a placed segment's squared length is zero or non-finite in the query's current double-precision arithmetic; it does not continue with a NaN or infinite projection parameter. These are representability guards, not arbitrary-precision geometry or scale-independent robust predicates. The query still does not construct a contact patch or infer which side contains material, filled-solid penetration, a physical material-facing normal orientation, contact force, normal load, friction, wheel support, or derailment. Those require explicit material-side geometry and a separately validated mechanics model.

## Validation

Tests cover a nonzero separated gap direction, conflicting equally closest gap directions, parallel zero-gap end-to-end contact, reversed profile order, endpoint/corner ambiguity, nonparallel ambiguity, and invalid tolerances.
