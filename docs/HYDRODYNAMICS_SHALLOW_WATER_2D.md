# Hydrodynamics: shallow-water basin and bathymetry

The flat-bed prototype and the terrain-aware increment are renderer-independent, depth-averaged two-dimensional shallow-water models on a regular rectangular grid. They advance water depth and depth-integrated horizontal momentum with finite-volume Rusanov fluxes and impermeable outer walls.

![Shallow-water model concepts: free surface, bed elevation, water depth, and cell-to-cell flux](images/shallow-water-concepts.svg)

*Conceptual schematic, not a solver snapshot. The actual model is depth-averaged 2D shallow water; see the tests and experiments below for executable evidence.*

## Bathymetric increment

`BathymetricShallowWaterBasin2D` accepts a cell-centered bed-elevation field as well as initial water depth. It reconstructs the left and right water depths at each face against the higher of the two bed elevations, evaluates the Rusanov flux on those reconstructed states, then applies side-specific hydrostatic pressure corrections. This hydrostatic reconstruction is designed to preserve a still lake with a constant free-surface elevation over uneven terrain.

## State and units

- Bed elevation and free-surface elevation: metres.
- Water depth (h): metres; depth-integrated momenta (hu,hv): square metres per second.
- Cell dimensions: metres; time step: seconds; gravity: metres per second squared.
- Water volume: sum of cell depths multiplied by cell area, in cubic metres.
- Fixed-step stability guard: (Delta t sum_d (|u_d|+sqrt{gh})/Delta x_d le 0.45).

## Rules of the physical model

1. **Gravity-driven redistribution:** for a non-static water state, gravity and pressure gradients must be allowed to develop flow. Terrain elevation matters, but flow direction is not decided by bed slope alone: the relevant driving state includes the free-surface elevation (bed plus water depth), momentum, and boundary conditions.
2. **Water reaches lower terrain when the state permits it:** an initially wet upper region beside a lower, dry region must be able to wet the lower region over time. A level free surface at rest over uneven terrain is the essential counterexample: the solver must not invent flow downhill when hydrostatic pressure balances the bed.
3. **Conservation:** in a closed basin with impermeable walls and no sources or sinks, internal face fluxes redistribute water but must not create or destroy total water volume beyond documented floating-point tolerance.
4. **Wet/dry validity:** depth must remain finite and non-negative; dry cells have zero sampled depth-averaged velocity and zero stored momentum.
5. **Bulk representation must preserve the rules:** precipitation is currently represented by a cell-centred rainfall-rate field and applied as a depth source. A cell-based or GPU implementation may approximate the collective effect of many drops, but must not change the governing rules simply to make a visual effect. Source volume, momentum input, infiltration, and runoff routing must be separately accounted for.
6. **Normals are evidence about geometry, not a complete flow solver:** terrain/surface normals can describe local orientation and support impact/runoff models. They do not replace free-surface gradients, pressure, momentum, or material behavior. A raindrop's impact response should be a source term in the bulk model, not an invented per-drop trajectory when individual drops are not being represented.

These are behavioral invariants, not a claim that the current solver models individual rain impacts, splashes, infiltration, or all runoff regimes.

## Numerical guardrails and current evidence

- Outer faces impose zero normal mass flux and hydrostatic pressure flux.
- The terrain-aware model rejects non-finite bed elevations and invalid initial depths.
- Each step builds a candidate state and commits only after all cells pass finite, non-negative-depth checks.
- Automated tests cover still-water equilibrium over an uneven bed, evolution of a free-surface disturbance over terrain, closed-basin water-volume conservation, defensive snapshots, still water against a dry shoreline, a one-step wetting front, and multi-step downhill wetting over an inclined bed.
- `ApplyRainfall` adds `rate × duration` to each matching cell's water depth, adds no horizontal momentum, and does not advance solver time or step count. The typed `IBathymetricShallowWater2DProvider` MicroBundle contract exposes this operation directly, so a composition host can apply the same source-splitting operation without reaching around the provider to mutate solver state. The caller owns source duration and ordering relative to `Advance()`; this is an explicit source-splitting choice, not an automatic rainfall clock.
- Rainfall tests cover per-cell depth changes, total added water volume, wetting of dry cells, deterministic replay, grid mismatch, invalid input, large and near-boundary CFL rejection without partial depth mutation; constructor tests exercise both sides of the configured CFL limit. The repeated-rain test interleaves source application and solver steps, so its source interval is explicit.
- The flat-bed solver's tests additionally cover disturbance propagation, repeatability, and CFL rejection.

## Reproducible rainfall experiment

The [rainfall accumulation run](experiments/hydrodynamics-rainfall.md) executes the real bathymetric basin for 60 seconds under a localized rainfall patch. It records actual per-cell depth snapshots and verifies that the final closed-basin volume matches the rainfall input. Physics CI uploads the source-pinned JSON run record for downstream consumers. This validates source/volume accounting for the declared scenario; it does not validate infiltration, drainage, runoff routing, or spatial convergence.

## Wet/dry shoreline increment

The terrain-aware model accepts zero depth for dry cells. Dry-cell velocity samples return zero, dry cells carry no momentum, and hydrostatic reconstruction supports a still free surface terminating against bed elevations above that surface. Tests check that a lake at rest remains balanced with a dry shoreline, and that water can advance into initially dry cells while keeping depths finite and non-negative and conserving total water volume. The inclined-bed test checks that a wet upper region loses water while an initially dry, lower-elevation cell becomes wet across multiple time steps.

This is initial wetting-front evidence, not yet a claim of validated wetting fronts under energetic transients, realistic rainfall, or a full river/lake model.

## Explicit limitations

The terrain-aware model has a basic precipitation depth source, but does not yet implement rainfall momentum, infiltration, runoff routing/loss, friction, obstacles, buildings, boats, moving terrain, erosion, sediment transport, open boundaries, breaking-wave physics, or three-dimensional flow. The terrain field is fixed during a run. Rusanov fluxes are robust but diffusive; grid-refinement and convergence evidence is still required before making stronger accuracy claims. This increment is a coupled numerical foundation, not a complete world or ocean simulator.

## Moving objects, impact, and observation-driven presentation

The current solver does **not** yet couple moving rigid bodies to the water. In particular, it does not calculate object displacement, impact momentum transfer, buoyancy, shape-dependent drag, angular response from fluid forces, or a body's final resting location in the basin. The existing rigid-body state/integrator primitives are separate and do not supply those interactions.

A physically meaningful thrown-object experiment must treat the body and water as coupled systems. The object's trajectory is affected by fluid forces; the fluid receives the corresponding exchange; the object's occupied volume changes the available water volume; and shape/orientation affect the wetted and projected geometry. A falling-body animation layered over a water shader is not evidence of any of those interactions.

The proposed next increment is tracked in [issue #75](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/75). Its first step is a written coupling contract for the limits of a depth-averaged 2D basin, followed by a controlled impact case with explicit displacement, momentum, and energy accounting. Shape comparisons, drag/buoyancy, and more complex free-surface effects must follow only when their equations, parameters, and validation evidence are defined.

**Presentation is a separate budget.** Physics remains authoritative for fluid/body state and conservation. Visualize may consume that state to build derived representations. Renderer may prioritize high-frequency ripples, overlapping wave detail, spray, and reflections around the player's observed region, while reducing distant or peripheral presentation work. Such view-dependent level of detail must not silently coarsen, freeze, or otherwise change the authoritative Physics state. If a lower-cost simulation representation is ever introduced, its approximation error and conservation behavior must be explicit and validated as Physics—not disguised as a rendering optimization.
