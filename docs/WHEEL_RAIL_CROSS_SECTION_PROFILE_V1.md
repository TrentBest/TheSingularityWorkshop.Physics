# Wheel/Rail Cross-Section Profile — Contract v1

**Status:** validated immutable ordered polylines for wheel and rail cross-sections. This is profile data only, not contact detection or a manufactured wheel/rail standard.

## Coordinate and unit contract

Each `WheelRailProfilePoint` stores:

- lateral coordinate in metres, positive toward the profile's declared positive side;
- vertical coordinate in metres, positive upward.

Coordinates are relative to the profile's own datum. They are not world positions. The owning model is responsible for aligning wheel and rail profile datums and orientations to a common contact frame.

`WheelRailProfileKind` distinguishes a wheel profile from a rail profile. The profile preserves the caller's point order exactly and copies the input sequence into a read-only collection.

## Geometry contract

A profile is an **open, ordered boundary polyline** containing at least two finite points. Adjacent points must be distinct.

Vertical segments and non-monotonic lateral coordinates are allowed deliberately: a profile may contain flange-side walls, shoulders, and return paths. The constructor does not sort, smooth, close, fill, or otherwise reinterpret the supplied geometry. Non-adjacent segment intersections are not currently checked.

## Deliberate limits

The profile does not assert a particular HO, NMRA, UIC, or other manufactured standard. No dimensions are supplied by default. It does not define a filled solid, wheel conicity, rail cant, surface normals, contact patches, contact detection, normal/lateral loads, friction, wear, or derailment.

A later contact solver must explicitly define profile datum alignment, orientation, candidate transforms, tolerances, and contact admissibility, then validate those against independent geometric cases before deriving forces.

## Validation

Tests cover wheel/rail kind preservation, point ordering, input defensive-copy behavior, read-only exposure, vertical segments, non-monotonic profiles, minimum point count, adjacent duplicates, unknown profile kinds, and non-finite coordinates.
