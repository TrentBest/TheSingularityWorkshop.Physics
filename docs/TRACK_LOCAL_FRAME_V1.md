# Track-Local Coordinate Frame — Contract v1

**Status:** implemented coordinate primitive for one supplied track sample. It is not a rail-geometry model, route interpolator, vehicle trajectory, wheelset, bogie, or contact solver.

## Coordinate convention

`TrackLocalFrame` stores a world-frame origin and a right-handed orthonormal basis:

- **Tangent (local X):** unit direction of increasing route coordinate.
- **Normal (local Y):** unit direction upward from the local track plane.
- **Binormal (local Z):** tangent cross normal; the lateral axis.

All three basis vectors are unitless directions. The origin and transformed point coordinates are metres when the caller's world geometry is in metres. Directions, velocities, and forces may be transformed with the same rotation, but retain their own physical units.

## Validation

Construction fails unless all basis vectors are finite (guaranteed by `Vector3d`), unit length, mutually orthogonal, and right-handed within an absolute tolerance of `1e-9`. A left-handed or skewed frame is rejected rather than silently normalized or repaired.

## Transform operations

For a world point `p` and origin `o`, local coordinates are the projections of `p - o` onto tangent, normal, and binormal.

For local coordinates `(x, y, z)`, the world point is:

`o + x*tangent + y*normal + z*binormal`

Direction transforms apply only the basis rotation and never add the origin. Both directions are deterministic and use the existing Physics `Vector3d` type.

## Boundaries

This is a frame at one sample. It does not define how frames are generated along a curve, resolve discontinuities in transported normals, compute curvature or cant, model rail-head cross-sections, or infer wheel/rail contact. Experiences/GameSystems own authored route geometry and sampling; Physics consumes explicit validated frames when a later contact model needs them.

## Validation evidence

Tests cover world-aligned projection, rotated-frame point and direction round trips, translation-free direction transforms, and rejection of non-unit, non-orthogonal, and left-handed bases.

## Next step

Use explicit frame samples to define the local geometry for a paired-wheelset/bogie model. That next slice must separately specify gauge, axle spacing, wheel radii, rail contact surfaces, load distribution, and suspension/constraint assumptions. This frame alone is not evidence of support or derailment.
