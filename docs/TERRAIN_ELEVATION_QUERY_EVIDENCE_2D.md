# Versioned terrain elevation query evidence (2D)

**Status:** the 2D implementation and focused tests are committed on `development`. The corresponding exact-head Physics build/test run passed. A separate 3D revision-bound material/provenance query now exists; the two contracts remain representation-specific rather than pretending to be one universal sampler.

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

This is a first typed query boundary, not a terrain engine completion claim. It does not query caves, overhangs, tunnels, multiple vertical surfaces, waterway geometry, material properties, cut/fill, corridor feasibility, or structural capacity. The 3D counterpart is documented in [Geological voxel query evidence](GEOLOGICAL_VOXEL_QUERY_EVIDENCE_3D.md). The current 3D sparse representation has no declared complete coverage bounds, so absent samples remain `Unsupported`; it does not claim partial-coverage geometry or infer empty space.

ConstructorBots owns construction policy and feasibility decisions. Physics owns the measurements and their limits. GUI owns interaction; Visualize/Renderer consume derived observations and geometry.
