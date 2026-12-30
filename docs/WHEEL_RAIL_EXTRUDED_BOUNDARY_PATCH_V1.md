# Extruded wheel/rail coincident boundary patch V1

**Status:** implemented bounded geometric measurement on `development`.

## Contract

`WheelRailExtrudedMaterialBoundaryPatchQuery.Evaluate` accepts two constant-section prisms and one explicitly selected cross-section edge from each. It computes the exact represented-coordinate collinear overlap of the selected edges and the positive-length intersection of the prisms' longitudinal intervals.

A valid result reports:
- the two endpoints and length of the shared cross-section boundary segment;
- the inclusive start/end and length of the common longitudinal interval;
- the rectangular coincident boundary area, equal to cross-section segment length multiplied by longitudinal overlap length.

The selected side-face normals must oppose according to the existing angular-tolerance contract. Disjoint longitudinal extents, endpoint-only longitudinal overlap, and point-only cross-section edge contact are distinct unavailable outcomes. Invalid edge indices are rejected.

## Deliberate limits

This is the area of a geometrically coincident pair of selected, parallel extruded boundary faces. It is not a pressure distribution or a physical load-bearing contact solution. It does not infer which features should contact, calculate pressure, normal load, force, friction, adhesion, support, or derailment, or handle curved, tapered, swept, or deforming bodies. Both prisms must already be represented in the same track-local cross-section frame and have constant cross-sections over their explicit longitudinal extents.

## Validation

Tests cover an axis-aligned rectangular patch, a diagonal shared segment, separated longitudinal intervals, endpoint-only longitudinal overlap, point-only cross-section edge contact, invalid selected edge index, and null prism input.
