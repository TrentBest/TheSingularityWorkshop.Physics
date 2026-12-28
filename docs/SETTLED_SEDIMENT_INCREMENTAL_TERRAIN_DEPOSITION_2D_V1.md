# Incremental Settled-Sediment Terrain Deposition 2D — V1

## Why a deposition watermark is required

A settled inventory is cumulative mass state. Once its mass has been projected into terrain elevation, retaining that mass in the separate material-resolved surface ledger is necessary for conservation and material identity. Re-projecting the entire cumulative inventory on every simulation step would add old deposits to terrain repeatedly.

V1 resolves this with `SettledSedimentDepositionLedger2D`: an immutable, revision-bound watermark recording how much mass of each material in each cell is already represented by terrain geometry.

## API

- `SettledSedimentDepositionLedger2D.CreateEmpty(revision, materials)` declares that no settled mass in the current inventory has yet been deposited.
- `CreateBaseline(settledInventory)` declares that the complete supplied inventory is already represented by the current terrain. Use this only when importing an already-deposited state.
- `SettledSedimentIncrementalTerrainDeposition2D.CreateCandidate` compares the cumulative settled inventory with the watermark and creates terrain geometry from positive per-cell/per-material mass deltas only.
- After the exact candidate is committed through `GeologicalTerrainRevisionStore2D.TryCommit`, call `CreateCommittedLedger(committedRevision)` to advance the watermark to the new exact revision and current cumulative masses.

## Invariants

- The cumulative settled inventory and watermark must reference the exact same terrain revision.
- Both must retain the exact same immutable material-definition instances.
- Settled mass may increase, but may not decrease below the already-deposited watermark.
- A no-new-mass step is rejected rather than creating a duplicate terrain revision.
- The watermark advances only for the exact committed child produced by the matching sediment-deposition event.
- Terrain candidate construction remains immutable and candidate-first; callers still own coordinated publication of terrain, water, sediment inventories, and the watermark.

## Conservation and limitations

The settled surface inventory remains the authoritative material-resolved mass ledger. The watermark is not another mass store and must not be added to sediment mass totals. It records which portion of the settled ledger is already represented geometrically, preventing repeated elevation increments without double-counting material.

This V1 does not model compaction, mixing, stratigraphic ordering, substrate displacement, erosion of deposited layers, or re-entrainment. If settled mass is removed or remobilized, a separately specified reverse-transfer process must update the terrain and mass ledgers together; this API rejects a decrease.
