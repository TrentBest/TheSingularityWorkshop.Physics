# Material-resolved suspended sediment inventory (2D) v1

## Purpose

The aggregate suspended-mass field in `BedSedimentInventory2D` cannot express a cell containing multiple transported materials, nor distinguish material that arrived from an upstream bed from the local bed identity. This additive contract supplies that missing state without changing the existing inventory schema.

## Contract

`SuspendedSedimentInventory2D` is immutable and bound to one exact `GeologicalTerrainRevision2D`. Its sparse entries are `SuspendedSedimentFraction2D(CellIndex, MaterialId, MassKilograms)`:

- Cell indices are row-major and must lie within the terrain grid.
- Material IDs must resolve to supplied `BedMaterialProperties2D` definitions.
- A cell may contain any number of distinct material identities, including material different from its local bed.
- A cell/material pair occurs at most once; mass is finite and non-negative, in integrated kilograms.
- Per-cell aggregate mass is calculated from the fractions and exposed separately.
- Inputs and returned collections are defensively copied/read-only.
- Missing cell/material pairs read as zero; unknown material IDs are rejected.

The grid must use metre-based terrain coordinates. The model stores neither concentration nor grain-size distributions within a material; those require additional evidence-backed fraction definitions.

## Deliberate boundary

This is storage, not transport. It does not alter `BedSedimentInventory2D`, infer bed composition, predict flux, apply a transfer ledger, change bed solid volume, or mutate terrain. The older aggregate inventory and ledger remain valid V1 contracts; they are not silently reinterpreted as material-resolved state.

The next integration gate is a material-resolved transfer/application contract that debits donor mass by material identity, credits receiver mass without relabeling, and provides the resulting suspended inventory to the independent whole-domain mass-balance audit. Until that exists, this class must not be described as an operational sediment transport solver.

## Validation

Focused tests cover multi-material cells, non-local material identity, missing-pair zero semantics, immutability, duplicate pairs, unknown materials, invalid indices, non-finite/negative mass, non-metre terrain, and accumulation overflow.
