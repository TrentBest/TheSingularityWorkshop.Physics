# Extruded wheel/rail end-cap contact evidence V1

**Status:** implemented bounded geometric evidence on `development`.

## Inputs and contract

`WheelRailExtrudedEndCapContactQuery.Evaluate` requires two explicit constant-section prisms, a caller-selected start or end cap for each, and one shared lateral/vertical cross-section point. The selected cap stations must be exactly equal. Their outward longitudinal normals must oppose: an end cap at an extent's start points in the negative longitudinal direction, while an end cap at its end points in the positive longitudinal direction.

The supplied point must be inside or on the boundary of both closed cross-section polygons. A valid result returns the shared station, the two signed longitudinal outward-normal components, the wheel-to-rail longitudinal direction, and the original point.

## Deliberate limits

This is a point-witness query for explicitly selected planar end caps of constant-section prisms. It does not calculate the area of polygon intersection, a contact patch, a penetration depth, load, force, friction, adhesion, support, or derailment response. It does not infer which end caps should meet, and it does not cover curved, tapered, swept, or deformable geometry. Coordinates must already use one shared track-local frame and consistent units.

A valid result establishes only that the caller-selected end-cap planes coincide and that the supplied cross-section point belongs to both closed polygons. It is geometric evidence, not a physical contact solver.

## Validation

Focused tests cover opposed end caps in both longitudinal orientations, an accepted boundary point, unequal stations, same-direction normals, a point outside one polygon, null input, and invalid end selection.
