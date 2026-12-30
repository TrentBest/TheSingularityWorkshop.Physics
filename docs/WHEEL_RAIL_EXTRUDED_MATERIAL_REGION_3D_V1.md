# Wheel/Rail Extruded Material Region 3D — Contract V1

**Status:** exact topology for constant cross-section prisms over explicit finite longitudinal intervals. This is a mathematical geometry contract, not a wheel/rail contact solver.

## Model

`WheelRailExtrudedMaterialRegion3D` combines:

- one validated `WheelRailClosedMaterialRegion2D` in the shared track-local lateral/vertical plane; and
- one explicit `WheelRailLongitudinalExtent` along the track-local longitudinal axis.

The polygon is treated as constant over the complete inclusive longitudinal interval. The resulting set is the Cartesian product of that closed 2D polygon and the 1D interval. Both compared regions must already use the same coordinate frame, axis convention, and metre units.

No longitudinal span is inferred from a profile placement, wheel, rail, mesh, or vehicle. The caller supplies it explicitly.

## Relationship classification

`WheelRailExtrudedMaterialRegion3DRelationshipQuery.Classify` combines the exact represented-coordinate classifications of the two factors:

- `Separated`: either the longitudinal intervals are disjoint or the cross-section polygons are disjoint.
- `BoundaryTouching`: the product sets intersect, but at least one factor meets only at its boundary (longitudinal endpoint contact or cross-section boundary contact).
- `InteriorOverlap`: both longitudinal intervals have a positive-length interior overlap and both cross-section material interiors overlap.

The classification is symmetric. Exact represented-coordinate comparisons are used; no tolerance, measurement uncertainty, or physical contact threshold is implied.

The existing placed cross-section query retains its same-station semantics. A new `ClassifyCrossSections` overload exposes the 2D polygon relationship for callers who have independently established a shared cross-section frame.

## Deliberate limits

This is an axis-aligned, constant-section prism model. It does not represent curved or tapered rail, a wheel surface swept along a trajectory, variable cross-sections, deformation, relative motion, or a general 3D mesh. It does not calculate contact points, patches, penetration depth, oriented 3D normals, normal loads, forces, impulses, friction, support, or derailment.

In particular, a 3D boundary-touching classification is not a force-bearing contact observation. A 3D interior overlap is geometric interpenetration in this simplified prism model, not a penetration depth or a physical response.

## Validation

Tests cover interior overlap in both argument orders, longitudinal separation, cross-section separation, endpoint-only touching, cross-section boundary touching, containment, separation in one factor despite overlap in the other, and null input rejection.
