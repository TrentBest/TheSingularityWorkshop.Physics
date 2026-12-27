# Material-Resolved Suspended-Sediment Advection 2D — V1

## Purpose

`MaterialResolvedSuspendedSedimentAdvection2D.Advance` is the first predictive sediment-transport step in the landscape-evolution chain. It advects suspended material through a closed, impermeable domain using an immutable shallow-water observation and returns a new material-resolved inventory plus the integrated face-transfer record.

This is a deliberately bounded first-order finite-volume model. It is not a claim that the shallow-water solver and sediment solver share the same numerical face fluxes.

## Face discharge and upwind transport

The input snapshot supplies cell-centred depth (h_i) and depth-averaged velocity ((u_i,v_i)). For an interior X face between cells (L) and (R), the signed depth-integrated discharge per unit face width is reconstructed as:

[
q_{x,f} = rac{h_L u_L + h_R u_R}{2}
]

For an interior Y face, the same reconstruction is applied to (h v). Multiplication by the physical face length gives signed water-volume flow (Q_f) in m³/s. Positive X/Y is from the lower row-major neighbour toward the higher neighbour. The sign chooses the upwind donor.

For donor cell (i), water volume is (V_i=h_iDelta xDelta y). The cell-integrated concentration of material (m) is:

[
C_{i,m} = rac{M_{i,m}}{V_i}
]

The first-order upwind integrated transfer through one face during (Delta t) is:

[
Delta M_{f,m} = M_{i,m}rac{|Q_f|Delta t}{V_i}
]

The same positive mass is debited from the donor and credited to the receiver. Material identity is preserved; the receiver's bed material does not relabel incoming sediment.

## Stability and positivity

The donor-cell water-volume Courant number is:

[
mathrm{CFL}_i = rac{Delta tsum_{finmathrm{out}(i)}|Q_f|}{V_i}
]

The step reports the maximum cell Courant number and rejects the entire operation when it exceeds the caller-declared limit. V1 defaults to 0.45; the supported caller range is (0 < mathrm{CFL}_{max} le 1). Donor budgets are then independently validated by the material-resolved transfer application against each material's interval-start mass. No partial inventory is committed on failure.

A dry cell containing positive suspended mass is rejected: a suspended concentration cannot be defined without water volume. A zero-depth cell has no advective carrying capacity.

## Grid and boundary contract

- The alignment must reference the exact terrain revision in the initial composed inventory and the exact immutable water snapshot used for transport.
- Grid dimensions and metre-based cell dimensions come from that aligned snapshot.
- Interior faces are reconstructed from adjacent cell-centred depth-integrated velocities.
- Domain-edge faces are impermeable. V1 therefore has no boundary sediment input or output.
- Non-square cells are supported; X-face and Y-face lengths are treated independently.
- Row-major storage is (i=y,W+x).

## Explicit limits

- First-order donor-cell advection only; no higher-order reconstruction, limiter, dispersion, turbulence closure, or particle-size-dependent transport velocity.
- The reconstructed face discharge is not the shallow-water solver's hydrostatic Riemann flux. This post-step consumes the snapshot's cell-centred velocity and depth and does not change the hydrodynamics solver.
- No erosion, bedload, settling, deposition, bed-volume change, porosity update, or terrain revision creation.
- No open-boundary sediment conditions in V1.
- No prediction of the water flow itself.
- No material is invented, removed, or relabelled to make a visually plausible channel.

## Validation

Focused tests cover positive and negative X transport, positive Y transport on non-square cells, per-material identity preservation, closed-domain suspended-mass conservation, donor Courant rejection, dry-cell rejection, and exact terrain-revision binding. The independent material-resolved mass-balance audit remains the whole-state conservation gate for later bed-exchange work.
