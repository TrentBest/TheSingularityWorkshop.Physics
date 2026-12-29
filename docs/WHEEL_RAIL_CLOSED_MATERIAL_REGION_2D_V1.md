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

## Track-local placement and relationship query

- `WheelRailProfilePlacement.ToTrackLocalCrossSection(region)` applies the same rigid roll and lateral/vertical datum offsets used for open profile placement.
- The transformed 2D axes are X=track-local lateral (the track-local Z/binormal axis) and Y=track-local vertical (the track-local Y/normal axis).
- `WheelRailPlacedMaterialRegion2D` retains the longitudinal datum separately. The relationship query compares only regions whose longitudinal offsets are exactly equal; different stations return `DifferentLongitudinalStation` rather than pretending a 2D cross-section establishes a 3D relationship.
- `WheelRailMaterialRegionRelationshipQuery.Classify` distinguishes `Separated`, `BoundaryTouching`, and `InteriorOverlap`. It uses exact represented-coordinate segment intersection and polygon point-location predicates, including containment and coincident-boundary cases.
- No tolerance is applied. A caller must not interpret exact geometric classification as measurement certainty or a physical contact threshold.

The relationship query is still cross-sectional geometry evidence only. It does not establish longitudinal extent, 3D solid intersection, a contact patch, a contact normal between bodies, penetration response, force, load, friction, support, or derailment.

## Explicit material-side contact-normal candidate

- `WheelRailMaterialContactNormalQuery.Evaluate` accepts a caller-selected wheel edge, rail edge, and shared cross-section point.
- The regions must be exactly at the same longitudinal station and must classify as `BoundaryTouching`.
- The supplied point must lie exactly on both selected edges. No geometric distance tolerance is silently introduced.
- The selected outward normals must oppose one another within an explicit angular tolerance. Only then is the wheel's outward normal returned as the oriented wheel-to-rail direction.
- Corner features with non-opposing selected normals are rejected. The caller must select a physically justified feature pair; this query does not smooth corners or choose among competing contact features.
- Both selected edge indices are validated before relationship classification, so invalid caller input is reported consistently even when the regions are separated or at different stations.
- Selected-edge membership uses the shared exact-sign orientation predicate plus closed coordinate bounds; it does not use a raw floating-point cross-product equality.

This is a validated normal candidate for one explicitly selected feature pair, not a contact manifold or a force law. It does not calculate contact patch area, penetration depth, normal load, suspension response, friction, adhesion, or derailment.

## Convex-only cross-section penetration-depth candidate

`WheelRailCrossSectionPenetrationDepthQuery.Evaluate(wheel, rail)` adds a separate, deliberately narrow SAT query:

- It first honors the exact longitudinal-station and topological relationship contracts. Different stations, separated regions, and boundary-only touching are reported distinctly; touching never becomes positive penetration.
- For interior overlap, both material polygons must be strictly convex. A concave polygon or a polygon with a collinear consecutive turn returns `UnsupportedNonConvex`; it is not silently triangulated or approximated.
- The query tests the edge-normal axes from both polygons and returns the smallest interval translation distance that separates the convex regions. The containment case uses the distance to move one interval completely beyond the other, not merely the interval intersection length.
- The returned axis is an unoriented unit axis with canonical sign. The result identifies which region and edge supplied that candidate axis. It does not claim a wheel-to-rail force direction.
- If distinct axes have exactly equal minimum translation depth, the query returns `AmbiguousMinimumTranslationAxis`, retains the scalar depth, and clears axis/edge identity. This prevents an iteration-order tie-break from masquerading as a unique reference face. Duplicate axes represented by exactly equal canonical components do not create a false tie.
- Non-finite edge or projection arithmetic returns `UnsupportedNumericRange` rather than publishing an invalid depth.

This remains 2D cross-section geometry evidence. It does not provide a contact point or manifold, longitudinal contact extent, a 3D penetration measure, contact impulse, normal load, force, friction, suspension response, wheel support, or derailment. The result must not be fed directly into a 3D contact resolver without a separately validated body/frame mapping and contact geometry contract.
