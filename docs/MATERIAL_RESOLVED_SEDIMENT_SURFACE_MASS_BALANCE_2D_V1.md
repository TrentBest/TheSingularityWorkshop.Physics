# Material-Resolved Sediment Surface Mass Balance 2D — V1

## Purpose

`MaterialResolvedSedimentSurfaceMassBalance2D` extends the existing bed-plus-suspended audit to include the separate material-resolved settled surface-deposit inventory. It is additive; the original `MaterialResolvedSedimentMassBalance2D` contract remains unchanged.

## Accounting

The audited total is:

[
M_{total} = \sum_i V_{s,i}\rho_{s,i} + \sum_{i,m} M_{susp,i,m} + \sum_{i,m} M_{settled,i,m}
]

where bed solid volume is converted with the cell's evidence-backed solid density. Suspended and settled inventories already carry integrated mass in kilograms. Bed pore volume and erodible capacity remain excluded.

The residual is:

[
R = M_{final} - M_{initial} - M_{boundary,in} + M_{boundary,out}
]

The caller supplies non-negative finite boundary imports, exports, and an absolute residual tolerance. The audit reports the residual and balance status; it never repairs or normalizes state.

## Identity and provenance

- Each settled inventory must reference the exact terrain revision of its corresponding bed-plus-suspended inventory.
- Initial and final bulk inventories must satisfy the existing spatial-grid compatibility rules.
- Every material present in the settled mass requires positive evidence-backed solid density in kg/m³.
- If a settled material identity is also present in its bulk inventory, conflicting density definitions are rejected.
- A material identity present in settled mass at both endpoints must retain a consistent density definition.

## Limits

This audit counts settled surface mass but does not convert it to solid volume, pore volume, deposit thickness, compaction, stratigraphy, or terrain elevation. Those require a separate explicit bed-layer and datum contract. The audit is observational only and does not mutate inventories.

## Validation

Tests cover closed-system suspension-to-surface settling conservation, unexplained settled-mass loss, boundary input accounting, exact terrain-revision binding, missing density evidence, conflicting density definitions, and invalid boundary values.
