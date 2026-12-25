# Sediment Mass Balance 2D — V1

## Purpose

`SedimentMassBalance2D` audits total sediment mass between two immutable `BedSedimentInventory2D` states. It is an accounting boundary, not a transport solver, erosion law, deposition model, or terrain mutator.

## Accounted mass

For each row-major cell (i):

[
M_i = V_{s,i}\rho_{s,i} + M_{susp,i}
]

where (V_s) is bed solid volume (m³/cell), (ho_s) is evidence-backed solid density (kg/m³), and (M_{susp}) is suspended sediment mass (kg/cell). Every cell material must supply positive solid density in kg/m³ with explicit provenance. Missing density remains an error; it is never guessed from a material name.

Bed pore volume and erodible-volume capacity are deliberately excluded. Pore volume is void space, while erodible volume is a subset/capacity of the bed solids, not additional material.

## Boundary accounting

Boundary input and output are integrated sediment masses over the audited interval, both in kilograms. The signed residual is:

[
\epsilon_M = M_{final} - M_{initial} - M_{boundary,in} + M_{boundary,out}
]

Positive residual means unexplained mass gain; negative residual means unexplained loss. The caller supplies an explicit absolute tolerance in kilograms. The result reports the residual and whether it is within tolerance; it does not silently renormalize, clamp, or repair an imbalance.

Initial and final inventories must share the same dimensions, cell spacing, origin, coordinate-frame identity, vertical datum, linear unit, and positive vertical direction. Their terrain revision identities may differ because this audit is intended to compare state transitions on the same grid.

## Limits and next gates

- This is a whole-domain mass audit; it does not yet identify per-face fluxes or per-cell transfers.
- Boundary fluxes are supplied as already integrated masses; no flux-rate/time integration is performed.
- No bedload, dissolved load, pore water, suspended concentration, or multi-fraction grain accounting.
- No terrain-elevation/solid-volume reconciliation or porosity update.
- No erosion, advection, settling, deposition, or weathering solver.
- No atomic terrain-plus-inventory commit mechanism.

Before implementing a sediment transport stepper, add face-resolved conservative fluxes and demonstrate that the sum of cell transfers plus boundary exchange closes against this independent audit. Only then should erosion/deposition alter the bed inventory and create a new terrain revision.
