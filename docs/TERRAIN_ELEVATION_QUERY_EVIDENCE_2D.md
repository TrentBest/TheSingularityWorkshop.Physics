# Versioned terrain elevation query evidence (2D)

**Status:** implementation and focused tests are committed on `development`; exact-head CI is pending. Do not count this as validated until the Physics build/test workflow passes. This contract is intentionally limited to elevation queries against one immutable `GeologicalTerrainRevision2D`; it is not yet the unified 2D/3D world-query contract required by terrain consumers.

## Contract

Call `GeologicalTerrainRevision2D.QueryElevation(worldX, worldY)` to query the exact immutable revision already selected by the caller. The returned `TerrainElevationQueryResult2D` includes:

- the exact terrain revision ID;
- requested world coordinates;
- explicit outcome: `Supported`, `OutsideBounds`, `InvalidInput`, or `NumericalFailure`;
- a nullable elevation, populated only for `Supported`;
- coordinate frame, vertical datum, linear unit, and positive vertical direction copied from the queried terrain snapshot.

A missing or unsupported value is never converted to zero. The result is a measurement from the cell-centred height field's existing bilinear interpolation method. It is not an assertion that the field covers caves, overhangs, tunnels, multiple surfaces, or any geometry outside its sampled bounds.

## Reproducible fixture

The focused test fixture creates a 2 × 2 plane with base elevation 10 m, X slope 2, and Y slope 3. Sampling at (0.5 m, 0.5 m) returns 12.5 m. Tests also verify outside-bounds and non-finite input outcomes, null-value semantics, and revision/spatial metadata.

## Limits and next contract

This is a first typed query boundary, not a terrain engine completion claim. It does not yet query 3D material occupancy, geological provenance per voxel, waterway geometry, material properties, cut/fill, corridor feasibility, or structural capacity. A future unified world-query contract must bind each answer to an exact world and source revision, represent partial coverage, and distinguish `Supported`, `OutsideBounds`, and `Unsupported` without treating unknown as zero. The 3D query adapter must reuse `GeologicalVoxelVolumeRevision3d` and `SparseMaterialVoxelVolume3d`; it must not duplicate their storage or confuse caller-defined material IDs with physical property evidence.

ConstructorBots owns construction policy and feasibility decisions. Physics owns the measurements and their limits. GUI owns interaction; Visualize/Renderer consume derived observations and geometry.
