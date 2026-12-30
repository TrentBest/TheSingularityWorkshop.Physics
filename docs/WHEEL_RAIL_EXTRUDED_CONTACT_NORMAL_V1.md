# Extruded wheel/rail side-face normal evidence V1

**Status:** implemented bounded geometric evidence on `development`.

## Inputs and contract

`WheelRailExtrudedMaterialContactNormalQuery.Evaluate` requires:

- An explicitly supplied wheel constant-section prism and selected cross-section edge index.
- An explicitly supplied rail constant-section prism and selected cross-section edge index.
- One shared lateral/vertical cross-section point.
- One finite longitudinal station in metres.
- An optional angular tolerance in the open interval (0, 1).

The station must lie within both prisms' inclusive longitudinal extents. The two cross-section polygons must be boundary-touching. The supplied point must lie on both polygons and on both selected edges. Their outward material normals must oppose within the supplied angular tolerance.

A valid result returns the two outward cross-section normals and the wheel-to-rail cross-section direction. The longitudinal components of these side-face normals are zero because each face is a constant cross-section extruded parallel to the longitudinal axis.

## Deliberate limits

This query validates only caller-selected, parallel extruded side-face features. It does not infer which edges should contact, infer a contact point or contact patch, evaluate prism end caps, handle curved/tapered/swept geometry, or model deformation. It does not calculate physical contact response, penetration, normal load, force, friction, adhesion, support, or derailment.

The result is geometric evidence for a narrowly defined product geometry, not a general 3D wheel/rail solver. Existing 2D contact-normal semantics remain unchanged.

## Validation

Focused tests cover a valid interior station, an inclusive shared endpoint, a station outside one extent, cross-section interior overlap, a point not on the selected edge, non-opposing selected features, non-finite station, and invalid edge index.
