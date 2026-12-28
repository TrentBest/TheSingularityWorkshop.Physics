# Material-Resolved Sediment Deposition Rebase 2D — V1

## Purpose

`MaterialResolvedSedimentDepositionRebase2D.Rebind` closes the revision-identity gap after a caller commits a `SettledSedimentTerrainDeposition2D` candidate. It recreates the immutable bed-plus-suspended and settled-surface inventories against the exact committed deposition revision.

## Preconditions

- Bed and suspended state are already composed in one `MaterialResolvedSedimentInventory2D`.
- The settled surface inventory references the exact same source revision.
- The target is the exact committed child of that source revision.
- The target geological event identifies `SettledSedimentTerrainDeposition2D.EventTypeIdentity` and carries matching source/result revision IDs.
- The terrain grid dimensions, spacing, origin, frame, datum, units, and vertical convention are unchanged.

A merely similar revision, unrelated child revision, uncommitted candidate, or revision from another event is rejected.

## State transition

The operation copies all state quantities without changing their values:

- Per-cell substrate solid volume, pore volume, erodible solid volume, and bed material identity.
- Every per-cell/per-material suspended mass fraction.
- Every per-cell/per-material settled surface mass fraction.
- The original immutable material-definition instances and their evidence.

All returned inventories reference the exact committed target revision. The source inventories remain unchanged.

## Why settled mass remains separate

Terrain deposition raises the height field using the settled layer's evidence-backed bulk thickness. The settled material remains in its separate surface-layer inventory after this geometric projection. It is **not** also added to the one-material-per-cell substrate bed inventory: that representation cannot retain arbitrary multi-material surface fractions or stratigraphic order. Keeping the surface store separate preserves material identity and ensures the whole-state mass audit counts the settled mass exactly once.

The resulting terrain elevation is therefore a geometric surface update, while the sediment inventories remain the mass ledger. This V1 does not model compaction, mixing, stratigraphic ordering, substrate displacement, or a transition from the surface layer into erodible substrate.

## Caller commit sequence and limits

1. Build the terrain candidate with `SettledSedimentTerrainDeposition2D.CreateCandidate`.
2. Validate all caller-owned state and commit the candidate through `GeologicalTerrainRevisionStore2D.TryCommit` using the expected source revision ID.
3. Only after a successful commit, call `Rebind` with the original source inventories and the exact committed revision.
4. Publish the terrain revision and both returned inventories as one application-owned state tuple.

The existing revision store commits terrain only; it is not a transaction coordinator for water and sediment state. The host must serialize publication and coordinate readers. If application publication fails after terrain commit, V1 does not provide rollback. Do not publish the new terrain revision without its correspondingly rebound sediment state.

This operation does not advance water, alter water depth/momentum, rebase hydrodynamics, consume the settled layer, erode the bed, or change sediment mass. A later moving-bed water rebase remains a separate candidate and adoption step.

## Validation

Focused tests exercise a successful terrain-deposition commit and verify exact target-revision identity, unchanged substrate quantities, unchanged material-resolved suspended and settled fractions, preserved material-definition references, and unchanged source terrain. A non-deposition revision is rejected.
