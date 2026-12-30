# Extruded wheel/rail side-face contact-evidence span V1

**Status:** implemented bounded geometric evidence on `development`.

## Contract

`WheelRailExtrudedMaterialContactSpanQuery.Evaluate` accepts two explicitly bounded constant-section prisms, caller-selected cross-section edge indices, a shared cross-section point, and an optional angular tolerance. It computes the exact represented-coordinate intersection of the two longitudinal intervals.

A valid result requires a positive-length common interval and valid side-face evidence at its inclusive start station. Because each prism has a constant cross-section extruded parallel to the longitudinal axis, the selected point witness and cross-section normal evidence are invariant throughout that interval. The result reports the inclusive start and end stations and preserves the underlying single-station validation status.

Separated intervals and endpoint-only interval contact are distinct unavailable outcomes. An invalid cross-section witness or selected feature is not converted into a valid span.

## Deliberate limits

This is a longitudinal span of a caller-selected geometric point witness, not a physical contact patch. It does not calculate patch area, pressure, normal load, force, friction, adhesion, support, or derailment. It assumes both prisms already share the same track-local frame and that their cross-sections are exactly constant over the declared intervals. It does not cover curved, tapered, swept, or deforming geometry.

## Validation

Tests cover a positive-length overlap with exact interval endpoints and opposing normals, separated intervals, endpoint-only overlap, rejected cross-section evidence with preserved reason, invalid selected edge indices, and null input.
