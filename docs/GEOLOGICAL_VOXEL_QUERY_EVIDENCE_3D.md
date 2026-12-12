**Current validation (2026-12-12):** geological point queries, bounded voxel-column inspection, one-revision interchange, contiguous root-to-head history interchange, and deterministic adjacent-revision diff are implemented on `development`. Build and Tests [#49030042420](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49030042420) passed on source/test candidate `09848fe967f9b53dad39909a1974f1fe74a1029c`, including the assertion that the published Pages revision fixture exactly matches the actual C# diff output. Physics-to-Gestures [#49030042396](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49030042396), Inclined Plane Vector Contract [#49030042384](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49030042384), and Volcanic Terrain Export [#49030042377](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49030042377) also passed on that source/test candidate. The Revision Observatory Pages artifact [#49030038558](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49030038558) passed its static-site, JavaScript, navigation, source-artifact, and Jazz Hands checks; its deployment job was skipped. Current `development` head `549af8d66f47b74e1dcf4c20d1deb8eb23b97983` adds only the automated Sith policy evidence refresh and does not change Physics source/tests or the Pages candidate.

**Governance:** Sith Policy [#49030042424](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/49030042424) remains fail-closed because the repository still has three branches (`development`, `master`, and owner-controlled `adp/development-capability-evidence`) rather than the required two. Draft PR #64 and the extra branch remain owner-controlled; neither has been deleted or closed. Pages artifact build and deployment remain separate validation and authorization boundaries; no deployment was triggered.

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

This is a sparse state comparison, not a volumetric quantity, mass/volume estimate, physical process inference, event replay, or causal explanation. The comparison may be used on any compatible pair of revisions; it does not require parent-child lineage. Focused tests cover all four change kinds, deterministic ordering, independent coverage changes, and rejection of incompatible grid geometry. Build and Tests passed for the source/test candidate documented in the current validation block above.
