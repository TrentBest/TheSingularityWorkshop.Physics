# Bounded Airborne Particulate Field 2D

**Status:** implemented deterministic CPU reference for fixed-cell source accumulation and closed-boundary donor-cell advection. This is a bounded 2D transport primitive, not a complete environmental plume solver.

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

The field state carries the model ID/revision, completed tick, elapsed physical time, immutable row-major concentrations, the deterministically ordered source IDs used in the last step, mass emitted in the last step, and cumulative emitted mass. Each call to `Advance` or `Transport` commits exactly one declared fixed step and returns a new immutable state. `Advance` records emitted mass; `Transport` records zero emitted mass and redistributes existing concentration. Invalid inputs and arithmetic overflow fail before a new state is returned.

## Implemented transport boundary

Implemented:
- bounded, cell-centred 2D field geometry with explicit represented cell depth;
- non-negative source mass rates and stable source identities;
- deterministic source-to-cell mass accumulation;
- fixed-step tick/time progression;
- conservative internal-face advection using arithmetic-mean face-normal velocity reconstruction and donor-cell upwinding;
- impermeable outer boundaries (zero normal mass flux);
- per-cell outgoing Courant-sum validation, rejecting values greater than one;
- per-cell kg/m³ observations and non-negative emitted-mass accounting;
- defensive snapshots and validation of dimensions, source addresses, rates, and finite arithmetic.

Not implemented:
- diffusion or turbulent dispersion;
- gravitational settling, deposition, resuspension, or removal;
- particle-number density, size distributions, shape, species chemistry, or material-specific behavior;
- wind/airflow coupling, buoyancy, humidity, precipitation scavenging, or combustion coupling;
- open-boundary fluxes, moving grids, adaptive meshes, or a general conservation solver.

Because the outer boundary is impermeable and no removal term exists, transport alone preserves airborne mass. For an `Advance` step, the source-accounting identity is exact up to floating-point arithmetic:

\[
M_{\mathrm{field}}^{n+1}-M_{\mathrm{field}}^n
= \sum_i \dot m_i\Delta t
\]

The Transport operation advances exactly one fixed step, emits no mass, preserves cumulative emitted-mass accounting, and clears the last-step source list. It requires the velocity observation's complete field definition and tick to match the current particulate state. Internal X faces point toward increasing X; internal Y faces point toward increasing Y. Positive face velocity transports mass from the lower-index cell to the higher-index cell. Arithmetic means of adjacent cell-centred normal components define internal face velocities, using a half-sum that avoids overflowing the intermediate addition for large finite inputs. The outer grid faces are impermeable.

For an internal X face, the donor-cell concentration transfer is |u_f| Δt C_donor / Δx; for Y it is |v_f| Δt C_donor / Δy. This is the finite-volume flux F = u_f C_donor A_f integrated over the step and divided by equal cell volume. Each cell's sum of outgoing face Courant fractions must be at most one. Unstable steps are rejected, never clipped. With closed boundaries, internal transfers are equal and opposite, so total airborne mass is conserved up to floating-point arithmetic. Negative or non-finite concentrations fail the step.

This is a bounded advection reference, not a dust/ash/pollen prediction: velocity remains caller-supplied and its physical provenance is external. The model does not generate airflow or infer it from particulate sources.

## Consumer boundary

- **Physics** owns this state and its mass accounting.
- **Visualize** may map concentrations to a clearly labelled visual approximation, but visual particle count, opacity, and GPU residency cannot alter this field.
- **Renderer** chooses observer-relative detail and cadence without changing physical state.
- **Hosts / GUI** supply source configuration and time scheduling; they do not replace the field's declared fixed step.

A consumer must retain the field/model/source revisions, coordinate frame, units, tick, and geometry when recording an observation. A display-only fixture must be labelled as such and must not be confused with this implemented source-accounting result.

## Medium-velocity observation contract

`ParticulateMediumVelocityField2D` now defines a separate, immutable cell-centred velocity observation on the particulate field's declared grid. It carries the shared field geometry and coordinate-frame identity, an independent velocity-source revision, a simulation tick, elapsed physical time, and row-major X/Y velocity components in metres per second (m/s).

The two component arrays contain exactly one finite value per cell. Creation validates their dimensions against the grid, rejects negative ticks and non-finite elapsed time, and copies the supplied values. Accessors use zero-based cell addresses; snapshot methods return defensive copies.

This is an observation contract, not an airflow model. Source positions, source rates, and particulate concentration do not infer medium velocity. AirborneParticulateField2D.Transport consumes the observation only after requiring an exact field-definition and tick match; it reconstructs internal face velocities by arithmetic averaging adjacent cell-centred normal components. Consumers remain responsible for the physical provenance and temporal suitability of the supplied velocity revision.

## Reproducible reference case

Use a 2 × 1 grid with cell dimensions 2 m × 1 m × 1 m, a fixed step of 0.5 s, and one source in cell (1, 0) emitting 0.4 kg/s.

- Emitted mass in the step: 0.4 kg/s × 0.5 s = 0.2 kg.
- Cell volume: 2 m³.
- Cell (1, 0) concentration increase: 0.2 kg / 2 m³ = 0.1 kg/m³.
- Cell (0, 0) concentration increase: 0 kg/m³.
- Cumulative emitted mass after the step: 0.2 kg.

The NUnit suites `AirborneParticulateField2DTests` and `AirborneParticulateTransport2DTests` cover this calculation, fixed-step progression, source-order repeatability, immutable snapshots, identity uniqueness, bounds, invalid rates, invalid geometry, finite grid extents, positive X/Y and negative X transport direction, closed-domain conservation, deterministic transport, tick/grid matching, CFL rejection (including the combined two-dimensional outgoing bound), and rejection of large finite face flows that violate the bound.

## Reproducible source-to-transport run record

The `AirborneParticulateRunRecordGenerator` project executes the actual C# field and transport APIs and serializes the initial, post-emission, and post-advection states. The Physics Build and Tests workflow validates this record against the analytical reference values below and uploads it as the `airborne-particulate-2d-run-record` artifact. Its provenance records the exact Physics source revision used by that workflow run. This is a generated CI artifact, not a checked-in fixture or a browser-side solver.

The bounded reference scenario uses a 2 × 1 grid with 2 m × 1 m × 1 m cells, a 0.25 s fixed step, one source in cell (0, 0) emitting 4 kg/s, and a caller-supplied uniform X velocity of 1 m/s at tick 1.

1. The source emits 4 kg/s × 0.25 s = 1 kg into the first cell. Its 2 m³ volume therefore has 0.5 kg/m³ concentration.
2. The internal-face Courant fraction is 1 m/s × 0.25 s ÷ 2 m = 0.125.
3. Donor-cell transport transfers 0.125 × 0.5 = 0.0625 kg/m³ from the first cell to the second.
4. The resulting concentrations are [0.4375, 0.0625] kg/m³. Their sum multiplied by the 2 m³ cell volume is 1 kg.
5. The transport step emits no mass; cumulative source-emission accounting remains 1 kg and the closed-boundary airborne-mass residual is zero within the declared floating-point tolerance.

The velocity is an explicit input observation, not airflow generated by this scenario. The exhibit can truthfully show a conserved concentration field moving across a cell face; it must not portray a calibrated dust/pollen/ash plume, settling, deposition, or individual physical particles.

## Next scientifically meaningful increments

1. **Open boundaries:** add explicit inflow/outflow boundary states, signed boundary mass exchange, and auditable boundary provenance. Do not silently convert the current closed-wall condition.
2. **Velocity reconstruction quality:** compare arithmetic cell-centre averaging with higher-order or face-native observations only when an explicit input contract and analytical tests justify it.
3. **Diffusion:** add only with a declared coefficient, discretization, boundary treatment, positivity/stability conditions, and refinement/reference tests.
4. **Settling/deposition:** model as a separate mass transfer into a separately identified surface inventory, with mass balance across airborne and deposited stores.
5. **Species/material profiles:** add only when size, density, shape, and evidence-qualified parameters are represented explicitly.

The current donor-cell CFL bound is the sum of outgoing internal-face Courant fractions for each cell; external faces contribute zero because they are impermeable. The medium-velocity observation's independent source revision and tick are caller supplied; exact tick equality is enforced, but physical correspondence and provenance remain consumer responsibilities. No open-boundary exchange, diffusion, settling, deposition, or species-specific behavior is implemented.
