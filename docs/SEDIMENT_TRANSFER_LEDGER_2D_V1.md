# Sediment Transfer Ledger 2D — V1

## Purpose

`SedimentTransferLedger2D` is an immutable accounting record for one positive physical-time interval. It records integrated sediment mass moving between orthogonally adjacent cells and across the modeled domain boundary. It does not predict flux, advance a solver, mutate inventory, or alter terrain.

## Transfer contract

An internal transfer contains a row-major donor index, adjacent receiver index, explicit material identity, and strictly positive integrated mass in kilograms. Only face-neighbor cells are accepted; diagonal and nonlocal transfers are rejected. Each internal transfer debits the donor and credits the receiver by the same amount.

Boundary transfers identify a boundary cell, explicit inflow/outflow direction, material identity, and integrated mass in kilograms. The ledger exposes total boundary input and output separately.

The ledger binds to the exact immutable initial inventory. All internal and boundary outflows from a donor are summed before validation and must not exceed that cell's initial suspended sediment mass. Incoming transfers do not fund outgoing transfers in the same interval; this is a conservative explicit-step budget, not a cascading within-step routing algorithm.

## Material identity and current V1 limit

Every transfer retains a defined material identity. For an outflow, that identity must match the donor cell's V1 material identity. The current inventory stores one material identity per cell and one aggregate suspended-mass value, not per-material suspended fractions. Therefore the V1 ledger does not silently relabel sediment to match a receiver, but it also cannot yet apply cross-material incoming transfers to a destination inventory without a richer per-cell material-fraction representation. Boundary inflows are likewise constrained to the receiving cell's declared V1 material identity.

This is intentionally a ledger-only milestone. A future application/transport stage must resolve multi-material storage and terrain/bed-solid accounting before mutating inventory.

## Per-cell accounting

The immutable `CellNetMassChangeKilograms` field records the signed suspended-mass change implied by all entries for each cell:

- internal transfer: subtract from donor, add to receiver;
- boundary inflow: add to the boundary cell;
- boundary outflow: subtract from the boundary cell.

Summing all cell changes should equal boundary input minus boundary output, subject to floating-point accumulation. Internal transfers cancel globally because the same integrated mass is debited and credited.

## Validation and limits

- Positive finite interval duration and strictly positive finite transfer masses are required.
- Internal transfers must connect distinct orthogonally adjacent cells.
- Cell indices and material identities must resolve against the exact initial inventory.
- Aggregate donor outflow is limited against initial suspended mass; simultaneous incoming mass is not available to fund outflow.
- No flux rates, concentrations, velocities, face areas, or time integration are calculated.
- No hydrodynamic coupling, settling, bedload, erosion, deposition, weathering, terrain mutation, or inventory mutation.
- No per-material suspended fractions or mixed-material cell representation.
- This ledger is not yet coupled to `SedimentMassBalance2D` through an applied final inventory. The independent whole-domain audit remains the acceptance gate for a future mutating transport step.

## Next gate

Build a deterministic face-flux/transport stepper only after the material-fraction storage model is explicit. The stepper must produce this ledger, apply donor-limited transfers without negative inventory, create a new immutable inventory/terrain revision, and pass the independent mass-balance audit with boundary totals taken directly from the ledger.
