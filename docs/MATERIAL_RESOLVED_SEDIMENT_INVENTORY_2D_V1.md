# Material-Resolved Sediment Inventory 2D — V1

## Purpose

MaterialResolvedSedimentInventory2D composes the existing per-cell bed inventory with the sparse per-cell/per-material suspended inventory. Both components must reference the exact same immutable GeologicalTerrainRevision2D object.

## No double-counting rule

BedSedimentInventory2D predates material-resolved suspended storage and retains an aggregate suspended-mass field. For this composition, every value in that legacy field must be exactly zero. All suspended mass is then sourced exclusively from SuspendedSedimentInventory2D, whose entries preserve material identity and integrated mass in kilograms.

This is intentionally fail-closed. The composition does not silently add aggregate and material-resolved quantities, reconcile differences, or infer which representation is authoritative.

## State represented

- Bed solid volume, pore volume, erodible solid volume, and one bed material identity per cell from BedSedimentInventory2D.
- Sparse suspended mass for each cell/material pair from SuspendedSedimentInventory2D.
- One exact shared terrain revision and row-major grid.

The suspended material in a cell may differ from that cell's bed material. The component references remain immutable and are exposed unchanged.

## Not included

This is a state-composition contract only. It does not debit or credit transfers, predict flux, apply transport, change bed volume, erode or deposit material, or mutate terrain. It does not yet extend the aggregate sediment mass-balance audit.

## Next gate

Implement material-aware transfer application against this composed state: debit the donor's exact material fraction, credit the receiver with the same material identity, preserve boundary accounting, and prohibit same-interval incoming mass from funding outgoing transfers. Then extend the mass-balance audit to count bed solid mass plus each suspended material fraction exactly once.
