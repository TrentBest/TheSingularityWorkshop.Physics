**Status:** the 2D elevation, 3D point-query, and bounded voxel-column foundations have prior exact-source validation recorded below. The geology-specific one-revision interchange passed Build and Tests [#48885831104](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/48885831104) on exact candidate `2935e31dd9f0632a9cdfa0737e54138547700620`. The new contiguous root-to-head history package, schema, and focused tests are on `development`; exact-head Build and Tests [#48889062078](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/48889062078) is queued for candidate `6c5bfc8b556b4abf4063a47a8ac151e6f49be4e3`. Do not treat the history package as validated until that run completes successfully.\n\n**Governance:** Sith Policy [#48886057058](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/48886057058) correctly remains fail-closed: its evidence lists `adp/development-capability-evidence`, `development`, and `master` (three branches where exactly two are required). The additional branch and draft PR #64 remain owner-controlled; no branch or PR was deleted or closed. Pages artifact deployment remains separate from build validation and has not been requested here.\n\n**Revision interchange candidate:** the one-revision serializer/schema and focused round-trip/rejection tests are validated at the code checkpoint above. The multi-revision history package is the current unvalidated candidate; it does not change the generic sparse-volume schema.
**Revision interchange candidate:** the geology-specific v1 serializer/schema and focused round-trip/rejection tests have been added on `development`; exact-head Build and Tests validation is pending. This candidate does not change the generic sparse-volume schema.\n\n# Versioned terrain and voxel query evidence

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


## Bounded voxel-column inspection

`GeologicalVoxelVolumeRevision3d.QueryVoxelColumn(x, y, minimumZInclusive, maximumZInclusive)` inspects a caller-bounded vertical address range in one exact immutable revision. It returns ordered contiguous intervals with inclusive voxel-Z bounds and numeric world-Z cell boundaries. The result carries revision/dataset identity, coordinate frame, linear unit, axis convention, vertical datum/direction, and material-catalogue identity.

Occupied intervals retain caller-defined material identity and the layer/formation-event provenance associated with the first voxel in that interval. Adjacent occupied voxels are coalesced only when material ID, layer ID, and formation-event ID match; different formation events or layers remain separate even when material IDs are equal. Empty intervals are classified as `KnownEmpty`, `Unknown`, or `OutsideCoverage` using the revision's optional complete-coverage declaration.

The scan is bounded by an explicit maximum voxel count (default 100,000). Reversed bounds and oversized requests are rejected. If a requested world-Z cell boundary cannot be represented as a finite double, the query reports `NumericalFailure` and returns no partial intervals. Numeric Z boundaries are not relabelled as elevation, top, or bottom; their physical direction remains the declared axis metadata.

This is a voxel-column projection, not a continuous `StratigraphicColumn3d` reconstruction. It does not infer layer continuity, material properties, geological age ordering, or physical behavior. The generic sparse-volume JSON envelope still does not persist geological coverage or provenance. The geology-specific companion revision format below now preserves those annotations without changing the generic format.


## Versioned geological revision interchange

`GeologicalVoxelVolumeRevisionEnvelope3d.Serialize/Deserialize` provides the separate schema `singularity-physics.geological-voxel-volume-revision.v1`. It composes the existing generic sparse-volume v1 envelope with:

- One provenance sample for every occupied voxel, preserving voxel address, layer ID, material ID, and formation-event ID.
- Optional complete-coverage bounds as inclusive integer voxel coordinates. Absence of coverage remains distinct from a declared empty region.
- Optional parent revision identity and the event record that produced a child revision, including separate geological-age and simulation-time intervals, model/algorithm versions, JSON-object parameters, and summary.
- The exact generic envelope remains nested and is parsed by its existing strict v1 reader; the generic schema is not extended with geology-only fields.

The reader validates the generic envelope first, then reconstructs provenance through the existing complete-coverage/material-match constructor. It rejects incomplete or duplicate provenance through that constructor, coverage that excludes occupied voxels, unknown properties, sample-limit violations, half-present lineage, and event source/result identities that disagree with the parent and embedded revision. A loaded child revision records its parent/event relationship but does not prove that the parent payload is available or that a whole history can be replayed.

The companion JSON Schema is `docs/schemas/geological-voxel-volume-revision.v1.schema.json`. Executable round-trip and rejection tests live in `tests/TheSingularityWorkshop.Physics.Tests/Geology/GeologicalVoxelVolumeRevisionEnvelope3dTests.cs`.

This is a versioned interchange payload, not durable storage, a transaction log, a revision-store implementation, a history resolver, or an event replay engine. The in-memory revision store remains process-local. The companion history format `GeologicalVoxelVolumeHistoryEnvelope3d.Serialize/Deserialize` uses schema `singularity-physics.geological-voxel-volume-history.v1` to package an ordered, self-contained root-to-head chain. It rejects empty histories, duplicate revision IDs, mixed dataset identities, a non-root first entry, broken parent links, and child events that do not link each adjacent source/result pair. Deserialization applies per-revision sample limits and an overall revision-count limit. The JSON Schema is `docs/schemas/geological-voxel-volume-history.v1.schema.json`; executable chain and rejection tests are in `tests/TheSingularityWorkshop.Physics.Tests/Geology/GeologicalVoxelVolumeHistoryEnvelope3dTests.cs`.

This is still an interchange package, not durable storage, a transaction log, a branching DAG, an event replay engine, atomic persistence, or cryptographic content addressing. Every package contains one linear chain; it does not resolve parents outside the package.


## Adjacent revision comparison

`GeologicalVoxelRevisionDiff3d.Compare(source, result)` compares the sparse occupied-address sets of two immutable revisions. The revisions must share dataset and region identity, coordinate frame, linear unit, axis convention, vertical datum/direction, material-catalogue identity, and exact voxel-grid origin/size/chunk geometry. The result contains source/result revision IDs and deterministic lexicographical voxel changes:

- `Added`: empty/absent in the source and occupied in the result.
- `Removed`: occupied in the source and empty/absent in the result.
- `MaterialChanged`: occupied in both, with different caller-defined material IDs.
- `ProvenanceChanged`: same material identity, but layer or formation-event identity differs.

Each change retains nullable before/after material IDs and nullable before/after provenance. Coverage declarations are compared separately through `CoverageChanged`, `SourceCoverage`, and `ResultCoverage`; a coverage expansion or contraction is not misreported as a material edit. Identical occupied samples produce no change entry.

This is a sparse state comparison, not a volumetric quantity, mass/volume estimate, physical process inference, event replay, or causal explanation. The comparison may be used on any compatible pair of revisions; it does not require parent-child lineage. Focused tests cover all four change kinds, deterministic ordering, independent coverage changes, and rejection of incompatible grid geometry. Exact-head CI for this addition is pending; see the current Build and Tests workflow linked in the repository Actions view.
