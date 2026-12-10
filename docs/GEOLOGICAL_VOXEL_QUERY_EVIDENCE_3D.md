**Status:** implementation and focused tests are committed on `development`. Exact-source validation passed for the code checkpoint `22705feedc79ac08313c1765e51ea153b495d520`: Build and Tests #2146, Physics Benchmarks #176, Physics→Gestures Contract Tests #706, Volcanic Terrain Export #591, and Inclined Plane Vector Contract #451. The branch subsequently advanced to `ca6ae02fede49e2483617220dcb3cea2a25229ef` through an automated Sith evidence refresh only.

# Versioned terrain and voxel query evidence

## Current scope

Physics now exposes two deliberately representation-specific query contracts. Both bind observations to exact immutable source revisions and preserve spatial metadata; neither pretends a height field and a sparse 3D volume answer the same questions.

### 2D terrain elevation

`GeologicalTerrainRevision2D.QueryElevation(worldX, worldY)` returns `TerrainElevationQueryResult2D` with revision identity, requested coordinates, coordinate frame, vertical datum, linear unit, positive vertical direction, and explicit `Supported`, `OutsideBounds`, `InvalidInput`, or `NumericalFailure` status. Elevation is nullable and exists only for `Supported`. The value uses the height field's existing bilinear interpolation.

The deterministic 2 × 2 plane fixture uses base elevation 10 m, X slope 2, and Y slope 3; sampling at (0.5 m, 0.5 m) returns 12.5 m.

### 3D geological material observation

`GeologicalVoxelVolumeRevision3d.QueryMaterialAt(worldPosition)` maps a finite world-space point into the exact immutable envelope grid and returns `GeologicalVoxelMaterialQueryResult3d`. A supported sample carries the exact dataset/revision identity, voxel address, caller-defined material ID, geological layer and formation-event provenance, coordinate frame, linear unit, axis convention, vertical datum/direction, and material-catalogue identity.

A geological revision may declare complete classification coverage as inclusive voxel-index bounds. For an unoccupied address, the query returns `KnownEmpty` inside that declared region, `OutsideCoverage` outside it, or `Unknown` when no coverage is declared. Occupied samples must lie inside declared coverage. This classification is revision metadata; the generic sparse spatial envelope remains independent of geology. `Vector3d` enforces finite components at construction, so non-finite coordinates are rejected before the query can be called. Coordinates outside the representable integer grid or finite mapping range are `NumericalFailure`. No `OutsideBounds` claim is made for this unbounded sparse representation.

The deterministic 3D fixture uses a 0.5 m voxel grid with origin (-10, 20, -5) m. Its occupied voxel (0,0,0) carries material ID 17 and provenance layer `layer-2` / formation event `formation-3`. Querying its center (-9.75, 20.25, -4.75) m returns that evidence; querying the adjacent unoccupied voxel returns `Unknown` without coverage. A separate bounded fixture verifies `KnownEmpty` inside coverage and `OutsideCoverage` beyond it.

## Evidence limits

- Material IDs remain caller-defined identities. They do not imply density, strength, thermal properties, permeability, or any other engineering property.
- A sparse absent voxel is not proof of empty space unless the geological revision declares complete classification coverage containing that voxel.
- A 2D height field cannot represent caves, overhangs, tunnels, or multiple vertical surfaces.
- These query contracts do not provide material-property evaluation, waterway topology, cut/fill, corridor feasibility, structural capacity, or navigability.
- The 3D query reuses the existing immutable volume snapshot and provenance map; it introduces no duplicate voxel storage and does not mutate a revision.

ConstructorBots owns construction/gameplay feasibility decisions. Physics owns the physical observations and their limits. GUI owns authoring interaction; Visualize and Renderer consume derived observations and geometry.
