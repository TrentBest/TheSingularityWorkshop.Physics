# Physics Roadmap

This roadmap separates architecture from completed functionality. Items move to “implemented” only with code, tests, and documented scope.

The scale and capacity contract is defined in [Physics Across Scales](PHYSICS_ACROSS_SCALES.md). It distinguishes local interaction, active scenes, regions, persistent worlds, and timeline-scale simulation, and sets evidence gates for capacity claims. It is a design contract, not an implementation checklist.

## Stage 0 — Establish the domain

- [x] Create a dedicated Physics repository.
- [x] Define core/host boundaries and deterministic execution principles.
- [x] Map physics capability classes to the Workshop ontology.
- [x] Establish theory, provenance, and living-documentation contracts.
- [x] Confirm initial target framework (net8.0) and repository/package identity.
- [x] Add project, solution, CI, and baseline tests.

## Stage 0.5 — Broad physical territory and shared primitives

- [x] Map the full planned domain space, its major couplings, first usable slices, guardrails, and implementation status ([Physics Domain Map](PHYSICS_DOMAIN_MAP.md)).
- [ ] Define reusable quantity/state conventions, model provenance, boundary conditions, conservation diagnostics, and observation contracts across domains.
- [ ] Establish a tested minimum vertical slice for thermodynamics, hydrodynamics, materials, reactions, fields, and waves before deepening only one domain.
- [x] Add a reusable, tolerance-aware system-boundary energy balance diagnostic with signed residual evidence ([Energy Balance](ENERGY_BALANCE.md)).
- [x] Integrate the shared energy-balance diagnostic at the thermal-body boundary of the electrical-to-thermal coupling experiment.
- [x] Add a signed closed-pair sensible-energy audit to the two-body conduction experiment; it keeps internal transfer distinct from external supply/export.
- [ ] Use a bounded fire/combustion experiment as a cross-domain integration test after its prerequisite models exist; it is not a substitute for broader domain coverage.

The domain map is architecture, not implementation. `development` now contains bounded, independently tested slices across thermodynamics (including temperature-dependent heat capacity, one equilibrium phase transition, and two-body conduction), hydrodynamics (including rainfall input), materials/property evidence, and selected reaction/combustion accounting. These slices do not yet form a validated, generally coupled physical world; shared quantity/provenance/observation contracts and broader models remain open.

## Stage 1 — First executable proof: mechanics

- [x] Implement an initial renderer-independent, SI-unit constant-acceleration kernel with input validation.
- [x] Define explicit logical timestep for the initial mechanics kernel.
- [x] Implement a bounded analytical case: one-dimensional constant acceleration.
- [x] Test analytical outcomes, repeatability, invalid inputs, and unit consistency.
- [x] Generate a versioned JSON run record from actual experiment samples, with explicit units and repeat-serialization tests.
- [x] Add an instructional free-fall experiment whose recorded states drive a living SVG lesson; CI checks the displayed state labels against actual C# output ([apple free-fall lesson](experiments/apple-free-fall.md)).
- [ ] Add reference-data provenance, uncertainty/residual reporting, and an independently checkable validation record.

## Stage 1.5 — Multi-rate physical execution

- [x] Add a bounded logical-time ledger that separates committed current tick from requested target tick and preserves catch-up debt ([logical time ledger](LOGICAL_TIME_LEDGER.md)).
- [ ] Define a logical simulation heartbeat distinct from render-frame timing.
- [ ] Add an FSM_API adapter with one scheduler FSM per capability and explicit domain processing groups.
- [ ] Define elapsed-time, catch-up, and event-triggered wake-up policies per model.
- [ ] Add separate background and local/high-detail work where relevance requires it.
- [ ] Test cadence boundaries, delayed events, coupled-domain ordering, and conservation across handoffs.
- [ ] Measure cost and physical error against a finer-step reference before selecting default rates.

The scheduling contract is documented in [Process-group scheduling](PROCESS_GROUP_SCHEDULING.md). The ledger accounts for requested versus committed ticks but does not execute physics or schedule groups; those integration tasks remain incomplete until code and tests exist.

## Stage 1.6 — Prescribed kinematic actor motion

- [x] Define immutable, versioned prescribed root-motion trajectories with absolute logical-time and fixed-step evaluation.
- [x] Support constant-velocity and quintic smooth-step profiles with analytical speed/acceleration ceiling validation.
- [x] Expose analytical linear/angular velocity and acceleration observations, including explicit endpoint acceleration availability semantics.
- [x] Preserve requested-versus-achieved state, host-owned commits, deterministic arrival tolerances, and cancellation by retaining the last committed snapshot.
- [x] Provide a typed MicroBundle provider and a host-composition sample in Experiences using a synthetic no-contact path.
- [ ] Connect a production host/runtime bridge and authoritative world commit policy.
- [ ] Add collision-aware trajectory execution only after the deterministic world stepper and supported contact models are available.

See [Prescribed Kinematic Motion](PRESCRIBED_KINEMATIC_MOTION.md) and [Consumer-Driven Physics Roadmap](CONSUMER_DRIVEN_PHYSICS_ROADMAP.md). This capability prescribes root motion; it is not force-driven dynamics, gait, balance, contact, collision avoidance, or obstacle response.

## Stage 1.65 — Static-world swept-AABB movement response

- [x] Compose the continuous swept-AABB query with a separate stop-at-first-impact response for one axis-aligned visitor proxy against immutable static AABB obstacles.
- [x] Preserve requested-versus-achieved displacement and underlying collision evidence.
- [x] Return explicit unsupported outcomes for initial overlap, ambiguous corner normals, and simultaneous obstacle constraints rather than inventing depenetration or slide policy.
- [x] Expose the bounded response through typed MicroBundle 5205 and a deterministic Pages reference-fixture exhibit.
- [x] Add a bounded one-plane tangential slide: preserve the first-contact segment, project the remaining displacement onto that plane, and accept the tangent leg only after a second swept query proves it clear of other obstacles (MicroBundle 5206).
- [x] Add nearest coplanar static AABB top-face support observation with positive-area footprint overlap and caller-bounded vertical separation (MicroBundle 5207).
- [x] Add static support-polygon stability using the convex hull of clipped support patches, vertical centre-of-mass projection, and non-double-counted union area (MicroBundle 5208).
- [ ] Review the proposed exact-contact, revision/tick/velocity/gravity-aware instantaneous grounding observation contract ([proposal](INSTANTANEOUS_GROUNDING_OBSERVATION.md)); implementation is intentionally gated on review.
- [ ] Connect the response to a production host with caller-owned world-revision and logical-time commit semantics.

See [Swept-AABB Stop-at-Impact Movement Response](SWEPT_AABB_STOP_AT_IMPACT_RESPONSE.md) and [Swept-AABB Single-Plane Tangential Slide Response](SWEPT_AABB_SINGLE_PLANE_SLIDE_RESPONSE.md). This remains a bounded movement response, not a general character controller and not a collision-aware prescribed-trajectory host integration. Multi-plane/corner resolution, dynamic grounding state, frictional/dynamic balance, narrow gaps, step/ramp semantics, and production host commits remain open. Bundle 5208 establishes only static equilibrium feasibility under vertical gravity. The linked instantaneous-grounding document is a proposal for review, not an implemented capability.

## Stage 1.75 — Articulated mechanics integration

- [x] Define the proposed Physics-to-controller contract for achieved state, contact observations, constraint loads, structural failure, and topology ownership ([articulated mechanics contract](ARTICULATED_MECHANICS_CONTRACT.md)).
- [x] Add a bounded 1D compliant axial spring-damper and a first-crossing force-threshold monitor with step/time evidence ([spring-damper](AXIAL_SPRING_DAMPER.md), [threshold semantics](AXIAL_LINK_FAILURE.md)); this is an experiment, not a rigid articulated solver or material failure model.
- [x] Define finite `Vector3d`, normalized `Quaterniond`, metre-based `Pose3d`, and timestamped `RigidBodyState` with explicit coordinate-frame conventions.
- [x] Implement and test a bounded translational-only 3D distance spring-damper using body-origin separation and semi-implicit Euler ([spatial distance spring-damper](SPATIAL_DISTANCE_SPRING_DAMPER.md)); this is not a rigid joint or articulated solver.
- [x] Define a validated per-step `ContactObservation` contract with explicit optional force/impulse evidence ([contact observation](CONTACT_OBSERVATION.md)).
- [x] Detect bounded sphere-sphere contact geometry and resolve a single frictionless normal impulse ([sphere-sphere detection](SPHERE_SPHERE_CONTACT.md), [normal impulse response](CONTACT_IMPULSE_RESPONSE.md)).
- [x] Add a bounded single-contact angular normal impulse using body-local diagonal principal inertia.
- [x] Add a sequential single-contact Coulomb friction baseline with provenance-bearing material coefficients.
- [x] Add and validate the symmetric 3×3 contact-space effective-mass operator, including off-centre anisotropic cross-axis coupling.
- [x] Implement the first bounded single-contact static/dynamic friction-cone reference solve with deterministic projected-gradient convergence reporting and no snapshots on non-convergence ([implementation and validation ledger](COUPLED_SINGLE_CONTACT_FRICTION.md)); broader restitution-specific energy, conditioning, forced-failure, and performance validation remains open.
- [x] Add bounded single-contact positional stabilization, preserving velocity/orientation and requiring callers to recompute contacts ([positional correction](CONTACT_POSITIONAL_CORRECTION.md)).
- [x] Add a bounded semi-implicit free rigid-body reference integrator with fixed-step, logical-time, orientation, and repeat-run tests ([reference integrator](FREE_RIGID_BODY_INTEGRATOR.md)); contacts and constraints remain separate.
- [x] Emit per-step contact observations with stable body/contact identities and logical step/time.
- [ ] Compute articulated constraint reaction loads with declared temporal semantics.
- [ ] Define threshold semantics for peak/sustained loads versus impulse before structural failure depends on them.
- [ ] Validate a structural failure scenario without conflating failure detection, body-topology mutation, and injury.
- [ ] Add deterministic/replay and cross-package contract tests showing Gestures can consume Physics observations without a Physics-to-Gestures dependency.

This is the first Physics milestone directly shaped by Gestures' Stateful IK requirements. The 1D compliant-link experiment and threshold-state monitor remain separate. Spatial value/state contracts, a translational-only 3D compliant link, a contact-observation record, sphere-sphere narrowphase, single-contact angular normal impulse, sequential single-contact Coulomb friction, the 3×3 contact-space effective-mass operator, and bounded positional correction are implemented as separate narrow slices. The friction resolver remains sequential and is not a coupled friction-cone solve; the matrix is a mathematical primitive, not a production coupled resolver. These pieces do not form a general collision or articulated solver. The bounded free rigid-body reference integrator is implemented and tested, but it does not apply forces, detect collisions, resolve persistent contact manifolds, or enforce constraints. The first coupled single-contact friction-cone reference solver is now implemented; its acceptance ledger now includes initial angular-momentum and zero-restitution energy oracles; broader restitution-specific energy, conditioning, and forced-failure validation remains open. Simultaneous-contact solving, rigid-joint constraints/reaction loads, validated structural-failure behavior, and broader cross-package integration remain unimplemented. A bounded AABB sweep-and-prune broadphase exists and is tested; it returns candidate pairs and does not confirm collision.


## Stage 1.9 — Powered flight dynamics

- [x] Compose body-fixed throttle-controlled thrust, supplied world gravity, and quadratic drag relative to supplied wind into an auditable per-step force breakdown.
- [x] Advance translational state with the existing semi-implicit Euler reference integrator and preserve deterministic immutable snapshots.
- [x] Test thrust orientation, gravity, relative-airflow drag, wind-driven motion, repeatability, and invalid inputs.
- [x] Couple flight position to the spherical planetary atmosphere profile and derive radial gravity; caller-supplied local wind remains an explicit boundary condition.
- [ ] Replace caller-supplied wind with position/time-sampled planetary wind fields.
- [ ] Couple aerodynamic heating to vehicle thermal state with explicit energy accounting.
- [ ] Add variable-mass propulsion, lift/control surfaces, and attitude dynamics only with separately validated models.
- [ ] Validate descent and landing against analytical/reference cases before describing it as a complete planetary-entry simulation.

See [Powered Flight Dynamics Stepper](POWERED_FLIGHT_DYNAMICS_STEPPER.md). This is a bounded translational reference; it does not yet model lift, variable mass, atmospheric sampling, vehicle heating, or landing response.

## Stage 2 — Material identity and energy

- [ ] Define elements versus compounds, mixtures, and alloys.
- [ ] Add source/version/license provenance and valid property ranges.
- [x] Add a bounded lumped thermal-state contract with mass, absolute temperature, constant specific heat, reference temperature, and sensible-energy accounting ([first thermodynamics primitive](THERMODYNAMICS_FIRST_PRIMITIVE.md)).
- [x] Apply explicit net energy transfers for bounded heating/cooling while rejecting invalid properties, overflow, and states below absolute zero.
- [x] Add bounded piecewise-linear temperature-dependent heat capacity with integrated enthalpy and deterministic energy-to-temperature inversion ([temperature-dependent heat capacity](THERMODYNAMICS_TEMPERATURE_DEPENDENT_HEAT_CAPACITY.md)).
- [x] Compose variable-capacity enthalpy curves with two-body conduction, preserving property evidence and signed pair energy residuals ([variable-capacity thermal conduction](TEMPERATURE_DEPENDENT_THERMAL_CONDUCTION.md)).
- [x] Add one equilibrium solid/liquid phase-transition model with latent-heat accounting and focused tests ([phase change](THERMODYNAMICS_PHASE_CHANGE.md)).
- [x] Add signed pairwise Stefan-Boltzmann exchange between two large parallel diffuse-gray surfaces, with explicit unit-view-factor and transparent-gap assumptions ([thermal radiation exchange](THERMAL_RADIATION_EXCHANGE.md)).
- [ ] Add spatial temperature gradients, a spatial heat equation, pressure-dependent phase boundaries, and automatic conduction/phase-change coupling.

## Stage 3 — Coupled physical processes

- [x] Implement a deterministic, volume-accounted volcanic deposition primitive for a terrain height field ([geology model](GEOLOGY_VOLCANIC_TERRAIN.md)); tectonics, magma dynamics, cooling, and erosion remain future work.
- [x] Add an immutable, explicitly framed 2D terrain height field with bilinear queries, finite-difference normals, plane/ramp/bowl fixtures, and deterministic radial elevation editing ([terrain height field](TERRAIN_HEIGHT_FIELD_2D.md)); material-aware editing, operation provenance, chunking, and 3D coupling remain future work.
- [x] Add immutable, deterministically ordered read snapshots for sparse material voxel volumes, preserving grid geometry and caller-defined material samples without inventing unit/frame semantics ([3D material volume snapshots](SPARSE_MATERIAL_VOXEL_VOLUME_3D.md)); world/region metadata, provenance, durable revisions, and City interchange remain future work.

- [x] Add bounded two-body thermal conduction with explicit conductivity validity, area, path length, timestep, energy accounting, and an overshoot guard ([thermal conduction](experiments/thermal-conduction.md)).
- [x] Add a separate variable-capacity conduction path that applies equal-and-opposite energy to each body's integrated enthalpy curve and rejects unsupported range/equilibrium crossings ([contract](TEMPERATURE_DEPENDENT_THERMAL_CONDUCTION.md)).
- [ ] Add spatial heat transfer with explicit boundary conditions and validate it against finer-grid/reference solutions.
- [x] Add bounded hydrodynamics references with explicit stability and limitation notes: a 1D linear wave model and 2D shallow-water models over flat/fixed terrain beds, including wet-dry shorelines ([hydrodynamics demonstrator](HYDRODYNAMICS_WORLD_DEMONSTRATOR.md), [shallow-water scope](HYDRODYNAMICS_SHALLOW_WATER_2D.md)). Systematic grid-convergence studies, rainfall/runoff, obstacles, and boat coupling remain future work.
- [ ] Connect mechanics, material response, and measurements.
- [ ] Add deformation, fracture, and causal deconstruction in increments.

## Stage 4 — Reactive phenomena

- [ ] Add reaction-model contracts and explicit species/stoichiometry.
- [ ] Couple combustion with heat transfer and material/fuel state.
- [ ] Add gas transport and buoyancy only with a declared model.
- [ ] Model electrical heating/arc effects through energy transfer and supported ionization approximations.
- [ ] Validate ignition, propagation, extinction, and conservation within the declared scope.

## Stage 5 — Persistent universe & multiscale worlds

- [x] Define stable finite-grid addressing and deterministic coordinate/seed derivation; versioned generation parameters remain future work.
- [ ] Define persistent cell/region state, checkpoints, pending events, and leave/revisit reconciliation.
- [ ] Define observer-driven resolution tiers without making observation the source of physical truth.
- [ ] Define coarse/fine model interfaces and conservative handoff requirements.
- [ ] Preserve aggregate state while distant processes continue evolving and account for elapsed logical time on wake-up.
- [x] Implement AABB intersection/union/expansion, linear swept bounds, and deterministic sweep-and-prune candidate pairs with tests.
- [x] Add and validate a bounded sphere-only CPU world stepper with stable ordering, fixed-step integration, swept-AABB candidates, endpoint contact confirmation, isolated frictionless response, post-correction contact recomputation, per-step diagnostics, an executable JSON reference record, and a stage-separated benchmark baseline ([Deterministic CPU World Stepper](CPU_WORLD_STEPPER.md); [capability catalog](PHYSICS_CAPABILITY_CATALOG.md)).
- [ ] Test approach/leave/revisit scenarios and transitions that occur while unobserved.
- [ ] Measure computational cost against physical error, not visual quality alone.

## Stage 5.5 — Historical timelines & parallel realities

- [x] Define immutable timeline lineage metadata, validated root-to-target ancestry, checkpoint eligibility across shared history, and historical fork points.
- [x] Document the checkpoint/replay/branch contract and separate reality, timeline, and checkpoint identities.
- [x] Define immutable checkpoint envelopes with state payload digest and model/schema identity, plus validated checkpoint-relative event-history segments.
- [x] Define a validated replay route that checks checkpoint versions and splits timeline-owned intervals at historical fork boundaries.
- [x] Document deterministic replay versus true inverse-update semantics and optional extension boundaries ([deterministic history & extensions](DETERMINISTIC_HISTORY_AND_EXTENSIONS.md)).
- [x] Implement a model-driven single-segment replay executor that restores caller-owned model state through a checkpoint decoder, applies ordered events, and advances to a requested tick within the validated interval ([executor](../Physics/Universe/TimelineReplayExecutor.cs), [tests](../tests/TheSingularityWorkshop.Physics.Tests/TimelineReplayExecutorTests.cs)).
- [ ] Implement durable versioned authoritative-state checkpoint storage and ordered event/input history.
- [ ] Implement a concrete physics-world/solver reconstruction adapter with compatibility checks and independently verifiable state fidelity.
- [ ] Implement persistent reality identities and isolated mutable state across parallel realities.
- [ ] Test that post-fork changes remain isolated and parent history remains unchanged.
- [ ] Define and test a trace-based reverse-step capability that refuses unsupported non-reversible operations.
- [ ] Implement opt-in prediction and rollback/resimulation on isolated speculative branches.
- [ ] Measure storage/replay trade-offs for shared history, checkpoint frequency, and branch count.
- [ ] Define a versioned, portable shareable-moment manifest with bounded scrub windows, provenance, compatibility, integrity, and privacy rules.
- [ ] Implement moment capture/preview/scrubbing over validated replay execution; distinguish exact reconstruction from approximate fallback.
- [ ] Implement creator-controlled sharing and remix lineage without mutating source timelines; validate access control, attribution, retention, and deletion.
- [ ] Prototype a lightweight hosted moment flow and measure package size, reconstruction latency, and first-time recipient success before scaling hosting.

The initial lineage type is metadata only. Time travel and multiverse simulation are not complete until persistence, replay, isolation, and validation are implemented.

## Stage 6 — Singularity Laboratory

- [ ] Connect experiments to MicroBundles and FSM_COS composition.
- [ ] Generate explainers from model/run metadata.
- [ ] Bind SVG diagrams, plots, and controls to real model state.
- [ ] Expand into the laboratory's experiment catalog with clear accuracy labels.

## Release gate

No package release or publication occurs from this roadmap without explicit authorization. A capability or demo must not be marked complete merely because documentation describes it.

---

## Resources & Support

[Physics home](../README.md) · [FSM_API](https://github.com/TrentBest/FSM_API) · [Workshop ontology](https://github.com/TrentBest/TheSingularityWorkshop.Ontology) · [MicroBundleDomain](https://github.com/TrentBest/TheSingularityWorkshop.MicroBundleDomain) · [Issues](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues)

<p align="center">
  <img src="https://raw.githubusercontent.com/TrentBest/WebPage/development/TheSingularityWorkshop/wwwroot/Images/TheSingularityWorkshopLivingAvatar.svg" alt="The Singularity Workshop living avatar" width="200" />
</p>

<p align="center"><em>Build understanding. Make reality inspectable.</em><br/><strong>The Singularity Workshop</strong></p>

## Stage 2.1 — Airborne particulate fields (design / source-inventory gate)

- [ ] Define a versioned source and field observation with stable source/field IDs, model/configuration revision, logical tick/time, coordinate frame, explicit units, bounds, and provenance.
- [ ] Separate emission rate, airborne concentration/number density, local medium velocity, and deposited surface state.
- [ ] Choose and document the first bounded representation and transport terms (for example, advection, diffusion, settling, and/or deposition); explicitly exclude unimplemented terms.
- [ ] Add deterministic fixed-step CPU reference evolution and an analytical or independently checkable source-to-field fixture.
- [ ] Validate bounds, identity/order, invalid inputs, timestep progression, conservation/accounting where applicable, and identical-input repeatability.
- [ ] Expose a narrow consumer contract for Visualize #18/#35 without introducing renderer, GPU, GUI, browser, or host dependencies into Physics.

The current source inventory contains no airborne particulate emission, concentration, transport, settling, or deposition model. Existing rainfall forcing, surface-cell thermal conduction, and sparse solid/material voxel storage are adjacent primitives with different physical meanings; they must not be relabelled or silently repurposed. See [Physics issue #72](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/72). This stage is a plan, not an implemented capability.
