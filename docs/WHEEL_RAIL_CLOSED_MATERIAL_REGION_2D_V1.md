# Wheel/Rail Closed Material Region — Contract v1

## Purpose

WheelRailClosedMaterialRegion2D is the explicit material-side geometry layer that the open-profile contact query intentionally does not provide. It represents one simple closed polygon in a wheel/rail cross-section plane and requires a caller-supplied interior witness strictly inside the boundary.

The open WheelRailCrossSectionProfile remains an open boundary polyline. It is not implicitly converted into a solid, and this type does not change the existing closest-boundary query's semantics.

## Contract

- At least three distinct vertices are supplied in boundary order; the first vertex is not repeated at the end.
- The boundary must be simple. Crossings, non-adjacent touches, repeated vertices, zero-length edges, and degenerate boundaries are rejected.
- The signed area must be finite and representable as a nonzero double.
- The interior witness must classify strictly as Inside; a boundary or outside witness is rejected.
- Point classification is Inside, Boundary, or Outside, using the existing exact represented-coordinate polygon predicates. No proximity tolerance is implied.
- GetOutwardUnitNormal(edgeIndex) returns a unit perpendicular pointing away from the validated interior. Winding determines the perpendicular sign only after the witness has established the material side. Reversing vertex order with the same witness preserves the outward direction for corresponding physical edges.
- Coordinates are profile-local lateral/vertical metres.

## Limits

This is geometry evidence only. It does not calculate wheel/rail contact patches, solid penetration response, normal load, contact force, friction, adhesion, suspension, lateral flange force, wheel support, or derailment. Those remain separate mechanics work requiring validated contact and dynamics contracts.
