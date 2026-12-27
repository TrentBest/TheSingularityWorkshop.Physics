# Terrain / Hydrodynamics Grid Alignment 2D — V1

## Purpose

`TerrainHydrodynamicsGridAlignment2D` binds one immutable `BathymetricShallowWaterSnapshot2D` to one exact `GeologicalTerrainRevision2D`. It closes a real metadata gap before sediment or bed-shear calculations can safely consume both grids.

The terrain field carries coordinate-frame identity, vertical datum, positive vertical direction, origin, spacing, and metre units. The shallow-water snapshot carries basin-local cell-centre values and cell spacing, but it does not carry a world origin, coordinate-frame identity, vertical datum, or terrain revision. The alignment object makes the missing relationship an explicit caller declaration and validates the portions that can be checked from data.

## V1 supported mapping

- Same metre-based cell width and cell height, compared exactly.
- Co-oriented, axis-aligned grids only.
- Integer terrain-cell offsets `(TerrainOffsetX, TerrainOffsetY)` mapping basin cell `(0,0)` to a terrain sample.
- Basin extent must fit entirely inside the terrain grid.
- Caller-declared basin coordinate-frame ID, vertical datum, and positive-vertical direction must exactly match the terrain revision metadata.
- Every snapshot bed elevation must match its mapped terrain sample within the explicit non-negative tolerance in metres.
- The exact immutable terrain revision and water snapshot are retained by the alignment object.

The world coordinate of basin cell `(0,0)` is derived from the terrain origin plus the integer offset multiplied by terrain cell spacing. The mapping API returns exact terrain cell indices for valid basin-local coordinates.

## What the validation proves—and does not prove

It proves dimensions/spacing, declared frame and datum identity, in-bounds integer mapping, and bed-elevation agreement to the supplied tolerance. It does not independently prove that the caller's declared coordinate frame is truthful, nor that the two source systems used the same physical survey/control network. Those declarations remain part of the host's provenance responsibility.

V1 does not support rotated or reflected grids, different projections, regridding, interpolation, non-integer offsets, vertical datum transformations, or different cell resolutions. Such mappings require a separate explicit transform/resampling contract; they must not be approximated by silently accepting near-equal spacing.

The alignment binds one immutable water snapshot to one exact terrain revision. After the shallow-water model advances or receives rainfall, capture a new snapshot and construct a new alignment object. A committed terrain revision also invalidates an older alignment unless its bed samples still agree with the new terrain within the declared tolerance; a pre-deposition water snapshot must not be relabelled as aligned to a changed bed. The V1 fixed-bed solver has no moving-bed rebase operation, so this rejection is intentional: bed evolution and water-state remapping require a separate, validated coupling contract. No live mutable solver state is retained.

## Validation

Tests cover exact terrain/snapshot binding, offset mapping, out-of-grid queries, coordinate-frame mismatch, vertical-datum mismatch, positive-vertical mismatch, non-metre terrain, spacing mismatch, out-of-bounds basin placement, bed-elevation mismatch, tolerance acceptance, invalid tolerance, and rejection of a water snapshot after its source terrain revision has been advanced.

This contract is not a sediment solver and does not change the fixed-bed shallow-water model. It is the explicit spatial bridge required before the next hydraulic bed-shear and sediment-coupling work.