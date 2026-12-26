# Material-Resolved Sediment Transfer Application 2D — V1

## Purpose

`MaterialResolvedSedimentTransferApplication2D.Apply` applies one caller-supplied interval of integrated sediment transfers to a `MaterialResolvedSedimentInventory2D`. It returns a new immutable composition; the input state and bed inventory remain unchanged.

## Transfer contract

- Internal transfers connect distinct orthogonally adjacent row-major cells.
- Every transfer names a material identity already defined by the suspended inventory. Receiver bed material is never used to relabel incoming sediment.
- Transfer masses are positive, finite, integrated kilograms. The interval is positive, finite seconds.
- Internal and boundary outflows are aggregated by donor cell and material, then checked against that exact material's suspended mass at interval start.
- All donor debits are validated and applied before any internal or boundary inflows are credited. Incoming mass cannot be re-exported during the same interval.
- Boundary inflow credits and boundary outflow debits retain their material identities.
- The bed inventory and exact terrain revision are preserved. The resulting suspended inventory is a new immutable object on the same terrain revision.

## Explicit limits

This is an application/accounting boundary, not a flux predictor or numerical transport solver. It does not derive transfers from water velocity, shear, concentration, or sediment properties. It does not implement erosion, bedload, settling, deposition, bed-layer mutation, terrain revision creation, or open-boundary hydrodynamics. Boundary-cell geometric membership is not inferred; callers supply explicit boundary exchanges.

## Validation

The focused tests cover donor debit/receiver credit, material identity preservation, immutable input state, same-interval incoming/outgoing prohibition, boundary inflow, joint internal-plus-boundary donor limits, adjacency, and unknown materials.
