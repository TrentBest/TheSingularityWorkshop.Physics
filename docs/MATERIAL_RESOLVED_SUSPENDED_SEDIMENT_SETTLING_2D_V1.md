# Material-Resolved Suspended-Sediment Settling 2D — V1

## Purpose

`MaterialResolvedSedimentSettling2D.Advance` transfers suspended mass vertically into a separate, material-resolved bed-surface inventory. It uses each material's evidence-backed settling velocity and the water-column depth from the exact aligned shallow-water snapshot.

The substrate bed inventory and terrain revision are preserved exactly. The settled store is intentionally separate: V1 does not turn settled mass into substrate volume, pore volume, a stratigraphic layer, or a terrain-elevation change.

## Column closure

V1 assumes the suspended concentration is vertically uniform (well mixed) over a cell column and that water depth and settling velocity remain constant during the step. For a cell with depth (h), material settling velocity (w_s), and interval (Delta t), the downward settling flux is (w_s C). Since (M=C A h), the integrated settled mass is:

[
Delta M_s = M minleft(1,rac{w_sDelta t}{h}ight)
]

The cap prevents more mass settling than was suspended at interval start. A zero settling velocity transfers no mass. A missing settling-velocity measurement/reference is an error for any material that is present in suspension; the model does not infer it from a material name or grain-size label.

This is a kinematic, well-mixed-column closure. It is not a particle trajectory model and does not model vertical turbulent diffusion, hindered settling, flocculation, concentration stratification, bed resuspension, or a size distribution within one material identity.

## State and conservation

- Suspended and settled inventories retain the same material identities and exact immutable terrain revision.
- Every transfer debits suspension and credits the matching cell/material settled store by the same integrated mass in kg.
- The existing substrate bed inventory is preserved by object identity.
- The result returns new immutable suspended and settled inventories; input state is never mutated.
- The settled store contains mass only. No density/porosity conversion is performed here.

The local conservation check is the sum of all material-resolved suspended and settled masses before and after the step. The separate whole-bed mass-balance audit does not yet include this new surface-store component; callers must include it in their combined accounting until that audit is extended.

## Explicit limits

- Requires an exact terrain/hydrodynamics alignment and matching grid.
- Requires positive water depth wherever positive suspended mass exists.
- Requires an evidence-bearing settling velocity in m/s for every suspended material with positive mass.
- Assumes constant depth and settling velocity over the interval.
- No erosion, horizontal advection, bedload, resuspension, bed stratigraphy, deposit compaction, pore-water update, terrain mutation, or open-boundary exchange.
- No coefficient is invented to produce a visually pleasing deposit.

## Validation

Tests cover measured per-material settling velocities, material identity preservation, accumulation into a prior surface deposit, zero and full settling limits, closed-column suspended-plus-settled mass conservation, missing evidence rejection, dry-cell rejection, exact terrain-revision binding, and invalid timesteps.
