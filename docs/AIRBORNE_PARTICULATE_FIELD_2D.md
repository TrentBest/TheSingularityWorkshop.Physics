# Bounded Airborne Particulate Field 2D

**Status:** implemented primitive and deterministic CPU reference for fixed-cell source accumulation. This is the first source-to-field accounting slice for issue #72, not a plume-transport solver.

## Physical meaning

`AirborneParticulateField2D` stores particulate **mass concentration** in kilograms per cubic metre (kg/m³). It does not store rendered particle count, number density, opacity, or a species-independent visual intensity.

A `ParticulateEmissionSource2D` supplies a mass emission rate in kilograms per second (kg/s) and an explicit destination cell. During one fixed step:

\[
m_{i,\mathrm{emitted}} = \dot m_i \Delta t
\]

\[
C_j^{n+1} = C_j^n + \frac{\sum_{i\in j}m_{i,\mathrm{emitted}}}{V_{\mathrm{cell}}}
\]

where \(C_j\) is cell mass concentration and \(V_{\mathrm{cell}}\) is the declared cell volume in cubic metres. The stepper sorts sources by ordinal stable ID before accumulation so caller collection order does not define floating-point summation order.

## Declared state and identity

The field definition carries:
- stable field ID;
- caller-defined coordinate-frame ID;
- source configuration revision;
- 2D origin in metres;
- width and height in cells;
- cell width, height, and represented depth in metres;
- fixed logical step duration in seconds;
- finite, exclusive world-space upper bounds derived from origin, dimensions, and cell size.

The field state carries the model ID/revision, completed tick, elapsed physical time, immutable row-major concentrations, the deterministically ordered source IDs used in the last step, mass emitted in the last step, and cumulative emitted mass. Each call to `Advance` commits exactly one declared fixed step and returns a new immutable state. Invalid inputs and arithmetic overflow fail before a new state is returned.

## Deliberate first-model boundary

Implemented:
- bounded, cell-centred 2D field geometry with explicit represented cell depth;
- non-negative source mass rates and stable source identities;
- deterministic source-to-cell mass accumulation;
- fixed-step tick/time progression;
- per-cell kg/m³ observations and non-negative emitted-mass accounting;
- defensive snapshots and validation of dimensions, source addresses, rates, and finite arithmetic.

Not implemented:
- advection or local medium-velocity fields;
- diffusion or turbulent dispersion;
- gravitational settling, deposition, resuspension, or removal;
- particle-number density, size distributions, shape, species chemistry, or material-specific behavior;
- wind/airflow coupling, buoyancy, humidity, precipitation scavenging, or combustion coupling;
- open-boundary fluxes, moving grids, adaptive meshes, or a general conservation solver.

Because no transport or removal term exists, emitted mass remains in the field. The source-accounting identity is exact up to floating-point arithmetic:

\[
M_{\mathrm{field}}^{n+1}-M_{\mathrm{field}}^n
= \sum_i \dot m_i\Delta t
\]

This is a deliberately static source-accumulation baseline. It must not be presented as a dust cloud, plume, pollen drift, ash fall, or any other transported environmental phenomenon.

## Consumer boundary

- **Physics** owns this state and its mass accounting.
- **Visualize** may map concentrations to a clearly labelled visual approximation, but visual particle count, opacity, and GPU residency cannot alter this field.
- **Renderer** chooses observer-relative detail and cadence without changing physical state.
- **Hosts / GUI** supply source configuration and time scheduling; they do not replace the field's declared fixed step.

A consumer must retain the field/model/source revisions, coordinate frame, units, tick, and geometry when recording an observation. A display-only fixture must be labelled as such and must not be confused with this implemented source-accounting result.

## Medium-velocity observation contract

`ParticulateMediumVelocityField2D` now defines a separate, immutable cell-centred velocity observation on the particulate field's declared grid. It carries the shared field geometry and coordinate-frame identity, an independent velocity-source revision, a simulation tick, elapsed physical time, and row-major X/Y velocity components in metres per second (m/s).

The two component arrays contain exactly one finite value per cell. Creation validates their dimensions against the grid, rejects negative ticks and non-finite elapsed time, and copies the supplied values. Accessors use zero-based cell addresses; snapshot methods return defensive copies.

This is an observation contract, not a transport implementation. Source positions, source rates, and particulate concentration do not infer medium velocity. The type does not advance or mutate a particulate field, interpolate a flow, or model wind, turbulence, or boundary fluxes. Consumers must ensure the velocity source revision and tick are appropriate for the particulate observation they intend to interpret.

## Reproducible reference case

Use a 2 × 1 grid with cell dimensions 2 m × 1 m × 1 m, a fixed step of 0.5 s, and one source in cell (1, 0) emitting 0.4 kg/s.

- Emitted mass in the step: 0.4 kg/s × 0.5 s = 0.2 kg.
- Cell volume: 2 m³.
- Cell (1, 0) concentration increase: 0.2 kg / 2 m³ = 0.1 kg/m³.
- Cell (0, 0) concentration increase: 0 kg/m³.
- Cumulative emitted mass after the step: 0.2 kg.

The NUnit suite `AirborneParticulateField2DTests` covers this calculation, fixed-step progression, source-order repeatability, immutable snapshots, identity uniqueness, bounds, invalid rates, invalid geometry, and finite full-grid world-space extents.

## Next scientifically meaningful increments

1. **Conservative advection:** consume the implemented cell-centred medium-velocity observation and define an explicit reconstruction/interpolation rule for face-normal velocities. State face orientation and flux sign conventions before calculating transport.
2. **Boundary and stability contract:** make closed/no-flux and open/inflow/outflow boundaries explicit, account for signed boundary mass exchange, and enforce a documented CFL condition (reject an unstable step rather than silently clipping it).
3. **Conservation and positivity evidence:** test uniform-flow directionality, closed-domain mass conservation, open-boundary accounting, non-negative concentrations, deterministic repeatability, and analytical/reference cases. Keep source emission accounting separate from transport flux accounting.
4. **Diffusion:** add only with a declared coefficient, discretization, boundary treatment, and refinement/reference tests.
5. **Settling/deposition:** model as a separate mass transfer into a separately identified surface inventory, with mass balance across airborne and deposited stores.
6. **Species/material profiles:** add only when size, density, shape, and evidence-qualified parameters are represented explicitly.

The medium-velocity observation is implemented, but its independent source revision and tick are caller-supplied; consumers must ensure temporal correspondence with the particulate state. No velocity interpolation, face-flux reconstruction, transport, diffusion, settling, or deposition is implemented yet. Every increment must preserve the distinction between source emission, airborne concentration, medium velocity, transport/boundary exchange, and deposited surface state.
