![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg)

# ✳️ 00 The Singularity Workshop — Physics

<!-- SURPS:PARTICIPATION:START -->
[![SURPS participation and sourcebooks](docs/assets/badges/surps-participation.svg)](docs/books/index.md)
<!-- SURPS:PARTICIPATION:END -->

[![Build Status](https://img.shields.io/github/actions/workflow/status/TrentBest/TheSingularityWorkshop.Physics/build.yml?branch=development&style=flat-square&logo=github)](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/workflows/build.yml)
[![Physics Pages build](https://img.shields.io/github/actions/workflow/status/TrentBest/TheSingularityWorkshop.Physics/physics-pages.yml?branch=development&style=flat-square&logo=github&label=Pages%20build)](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/workflows/physics-pages.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg?style=flat-square)](LICENSE)

[![Sith Policy](assets/sith-policy.svg)](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/workflows/sith-policy.yml)
**Physics is the study of what changes, why it changes, and what must follow.** This package is the Workshop's foundation for deterministic, composable physical models—so experiments, simulations, and eventually entire worlds share explainable rules rather than disconnected visual effects.

<p align="center"><strong>What → Why → How → Observe → Explain</strong></p>

![Physics paradigm: same reality, a different way to build it](docs/images/physics-paradigm.svg)

**Contributor onboarding:** [Hydrodynamics implementation guide for AI contributors](HydrodynamicsLLM.md) · [Numerical validation playbook](docs/NUMERICAL_VALIDATION.md)

**Deterministic noise:** [Squirrel3 Physics-owned contract](docs/SQUIRREL3_DOMAIN.md) · [separate SquirrelNoise5 1D implementation and evidence gates](docs/SQUIRRELNOISE5_DOMAIN.md) · [First-person Squirrel3 Proving Ground](site/squirrel3.html) · [Deterministic stream-versus-key guide](docs/DETERMINISTIC_RANDOMNESS.md). Squirrel3 follows Squirrel Eiserloh's 2017 GDC *Noise-Based RNG* session; SquirrelNoise5 is attributed to his separately published CC BY 3.0 US reference.

**Explore:** [Evidence-led Gallery](docs/GALLERY.md) · [Lenny and raWWar consumer-driven Physics roadmap](docs/CONSUMER_DRIVEN_PHYSICS_ROADMAP.md) · [Personal vault treasure-body Physics request #82](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/82) · [Cross-repository coordination log](docs/COORDINATION.md) · [Operation Sith branch reconciliation](docs/OPERATION_SITH_BRANCH_RECONCILIATION.md)

**Enter the living Physics site:** [Worlds in Motion integrated showcase (development candidate)](site/worlds-in-motion.html) · [Squirrel3 first-person proving ground](site/squirrel3.html) · [first Pages client](site/README.md) · [FSM-driven Pages architecture](docs/PHYSICS_PAGES_EXPERIENCE.md) · [implementation issue #53](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/53) — the Physics Observatory includes a five-beat arrival, source-backed atlas, projectile/terrain/acoustic/electrical/particulate/coupled-contact/combustion evidence, collision and movement laboratories, material evidence, and the separate Squirrel3/SquirrelNoise5 proving ground. Worlds in Motion is a record-driven perspective-stage prototype with interactive evidence controls; it is not a live solver or Renderer/Visualize integration. Pages CI validates the candidate; publication is delegated to CiAi only after an explicit manual dispatch on development with `deploy=true`.

**Environmental particulate field:** [bounded 2D airborne particulate reference](docs/AIRBORNE_PARTICULATE_FIELD_2D.md) — explicit kg/s sources, kg/m³ cell observations, and a separate revisioned cell-centred medium-velocity observation in m/s. The current CPU reference implements deterministic source accumulation plus conservative, closed-boundary donor-cell advection with exact grid/tick matching and a combined per-cell 2D CFL limit. Diffusion, turbulent dispersion, settling, deposition, resuspension, open-boundary exchange, generated airflow, and species-specific behavior remain unimplemented.

**Celestial mechanics:** [Newtonian gravity field and first fixed-step N-body integrator, units, limits, and validation gates](docs/CELESTIAL_MECHANICS_FOUNDATION.md) · [gravity-field evaluator](Physics/Astronomy/NewtonianGravityField.cs) · [orbital state](Physics/Astronomy/OrbitalBodyState.cs) · [velocity-Verlet stepper](Physics/Astronomy/NewtonianNBodyStepper.cs)

**Procedural data proof:** [seeded 2D point-set API](Physics/Spatial/SeededPointSet2d.cs) · [Mandelbrot escape-time sampler](Physics/Spatial/MandelbrotEscapeTime2d.cs) · [run-record exporter sample](samples/SeededPointSet2dExport/README.md) · [procedural geometry and fractal data contract](docs/PROCEDURAL_GEOMETRY_AND_FRACTAL_DATA.md)

**Particle and nuclear physics:** [particle, nuclear, and collider physics domain map](docs/PARTICLE_NUCLEAR_AND_COLLIDER_PHYSICS.md) · [implementation roadmap #43](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/43) · [mathematics implementation roadmap #42](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/42)

**Terrain and geological query evidence:** [2D terrain elevation queries](docs/TERRAIN_ELEVATION_QUERY_EVIDENCE_2D.md) and [3D revision-bound material/provenance queries](docs/GEOLOGICAL_VOXEL_QUERY_EVIDENCE_3D.md) expose exact-revision observations with explicit unsupported/invalid outcomes; neither treats missing sparse samples as empty space or material IDs as physical properties.

**Real-world terrain evidence:** [Donner Summit 3DEP fixture](docs/DONNER_SUMMIT_3DEP_TERRAIN_FIXTURE.md) records the first source-backed USGS elevation grid normalized into the existing Physics `TerrainHeightField2D` contract, with EPSG:26910 and explicit unresolved vertical-datum status.

**Terrain evolution foundation:** [evidence-backed bed-material properties v1](docs/BED_MATERIAL_PROPERTIES_2D_V1.md) preserves unknown density, porosity, grain-size, critical-shear, erodibility, and settling parameters as unknown; every supplied value carries explicit units and evidence provenance. This is a material-definition contract only—not yet an erosion, sediment-transport, deposition, or weathering solver.

**Sediment inventory foundation:** [revision-bound per-cell bed and suspended-sediment inventory v1](docs/BED_SEDIMENT_INVENTORY_2D_V1.md) keeps bed solid volume, pore volume, erodible solid volume, and suspended sediment mass separate, aligned to an exact metre-based terrain revision. It is an immutable inventory only; it does not yet perform erosion, transport, deposition, or terrain mutation.

**Sediment conservation foundation:** [sediment mass balance v1](docs/SEDIMENT_MASS_BALANCE_2D_V1.md) independently audits bed-solid mass (using evidence-backed density) plus suspended sediment, with explicit integrated boundary imports/exports and a caller-declared residual tolerance. Pore volume is excluded; the audit reports imbalance without correcting it.

**Whole-state sediment conservation:** [bed, suspension, and settled surface mass balance v1](docs/MATERIAL_RESOLVED_SEDIMENT_SURFACE_MASS_BALANCE_2D_V1.md) audits the new settled-surface store alongside bed solids and suspended fractions, preserving explicit boundary exchange and evidence-backed density identity without repairing residuals.

**Material-resolved sediment settling:** [well-mixed-column settling v1](docs/MATERIAL_RESOLVED_SUSPENDED_SEDIMENT_SETTLING_2D_V1.md) uses evidence-backed per-material settling velocities to conservatively move suspended mass into a separate surface-deposit inventory. It preserves substrate and terrain state; it does not infer deposit thickness or alter elevation.

**Settled sediment layer geometry:** [mass-to-volume and cell-average deposit thickness v1](docs/SETTLED_SEDIMENT_LAYER_GEOMETRY_2D_V1.md) converts settled mass using evidence-backed solid density and porosity, preserving per-material solid/pore/bulk volumes. It is a read-only geometric projection, not a terrain mutation or compaction model. The follow-on [revisioned terrain-deposition candidate v1](docs/SETTLED_SEDIMENT_TERRAIN_DEPOSITION_2D_V1.md) maps cell bulk thickness onto a positive-up terrain snapshot, records mass/volume and event provenance, and waits for explicit optimistic revision-store commit.

**Terrain / hydrodynamics alignment:** [explicit grid-alignment contract v1](docs/TERRAIN_HYDRODYNAMICS_GRID_ALIGNMENT_2D_V1.md) binds an immutable shallow-water snapshot to an exact terrain revision using declared frame/datum conventions, integer cell offsets, exact spacing, and bed-elevation checks. Rotated/reprojected grids remain unsupported rather than silently approximated. The separate [quasi-static moving-bed rebase contract v1](docs/MOVING_BED_SHALLOW_WATER_REBASE_2D_V1_DESIGN.md) builds a candidate water state for a target terrain revision, conserves basin water volume by solving a common hydrostatic level for spatial bed changes, preserves cell momentum where wet, rejects stranded momentum and CFL violations, and creates a new fixed-bed solver without mutating the source. This is an instantaneous equilibrium remap—not transient moving-bed flow, erosion, or sediment exchange.

**Geological revision interchange:** [versioned geology-specific voxel revision format](docs/schemas/geological-voxel-volume-revision.v1.schema.json) preserves per-voxel layer/material/formation-event provenance, optional complete coverage, and parent/event lineage while leaving the generic sparse-volume v1 format unchanged. The [geological history package](docs/schemas/geological-voxel-volume-history.v1.schema.json) now packages a complete contiguous root-to-head chain and validates dataset continuity, unique revision identities, and every adjacent parent/event link. [`GeologicalVoxelRevisionDiff3d`](Physics/Geology/GeologicalVoxelRevisionDiff3d.cs) compares compatible snapshots and reports deterministic added, removed, material-changed, and provenance-changed voxel addresses, with coverage changes kept separate; see [query and persistence evidence](docs/GEOLOGICAL_VOXEL_QUERY_EVIDENCE_3D.md).

**Construction simulation integration:** [ConstructorBots Physics consumer contract](docs/CONSTRUCTORBOTS_PHYSICS_CONSUMER_CONTRACT.md) defines how construction archetypes reference Physics-owned material identities, versioned property profiles, sourced properties, composition, terrain, and atmospheric conditions—including explicit handling of fictional materials without presenting invented values as measured science. `MaterialPropertyProfile` now validates and groups condition-qualified facts for one material-definition version; it does not supply a material database or behavior solver.

**Brush-filament mechanics evidence:** [WYTEX 6.12 sourced candidate profile](docs/BRISTLE_MATERIAL_EVIDENCE.md) records manufacturer-reported Nylon 6.12 modulus/geometry conditions and the explicit limits of the circular-section approximation; [`CircularBristleCantilever`](Physics/Mechanics/CircularBristleSection.cs) plus the [integration test](tests/TheSingularityWorkshop.Physics.Tests/CircularBristleCantileverIntegrationTests.cs) compose that evidence into a bounded single-filament static analytical candidate. This is not a calibrated brush model, a reusable real-material profile import, or a paint-transfer solver.

**SURPS collaboration standard:** [canonical participation standard](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/blob/development/docs/repository-participation.md) · [Physics implementation guide](docs/SURPS_PARTICIPATION_CONTRACT.md) · [central rulebook map](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/blob/development/docs/rulebook-backlog/index.md) · [machine-readable registry](https://github.com/TrentBest/TheSingularityWorkshop.SingularityUniversalRoleplayingSystem/blob/development/.surps/rulebook-backlog.json)

**SURPS sourcebooks:** [Physics sourcebook catalogue](docs/books/index.md) · [Power and Industrial Systems — LOD 1](docs/books/power-and-industrial-systems.md) · [sourcebook implementation issue #61](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/61)

**Explore the knowledge graph:** [physics and mathematics branch atlas](docs/PHYSICS_BRANCH_ATLAS.md) ·  [equations, derivations, and scientific experiences](docs/EQUATIONS_DERIVATIONS_AND_SCIENTIFIC_EXPERIENCES.md) · [composable models, solvers, and experiences](docs/COMPOSABLE_PHYSICS_MODELS_SOLVERS_EXPERIENCES.md) · [mathematics domain map](docs/MATHEMATICS_DOMAIN_MAP.md) · [GPU computation readiness](docs/GPU_COMPUTATION_READINESS.md)

**Model railway:** [HO electric locomotive motion, wheel adhesion, motor power, grade and consist evidence](docs/HO_ELECTRIC_TRAIN_PHYSICS_V1.md) · [track-local coordinate frame contract](docs/TRACK_LOCAL_FRAME_V1.md) · [reduced-order wheel/rail rolling contact](docs/WHEEL_RAIL_ROLLING_CONTACT_V1.md) · [Physics implementation issue #87](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/87) — the first reduced-order HO electric train stepper advances route distance from calculated force and fixed time; track geometry is not a movement spline. A four-wheel, two-axle bogie geometry candidate is defined in [paired bogie wheelset geometry](docs/PAIRED_BOGIE_WHEELSET_GEOMETRY_V1.md), immutable ordered wheel/rail cross-section polylines are defined in [wheel/rail cross-section profiles](docs/WHEEL_RAIL_CROSS_SECTION_PROFILE_V1.md), rigid datum/roll transforms are defined in [wheel/rail profile placement](docs/WHEEL_RAIL_PROFILE_PLACEMENT_V1.md), and a 2D open-boundary gap/intersection query is defined in [wheel/rail profile boundary query](docs/WHEEL_RAIL_PROFILE_BOUNDARY_QUERY_V1.md), and the conservative [contact-normal evidence contract](docs/WHEEL_RAIL_CONTACT_NORMAL_EVIDENCE_V1.md). The normal estimator reports a directed gap direction when measured separation is nonzero within tolerance; at zero gap it reports only an unoriented axis for parallel segments without an interior corner witness, otherwise ambiguity. It does not infer the material-facing side or a force. Filled-solid penetration, contact patches, load distribution, couplers, derailment, collisions and deformation remain future validated slices.

**See the difference in evidence:** [explore the inclined-plane experiment](docs/experiments/inclined-plane.md) · [inspect computed rainfall accumulation](docs/experiments/hydrodynamics-rainfall.md) · [watch scale change live](docs/SCALE_FACTOR_LIVING.md) · [watch the apple fall](docs/experiments/apple-free-fall.md) · [compare falling with and without air resistance](docs/experiments/falling-body-drag.md) · [compare moving-train observers](docs/experiments/moving-train-projectile.md) · [inspect a recorded 3D trajectory](docs/experiments/projectile-trajectory.md) · [watch a contact impulse change velocity](docs/experiments/contact-impulse.md) · [watch heat transfer](docs/experiments/thermal-conduction.md) · [fixed-temperature thermal boundary exchange](docs/FIXED_TEMPERATURE_THERMAL_BOUNDARY.md) · [temperature-dependent heat capacity](docs/THERMODYNAMICS_TEMPERATURE_DEPENDENT_HEAT_CAPACITY.md) · [equilibrium phase change](docs/THERMODYNAMICS_PHASE_CHANGE.md) · [see spring forces reverse](docs/SPATIAL_DISTANCE_SPRING_DAMPER.md) · [see multi-rate scheduling](docs/PROCESS_GROUP_SCHEDULING.md) · [understand deterministic randomness](docs/DETERMINISTIC_RANDOMNESS.md) · [check implemented capabilities](docs/PHYSICS_CAPABILITY_CATALOG.md)

**Hear a reference source:** this CC0 browser sample demonstrates the audible documentation path; it is not generated by our Physics solver. The [reproducible acoustic observation](docs/experiments/acoustic-observation.md) visualizes actual source-to-listener calculations, and the [controlled distance sweep](docs/experiments/acoustic-distance-sweep.md) compares four listener positions against the same source. The [first-order room-reflection experiment](docs/experiments/first-order-room-reflection.md) records a reproducible direct-path baseline and one computed reflected path from a bounded rectangular room model, with an SVG generated from the same run. These outputs are analytical metadata, not synthesized audio or a combined room response. The [acoustic world model](docs/ACOUSTIC_WORLD_MODEL.md) and [living acoustics plan](docs/ACOUSTIC_LIVING_DEMO.md) document the current boundary.

<audio controls preload="none" aria-label="Reference audio sample: not generated by the Physics solver">
  <source src="https://interactive-examples.mdn.mozilla.net/media/cc0-audio/t-rex-roar.mp3" type="audio/mpeg" />
  Your browser may not support embedded audio. <a href="https://interactive-examples.mdn.mozilla.net/media/cc0-audio/t-rex-roar.mp3">Play or download the reference sample</a>.
</audio>

**Physics is not trying to make reality look physical. It is trying to make physical outcomes explainable.** A conventional engine can be the right tool for a game; this project takes a different architectural route: explicit model identity, units and assumptions, deterministic experiments, recorded state, validation, and living theory. The ambition is not to deny familiar physics, but to make its causes inspectable and its capabilities composable. The visual above is an architectural thesis—not a claim that every pictured domain is already implemented.

---

## ✳ 00 What

TheSingularityWorkshop.Physics is the physics domain for the Singularity Workshop. It will provide small, composable physical capabilities that can be selected for an experiment or world: mechanics, energy, thermodynamics, fluids, materials, electromagnetism, reactions, combustion, waves, and more.

Physics state is authoritative. Rendering and interaction observe that state; they do not invent the underlying result.

> **Status:** foundation and architecture in development. A capability is considered implemented only when its model, assumptions, units, deterministic behavior, and validation are represented in code and tests.

---

## ◇ 01 Why

A spark should be more than a sprite. A fire should change its fuel, temperature, gases, and surroundings. A copper object should not behave like iron merely because both have a metallic shader. A distant fire may use a cheaper representation, but it must continue to evolve and remain coherent when approached again.

The Workshop needs one causal foundation that can explain its results, support repeatable experiments, and scale the detail of computation without silently rewriting history.

---

## △ 02 How

- **FSM_API** coordinates discrete lifecycle and state transitions; numerical solvers calculate physical changes.
- **Ontology-aligned capabilities** keep mechanics, thermodynamics, hydrodynamics, materials, and other domains independently composable.
- **MicroBundles** describe the smallest useful combination of models and data for a particular experiment.
- **Deterministic inputs and explicit time** make runs replayable and comparable.
- **Conservative broadphase screening** finds potential AABB contacts, including linear swept bounds, without treating candidates as confirmed collisions.
- **Measurements, provenance, and validation** connect every result to its model and evidence.
- **Living theory** grows from the same model definitions and observations used by the simulation.

Physics has no dependency on Unity, a renderer, or a particular host application. The initial library is a renderer-independent analytical mechanics kernel; higher-level capability domains are being added in deliberate, testable increments.

---

## ▷ 03 See it in a minute

The constant-acceleration model includes a repeatable experiment runner. Each run captures the initial state and every subsequent logical-step sample. A versioned JSON record can preserve those actual samples with the inputs and units that produced them.

```csharp
using TheSingularityWorkshop.Physics.Experiments;
using TheSingularityWorkshop.Physics.Kinematics;

var experiment = ConstantAccelerationExperiment.Run(
    new ConstantAccelerationExperimentDefinition(
        InitialState: new KinematicState(0d, 0d, 0d),
        Acceleration: 9.81d,
        DeltaTime: 0.1d,
        StepCount: 20));

var finalState = experiment.FinalState;
var runRecord = ConstantAccelerationRunRecord.FromResult(experiment);
var json = runRecord.ToJson();

// 20 completed steps, 21 samples, 2 seconds of logical time.
```

This is a deterministic, one-dimensional constant-acceleration experiment—not a general-purpose rigid-body engine. See the [experiment tests](tests/TheSingularityWorkshop.Physics.Tests/ConstantAccelerationExperimentTests.cs) and [run-record tests](tests/TheSingularityWorkshop.Physics.Tests/ConstantAccelerationRunRecordTests.cs) for the executable acceptance surface. The run-record format is an initial schema; broad source provenance, uncertainty analysis, the ramp experiment, and broader coupled models remain future work. A proposed cross-domain [run-record envelope](docs/PHYSICS_RUN_RECORD_CONTRACT.md) now has an executable validator and a [catalog generated from four representative physics run records](docs/experiments/run-record-catalog.md); the [payload-aware inspector](tools/inspect_physics_run_records.py) also summarizes four domains while preserving their original payloads. This demonstrates a tested prototype, not a universal physics result schema.

### 3D projectile experiment

The 3D projectile experiment builds on the analytical constant-acceleration solver. It converts a declared launch speed, elevation, and azimuth into an initial velocity under a right-handed, z-up convention, then records the initial state and every fixed logical-step sample. The versioned JSON record preserves the run ID, exact inputs, units, model identity, coordinate convention, and samples.

```csharp
using TheSingularityWorkshop.Physics.Experiments;
using TheSingularityWorkshop.Physics.Spatial;

var definition = new ProjectileExperimentDefinition(
    RunId: "castle-baseline-001",
    InitialPosition: new Vector3d(0d, 0d, 2d),
    LaunchSpeed: 30d,
    ElevationDegrees: 45d,
    AzimuthDegrees: 0d,
    Gravity: new Vector3d(0d, 0d, -9.81d),
    DeltaTime: 0.02d,
    StepCount: 250);

var result = ProjectileExperiment.Run(definition);
var record = ProjectileExperimentRunRecord.FromResult(result);
var json = record.ToJson();
```

This is an ideal point-projectile experiment under constant acceleration. A separate analytical intersection capability tests its continuous path against a fixed axis-aligned target during the recorded duration, and impact diagnostics calculate incoming velocity, momentum, and kinetic energy from a confirmed hit. Drag, projectile radius, rotated or moving targets, collision response, material damage, and trebuchet mechanics remain unsupported. See the [projectile experiment tests](tests/TheSingularityWorkshop.Physics.Tests/ProjectileExperimentTests.cs), [target-intersection tests](tests/TheSingularityWorkshop.Physics.Tests/ProjectileTargetIntersectionTests.cs), and [impact-diagnostics tests](tests/TheSingularityWorkshop.Physics.Tests/ProjectileImpactDiagnosticsTests.cs) for the executable acceptance surface.

![Physics architecture](docs/images/physics-architecture.svg)

![Multi-rate physics process-group scheduling](docs/images/physics-process-group-scheduling.svg)

![Universe and observer-driven resolution](docs/images/universe-observer-resolution.svg)

---

## ○ 04 Documentation & theory

- [Architecture](docs/ARCHITECTURE.md) — boundaries, determinism, and execution model
- [Logical time ledger](docs/LOGICAL_TIME_LEDGER.md) — bounded catch-up, committed ticks, and explicit time debt
- [Process-group scheduling](docs/PROCESS_GROUP_SCHEDULING.md) — multi-rate physical domains, logical time, event wake-ups, and validation
- [Electricity & the Singularity Grid](docs/ELECTRICITY_AND_SINGULARITY_GRID.md) — executable resistive-load accounting, transistor teaching models, city-grid coupling, and the Power Plant roadmap
- [Articulated mechanics contract](docs/ARTICULATED_MECHANICS_CONTRACT.md) — proposed Physics-to-controller observations for contacts, joint loads, structural failure, and topology ownership
- [Prescribed kinematic motion](docs/PRESCRIBED_KINEMATIC_MOTION.md) — versioned trajectories, fixed-step evaluation, achieved-state commit validation, and explicit kinematic limits
- [Motion-driven interaction pipeline](docs/MOTION_DRIVEN_INTERACTION_PIPELINE.md) — Physics/host/controller ownership and the broader motion-to-contact research boundary
- [Universe & observer resolution](docs/UNIVERSE_AND_OBSERVER_RESOLUTION.md) — persistent universe state, deterministic cells, relevance tiers, conservative broadphase, and multiscale handoffs
- [Timelines & multiverse](docs/TIMELINES_AND_MULTIVERSE.md) — immutable timeline lineage and the still-unimplemented checkpoint/replay/isolation contract
- [Deterministic history & extensions](docs/DETERMINISTIC_HISTORY_AND_EXTENSIONS.md) — reverse-order limits, replay, optional prediction, rollback, and branch isolation
- [Physics domain map](docs/PHYSICS_DOMAIN_MAP.md) — broad physical territory, domain coupling, primitive foundations, and build order
- [Composable physics models, solvers, and experiences](docs/COMPOSABLE_PHYSICS_MODELS_SOLVERS_EXPERIENCES.md) — separate physical meaning from numerical resolution and GUI authoring; define the broad domain map, evidence levels, and MicroBundle boundary
- [Hydrodynamics world demonstrator](docs/HYDRODYNAMICS_WORLD_DEMONSTRATOR.md) — staged path from a measured wave reference to terrain, shorelines, and bounded boat coupling
- [Acoustic world model](docs/ACOUSTIC_WORLD_MODEL.md) — listener-centred propagation and the tested free-field observation baseline
- [Living acoustic demonstration](docs/ACOUSTIC_LIVING_DEMO.md) — audible reference source, source/space/listener comparisons, SVG-plus-HTML delivery, and explicit evidence gates for physics-generated sound
- [Stellar physics and planetary energy](docs/STELLAR_PHYSICS_AND_PLANETARY_ENERGY.md) — staged roadmap from inverse-square irradiance to deeper stellar structure
- [Geology: volcanic terrain](docs/GEOLOGY_VOLCANIC_TERRAIN.md) — deterministic volume-accounted terrain deposition and explicit model limits
- [Mountain volumes and the Dwarven Fortress](docs/GEOLOGY_MOUNTAIN_VOLUME_AND_FORTRESS.md) — the 3D solid-volume capability, physical ownership boundaries, excavation accounting, validation gates, and Pages integration plan · [sparse material voxel snapshots and spatial provenance envelope](docs/SPARSE_MATERIAL_VOXEL_VOLUME_3D.md) — immutable 3D material samples, explicit frame/units/datum/provenance, strict versioned JSON interchange, schema, and synthetic import fixture
- [Terrain interactions and MicroBundles](docs/TERRAIN_INTERACTIONS_AND_MICROBUNDLES.md) — terrain-dependent water impacts, emergent effects, and composable physical processes
- [Airborne particulate field and conservative advection](docs/AIRBORNE_PARTICULATE_FIELD_2D.md) — source mass accounting, cell-centred velocity observations, closed-boundary donor-cell transport, conservation and CFL limits

- [Hydraulic bed resistance and shear (2D)](docs/HYDRAULIC_BED_RESISTANCE_AND_SHEAR_2D_V1.md)\n- [Limerinos grain roughness (2D)](docs/LIMERINOS_GRAIN_ROUGHNESS_2D_V1.md) — bounded D84-based empirical Manning roughness for declared straight gravel-bed reaches, converted to Darcy-Weisbach resistance; rejects unsupported conditions and data-range extrapolation. — evidence-bearing per-cell Darcy-Weisbach resistance, snapshot-bound bed-shear observations, explicit dry/near-dry outcomes, and analytical tests; does not yet perform erosion.
- [Hydrodynamics: shallow-water basin and bathymetry](docs/HYDRODYNAMICS_SHALLOW_WATER_2D.md) · [rainfall accumulation run record](docs/experiments/hydrodynamics-rainfall.md) — conservative shallow-water fluxes, terrain-aware reconstruction, wet-dry shoreline support, and current numerical limits
- [Gray surface radiant absorption](docs/GRAY_SURFACE_RADIANT_ABSORPTION.md) — bounded incident-gray-irradiance to absorbed-power observation with source/material provenance and explicit optical-model limits
- [Thermodynamics: first bounded primitive](docs/THERMODYNAMICS_FIRST_PRIMITIVE.md) — lumped thermal state, sensible energy, assumptions, and limits
- [Thermodynamics: equilibrium phase change](docs/THERMODYNAMICS_PHASE_CHANGE.md) — latent-heat accounting, melting/freezing, validation, and limits
- [Electricity and the Singularity Grid](docs/ELECTRICITY_AND_SINGULARITY_GRID.md) — bounded electrical accounting, thermal conversion ledger, and staged generation/storage roadmap · [Physics capability catalog](docs/PHYSICS_CAPABILITY_CATALOG.md) — implemented source entry points, model scope, limits, and contribution checklist
- [Oscillators, timing signals, and synchronization](docs/OSCILLATORS_AND_SYNCHRONIZATION.md) — ideal metronome implementation, physical pendulum reference contract, phase analysis, and validation gates
- [Physics gap register](docs/PHYSICS_GAP_REGISTER.md) — evidence-based audit of missing cross-domain bridges, priorities, and acceptance gates; includes the [capability atlas SVG](docs/images/physics-capability-atlas.svg)
- [Physics run-record contract](docs/PHYSICS_RUN_RECORD_CONTRACT.md) — proposed common metadata envelope for cross-domain experiments without flattening domain-specific observations; [CI validator](tools/validate_physics_run_records.py) checks the required envelope on representative acoustic, room-reflection, and electrical-thermal records
- [Electrical-to-thermal coupling experiment](docs/experiments/electrical-thermal-coupling.md) — first bounded connection between resistive-load power and lumped thermal energy, with a reproducible JSON run record, model-generated SVG, focused tests, and CI checks
- [Numerical validation playbook](docs/NUMERICAL_VALIDATION.md) — analytical checks, conservation residuals, convergence, determinism, and evidence gates
- [Physics classes & ontology](docs/PHYSICS_CLASSES.md) — capability domains and their relationships
- [Physics ontology map](docs/images/physics-ontology-map.svg) — visual guide to composable domains
- [Theory and evidence](docs/THEORY.md) — how explanations connect to models and results
- [Determinism contract](docs/DETERMINISM.md) — replay, time, ordering, and numerical limits
- [Roadmap](docs/ROADMAP.md) — staged path from mechanics to coupled phenomena
- [Versioned terrain elevation query evidence (2D)](docs/TERRAIN_ELEVATION_QUERY_EVIDENCE_2D.md) — exact-revision elevation queries with explicit outcomes, spatial metadata, and null for unsupported values
- [Castle Siege physics domain](docs/CASTLE_SIEGE_PHYSICS_DOMAIN.md) — the full causal domain, fidelity ladder, capability gates, and validation principles
- [Castle Siege experiment catalog](docs/CASTLE_SIEGE_EXPERIMENT_CATALOG.md) — a staged catalog of reusable questions, controls, observations, and regression tests
- [Castle Siege WebPageLLM build plan](docs/CASTLE_SIEGE_WEBPAGELLM_BUILD_PLAN.md) — host integration, destination/scene plan, adapter boundary, build slices, and acceptance checklist
- [3D projectile kernel](Physics/Kinematics/ProjectileState.cs) — analytical constant-acceleration state advancement with explicit SI units; [focused tests](tests/TheSingularityWorkshop.Physics.Tests/ConstantAccelerationProjectileSolverTests.cs); not a collision or rigid-body solver
- [Recorded 3D projectile trajectory experiment](Physics/Experiments/ProjectileTrajectoryExperiment.cs) — fixed-step sampling and versioned JSON run records; [acceptance tests](tests/TheSingularityWorkshop.Physics.Tests/ProjectileTrajectoryExperimentTests.cs) validate every sample against the closed-form solution; [serialized run fixture, generated SVG, and reproduction instructions](docs/experiments/projectile-trajectory.md) are checked by CI against the renderer
- [Apple free-fall living lesson](docs/experiments/apple-free-fall.md) — an instructional experiment with recorded height/velocity samples, a tree-and-trajectory SVG, calculus intuition, and CI checks tying every displayed state to actual C# output; its [machine-readable lesson manifest](docs/experiments/apple-free-fall.lesson.json) is validated against the run
- [Deterministic math, Squirrel3 randomness, and LUT policy](docs/DETERMINISTIC_MATH_AND_RANDOM.md) — replayable sampling helpers, stream boundaries, and approximation acceptance gates
- [Physics and Math LUT policy](docs/PHYSICS_MATH_LUTS.md) — LUT types, provenance, interpolation, error budgets, ownership, and dependency gates
- [Castle Siege payloads and versus play](docs/CASTLE_SIEGE_PAYLOADS_AND_VERSUS.md) — data-driven payloads, one-to-many impact, settling, castle construction, alternating turns, and the FPS path
- [Living theory & interactive documentation](docs/LIVING_THEORY.md) — generated explainers, recorded observations, accessible SVG diagrams, and the staged path from reproducible run records to generated artifacts
- [Physics learning path](docs/LEARNING_PATH.md) — organize the domain around curiosity, progressive concepts, reusable lesson experiences, and explicit implementation status

The long-term goal is not a library of static pages about physics. It is living theory: explanations that can show the governing model, expose assumptions, run an experiment, display measurements, and trace each conclusion to its source.

---

### Living images are documentation

The rule is simple: if a picture materially improves understanding, put it beside the explanation. The [Living Image Standard](docs/LIVING_IMAGE_STANDARD.md) distinguishes model-backed outputs from analytical references and conceptual diagrams. Start with the [capability atlas](docs/images/physics-capability-atlas.svg), the [moving-train observer comparison](docs/experiments/moving-train-projectile.md), [lookup-table interpolation](docs/PHYSICS_MATH_LUTS.md), [shallow-water concepts](docs/HYDRODYNAMICS_SHALLOW_WATER_2D.md), and the run-backed [thermal-conduction experiment](docs/experiments/thermal-conduction.md).

## Resources & Support

- [The Singularity Workshop](https://github.com/TrentBest)
- [FSM_API](https://github.com/TrentBest/FSM_API) · [NuGet](https://www.nuget.org/packages/TheSingularityWorkshop.FSM_API/)
- [Workshop ontology](https://github.com/TrentBest/TheSingularityWorkshop.Ontology)
- [MicroBundleDomain](https://github.com/TrentBest/TheSingularityWorkshop.MicroBundleDomain)
- [FSM_COS](https://github.com/TrentBest/TheSingularityWorkshop.FSM_COS)
- [Report an issue](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues)
- [GitHub profile](https://github.com/TrentBest) · [Coder Legion](https://coderlegion.com/)
- [Support the Workshop on Patreon](https://www.patreon.com/)
- [Support the Workshop on PayPal](https://www.paypal.com/)

<p align="center">
  <img src="https://raw.githubusercontent.com/TrentBest/WebPage/development/TheSingularityWorkshop/wwwroot/Images/TheSingularityWorkshopLivingAvatar.svg" alt="The Singularity Workshop living avatar" width="200" />
</p>

<p align="center"><em>Build understanding. Make reality inspectable.</em><br/><strong>The Singularity Workshop</strong></p>


Timeline history contracts (checkpoint envelopes, ordered event records, and validated history segments) are documented in [Timelines & multiverse](docs/TIMELINES_AND_MULTIVERSE.md).


## Mathematical foundations

- [Physics and Mathematics MicroBundle Architecture](docs/PHYSICS_AND_MATHEMATICS_MICROBUNDLE_ARCHITECTURE.md) — two peer knowledge domains inside one owning package, capability-level MicroBundles, professor-ready theory chapters, and the future Singularity Laboratories experience; [program issue #56](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/56).
- [Physics and Mathematics repository inventory](docs/PHYSICS_MATHEMATICS_REPOSITORY_INVENTORY.md) — factual starting inventory of source domains, projects, tests, experiments, existing adapters, and the immediate schema/textbook gaps.
- [Source-to-capability coverage matrix](docs/PHYSICS_MATHEMATICS_SOURCE_CAPABILITY_MATRIX.md) — traces concrete implementations through typed adapters, manifests, tests, theory, experiments, validation, and unresolved Spatial ownership.

- [Mathematics Domain Map](docs/MATHEMATICS_DOMAIN_MAP.md) — broad coverage, implementation status, and gaps.
- [2D Geometry Foundation](docs/GEOMETRY_FOUNDATION_2D.md) — vector conventions, numerical limits, and the next geometry slices.
- [Source UML index](docs/UML/README.md) — class diagrams maintained alongside selected source changes.
- [Procedural Geometry and Fractal Data](docs/PROCEDURAL_GEOMETRY_AND_FRACTAL_DATA.md) — Physics-owned math, renderer-independent generated data, reproducibility, and evidence gates; includes the first bounded point-sampling primitive.
- [GPU Computation Readiness](docs/GPU_COMPUTATION_READINESS.md) — backend-neutral data and numerical contracts.


## Material evidence instrument

The Physics Observatory includes a selectable Material Evidence Instrument backed by a fixture generated from the actual `MaterialDefinition`, `PropertyValueRecord`, and `MaterialPropertyProfile` APIs. Its Ceramosteel specimen is explicitly fictional and illustrative; the demo index is not a physical property, and unknown conductivity remains null rather than zero. See [the fixture contract](docs/materials/MATERIAL_PROPERTY_PROFILE_PAGES_FIXTURE.md) and [the Pages client](site/README.md).

**Sediment transport accounting:** [face-resolved transfer ledger v1](docs/SEDIMENT_TRANSFER_LEDGER_2D_V1.md) records conservative adjacent-cell exchanges and explicit boundary inflow/outflow, retains donor material identity, and jointly limits donor outflows against initial suspended mass. The additive [material-resolved suspended inventory v1](docs/SUSPENDED_SEDIMENT_INVENTORY_2D_V1.md) stores distinct per-cell masses for multiple transported materials without changing the legacy aggregate bed-inventory schema. The implemented [first-order upwind advection v1](docs/MATERIAL_RESOLVED_SUSPENDED_SEDIMENT_ADVECTION_2D_V1.md) and [well-mixed-column settling v1](docs/MATERIAL_RESOLVED_SUSPENDED_SEDIMENT_SETTLING_2D_V1.md) compose these contracts while retaining explicit closed-boundary and closure assumptions; they do not yet calculate erosion or bedload.


**Composed material-resolved sediment state:** [V1 composition contract](docs/MATERIAL_RESOLVED_SEDIMENT_INVENTORY_2D_V1.md) joins bed inventory and per-material suspended fractions only when both share the exact terrain revision. It rejects any nonzero legacy aggregate suspended mass, preventing double-counting while keeping the older inventory schema intact.

**Material-aware sediment transfer application:** [V1 application contract](docs/MATERIAL_RESOLVED_SEDIMENT_TRANSFER_APPLICATION_2D_V1.md) applies explicit adjacent-cell and boundary transfers without relabeling sediment. It validates each donor/material budget against interval-start suspended mass before crediting incoming mass, so a same-interval inflow cannot be re-exported. The immutable bed and terrain revision are preserved; the advection model uses this application boundary to produce its immutable transported inventory.

**Material-resolved sediment mass balance:** [V1 audit contract](docs/MATERIAL_RESOLVED_SEDIMENT_MASS_BALANCE_2D_V1.md) adds density-evidence-backed bed-solid accounting and counts every material-resolved suspended fraction. It checks spatial-grid compatibility, rejects conflicting density definitions for a shared material identity, uses compensated summation, and reports the signed residual against explicit boundary exchange without repairing state. The original aggregate [sediment mass-balance audit](docs/SEDIMENT_MASS_BALANCE_2D_V1.md) remains unchanged.


**Material-resolved suspended-sediment advection:** [V1 transport contract](docs/MATERIAL_RESOLVED_SUSPENDED_SEDIMENT_ADVECTION_2D_V1.md) adds a conservative first-order upwind finite-volume step over a closed domain. It reconstructs interior face discharge from aligned cell-centred water depth and velocity, preserves each transported material identity, enforces a donor-volume Courant limit, and returns an immutable updated inventory plus integrated transfers. It does not yet erode, settle, deposit, change bed elevation, or alter the fixed-bed water solver.


**Material-resolved sediment deposition rebase:** [V1 contract](docs/MATERIAL_RESOLVED_SEDIMENT_DEPOSITION_REBASE_2D_V1.md) rebinds bed, suspended, and settled material inventories to the exact committed terrain-deposition revision without changing mass, substrate volumes, material identities, or evidence references. Settled surface mass remains separate from the one-material-per-cell substrate inventory so it is counted exactly once. The caller still owns coordinated publication of terrain and sediment state; the terrain revision store is not a multi-state transaction coordinator.


**Incremental settled-sediment deposition:** [V1 watermark contract](docs/SETTLED_SEDIMENT_INCREMENTAL_TERRAIN_DEPOSITION_2D_V1.md) tracks cumulative per-cell/per-material mass already represented by terrain geometry. New terrain candidates add only positive mass deltas, and the watermark advances only after the exact candidate is committed, preventing repeated terrain elevation increments while preserving the settled surface mass ledger.


**Settled-sediment terrain geometry and deposition:** [surface-layer geometry v1](docs/SETTLED_SEDIMENT_LAYER_GEOMETRY_2D_V1.md) converts evidence-backed material mass into solid, pore, bulk volume, and cell-average thickness. [Terrain deposition v1](docs/SETTLED_SEDIMENT_TERRAIN_DEPOSITION_2D_V1.md) projects that thickness into a candidate terrain revision. [Incremental deposition v1](docs/SETTLED_SEDIMENT_INCREMENTAL_TERRAIN_DEPOSITION_2D_V1.md) adds only mass not previously represented in terrain, using an exact-revision watermark to prevent repeated elevation increments. The [whole-state surface mass audit](docs/MATERIAL_RESOLVED_SEDIMENT_SURFACE_MASS_BALANCE_2D_V1.md) continues to count the settled material exactly once.
